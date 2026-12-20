using Chikado.Application.Feedback.Contracts;
using Chikado.Application.Feedback.Interfaces;
using Chikado.Application.Notifications.Contracts;
using Chikado.Application.Notifications.Interfaces;
using Chikado.Application.Realtime;
using Chikado.Application.Storage;
using Chikado.Application.Users;
using Chikado.Domain.Entities;
using Chikado.Domain.Enums;
using Chikado.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Chikado.Infrastructure.Feedbacks;

public sealed class FeedbackService(
    ChikadoDbContext dbContext,
    IFileStorageService fileStorageService,
    IRealtimeNotifier realtimeNotifier,
    IWebPushService webPushService,
    ILogger<FeedbackService> logger) : IFeedbackService
{
    public const int MaxMessageLength = 2000;
    public const int MaxImageCount = 4;
    private const string FeedbackUploadPrefix = "/uploads/feedback/";

    public async Task<IReadOnlyList<FeedbackItemDto>> GetFeedbacksAsync(
        Guid requesterId,
        bool includeAllForAdmin = true,
        CancellationToken cancellationToken = default)
    {
        var isAdmin = includeAllForAdmin && await dbContext.Users
            .AsNoTracking()
            .AnyAsync(u => u.Id == requesterId && u.Role == UserRole.Admin, cancellationToken);

        IQueryable<Domain.Entities.Feedback> query = dbContext.Feedbacks
            .AsNoTracking()
            .Include(f => f.User)
            .Include(f => f.Replies)
                .ThenInclude(r => r.AdminUser);

        if (!isAdmin)
        {
            query = query.Where(f => f.UserId == requesterId);
        }

        var items = await query
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync(cancellationToken);

        return items.Select(f => MapDto(f, requesterId)).ToList();
    }

    public async Task<(bool Succeeded, int StatusCode, string Message, FeedbackItemDto? Feedback)> CreateFeedbackAsync(
        Guid requesterId,
        CreateFeedbackRequest request,
        CancellationToken cancellationToken = default)
    {
        var author = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == requesterId, cancellationToken);
        if (author is null)
        {
            return (false, 401, "نشست کاربری معتبر نیست.", null);
        }

        var message = (request.Message ?? string.Empty).Trim();
        if (message.Length > MaxMessageLength)
        {
            return (false, 400, $"متن نظر نباید بیشتر از {MaxMessageLength} کاراکتر باشد.", null);
        }

        var (imagesOk, imagesError, normalizedImages) = NormalizeImageUrls(request.ImageUrls);
        if (!imagesOk)
        {
            return (false, 400, imagesError, null);
        }

        if (string.IsNullOrEmpty(message) && normalizedImages.Count == 0)
        {
            return (false, 400, "لطفاً متن نظر خود را بنویسید یا حداقل یک تصویر پیوست کنید.", null);
        }

        var now = DateTimeOffset.UtcNow;
        var entity = new Domain.Entities.Feedback
        {
            UserId = requesterId,
            Message = message,
            ImageUrls = [.. normalizedImages],
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Feedbacks.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        entity.User = author;
        return (true, 201, "نظر شما با موفقیت ثبت شد.", MapDto(entity, requesterId));
    }

    public async Task<(bool Succeeded, int StatusCode, string Message, FeedbackItemDto? Feedback)> AddReplyAsync(
        Guid actingAdminId,
        Guid feedbackId,
        CreateFeedbackReplyRequest request,
        CancellationToken cancellationToken = default)
    {
        var replyText = (request.Message ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(replyText))
        {
            return (false, 400, "لطفاً متن پاسخ را وارد کنید.", null);
        }

        if (replyText.Length > MaxMessageLength)
        {
            return (false, 400, $"متن پاسخ نباید بیشتر از {MaxMessageLength} کاراکتر باشد.", null);
        }

        var feedback = await dbContext.Feedbacks
            .Include(f => f.User)
            .Include(f => f.Replies)
                .ThenInclude(r => r.AdminUser)
            .FirstOrDefaultAsync(f => f.Id == feedbackId, cancellationToken);

        if (feedback is null)
        {
            return (false, 404, "بازخورد مورد نظر یافت نشد.", null);
        }

        var adminUser = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == actingAdminId, cancellationToken);
        if (adminUser is null)
        {
            return (false, 401, "نشست مدیریتی معتبر نیست.", null);
        }

        var now = DateTimeOffset.UtcNow;
        var reply = new FeedbackReply
        {
            FeedbackId = feedback.Id,
            AdminUserId = actingAdminId,
            Message = replyText,
            CreatedAt = now
        };

        feedback.UpdatedAt = now;
        dbContext.FeedbackReplies.Add(reply);

        var preview = replyText.Length > 240 ? $"{replyText[..240]}…" : replyText;
        var shouldNotifyUser = feedback.UserId != actingAdminId;
        if (shouldNotifyUser)
        {
            dbContext.Notifications.Add(new Notification
            {
                RecipientUserId = feedback.UserId,
                ActorUserId = actingAdminId,
                Type = NotificationType.System,
                Title = "پاسخ مدیر به بازخورد شما",
                Message = preview,
                TargetUrl = "/feedback",
                CreatedAt = now
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        if (shouldNotifyUser)
        {
            try
            {
                await realtimeNotifier.NotifyUserAsync(
                    feedback.UserId,
                    new RealtimeEvent(
                        "notifications.updated",
                        ActorUserId: actingAdminId,
                        ActorName: adminUser.Name,
                        Message: preview,
                        OccurredAt: now),
                    cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Failed to send SSE notification for feedback reply {FeedbackId}", feedback.Id);
            }

            try
            {
                await webPushService.SendToUserAsync(
                    feedback.UserId,
                    new WebPushMessage(
                        "پاسخ مدیر به بازخورد شما",
                        preview,
                        "/feedback",
                        $"feedback-reply:{feedback.Id}"),
                    cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Failed to send web push for feedback reply {FeedbackId}", feedback.Id);
            }
        }

        reply.AdminUser = adminUser;
        if (feedback.Replies.All(r => r.Id != reply.Id))
        {
            feedback.Replies.Add(reply);
        }

        return (true, 200, "پاسخ شما ثبت شد.", MapDto(feedback, actingAdminId));
    }

    public async Task<(bool Succeeded, int StatusCode, string Message)> DeleteFeedbackAsync(
        Guid feedbackId,
        CancellationToken cancellationToken = default)
    {
        var feedback = await dbContext.Feedbacks
            .FirstOrDefaultAsync(f => f.Id == feedbackId, cancellationToken);

        if (feedback is null)
        {
            return (false, 404, "بازخورد مورد نظر یافت نشد.");
        }

        var imageUrls = feedback.ImageUrls.ToArray();
        dbContext.Feedbacks.Remove(feedback);
        await dbContext.SaveChangesAsync(cancellationToken);

        foreach (var imageUrl in imageUrls.Distinct(StringComparer.Ordinal))
        {
            try
            {
                await fileStorageService.DeleteAsync(imageUrl, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Failed to remove feedback upload {RelativeUrl} after deleting feedback {FeedbackId}", imageUrl, feedbackId);
            }
        }

        return (true, 200, "بازخورد با موفقیت حذف شد.");
    }

    private static (bool Ok, string Error, List<string> NormalizedUrls) NormalizeImageUrls(IReadOnlyList<string>? imageUrls)
    {
        if (imageUrls is null || imageUrls.Count == 0)
        {
            return (true, string.Empty, []);
        }

        var result = new List<string>(Math.Min(imageUrls.Count, MaxImageCount));
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var rawUrl in imageUrls)
        {
            if (string.IsNullOrWhiteSpace(rawUrl))
            {
                continue;
            }

            var trimmed = rawUrl.Trim();
            if (trimmed.Length > 500
                || !trimmed.StartsWith(FeedbackUploadPrefix, StringComparison.Ordinal)
                || trimmed.Contains("..", StringComparison.Ordinal)
                || trimmed.Contains('\\', StringComparison.Ordinal))
            {
                return (false, "مسیر تصویر پیوست‌شده معتبر نیست.", []);
            }

            if (seen.Add(trimmed))
            {
                result.Add(trimmed);
                if (result.Count > MaxImageCount)
                {
                    return (false, $"حداکثر {MaxImageCount} تصویر می‌توانید پیوست کنید.", []);
                }
            }
        }

        return (true, string.Empty, result);
    }

    private static FeedbackItemDto MapDto(Domain.Entities.Feedback entity, Guid requesterId)
    {
        var author = new FeedbackAuthorDto(
            entity.User.Id,
            entity.User.Name,
            entity.User.Username,
            DefaultAvatars.Resolve(entity.User.AvatarUrl, entity.User.Gender));

        var replies = entity.Replies
            .OrderBy(r => r.CreatedAt)
            .Select(r => new FeedbackReplyDto(
                r.Id,
                r.Message,
                r.AdminUser is null
                    ? null
                    : new FeedbackAuthorDto(
                        r.AdminUser.Id,
                        r.AdminUser.Name,
                        r.AdminUser.Username,
                        DefaultAvatars.Resolve(r.AdminUser.AvatarUrl, r.AdminUser.Gender)),
                r.CreatedAt))
            .ToList();

        return new FeedbackItemDto(
            entity.Id,
            entity.Message,
            entity.ImageUrls,
            author,
            entity.UserId == requesterId,
            entity.CreatedAt,
            entity.UpdatedAt,
            replies);
    }
}
