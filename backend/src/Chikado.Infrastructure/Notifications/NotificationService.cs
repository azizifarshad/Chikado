using Chikado.Application.Notifications.Contracts;
using Chikado.Application.Notifications.Interfaces;
using Chikado.Application.Realtime;
using Chikado.Application.Users;
using Chikado.Application.Wishlists;
using Chikado.Application.Wishlists.Interfaces;
using Chikado.Domain.Entities;
using Chikado.Domain.Enums;
using Chikado.Infrastructure.Jobs;
using Chikado.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Chikado.Infrastructure.Notifications;

public sealed class NotificationService(
    ChikadoDbContext dbContext,
    IWishlistService wishlistService,
    IRealtimeNotifier realtimeNotifier) : INotificationService
{

    public async Task<IReadOnlyList<NotificationDto>> GetNotificationsAsync(
        Guid recipientUserId,
        CancellationToken cancellationToken = default)
    {
        var (outgoingMap, incomingMap) = await LoadFollowMapsAsync(recipientUserId, cancellationToken);

        var items = await dbContext.Notifications
            .AsNoTracking()
            .Include(n => n.ActorUser)
            .Include(n => n.GiftItem)
            .Where(n => n.RecipientUserId == recipientUserId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(100)
            .ToListAsync(cancellationToken);

        return items.Select(n => MapNotification(n, outgoingMap, incomingMap)).ToList();
    }

    public async Task<(bool Succeeded, int StatusCode, string Message, NotificationDto? Notification)> RespondToReservationFollowUpAsync(
        Guid recipientUserId,
        Guid notificationId,
        string answer,
        CancellationToken cancellationToken = default)
    {
        var normalizedAnswer = answer?.Trim().ToLowerInvariant();
        if (normalizedAnswer is not ("yes" or "no"))
        {
            return (false, 400, "پاسخ نامعتبر است.", null);
        }

        var notification = await dbContext.Notifications
            .Include(n => n.ActorUser)
            .Include(n => n.GiftItem)
            .Include(n => n.Reservation)
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.RecipientUserId == recipientUserId, cancellationToken);

        if (notification is null)
        {
            return (false, 404, "اعلان مورد نظر یافت نشد.", null);
        }

        var isReserverFollowUp = string.Equals(
            notification.ActionKind,
            NotificationActionKinds.ReservationReserverFollowUp,
            StringComparison.Ordinal);
        var isOwnerFollowUp = string.Equals(
            notification.ActionKind,
            NotificationActionKinds.ReservationOwnerFollowUp,
            StringComparison.Ordinal);

        if (!isReserverFollowUp && !isOwnerFollowUp)
        {
            return (false, 400, "این اعلان امکان ثبت پاسخ ندارد.", null);
        }

        if (!string.IsNullOrWhiteSpace(notification.ActionResponse))
        {
            return (false, 409, "پاسخ شما قبلاً ثبت شده است.", null);
        }

        var isYes = normalizedAnswer == "yes";
        notification.ActionResponse = normalizedAnswer;
        notification.IsRead = true;

        if (isReserverFollowUp && notification.Reservation is not null)
        {
            notification.Reservation.ReserverConfirmedPurchase = isYes;
            if (isYes && notification.Reservation.Status == ReservationStatus.Expired)
            {
                notification.Reservation.Status = ReservationStatus.Purchased;
            }
        }
        else if (isOwnerFollowUp && notification.Reservation is not null)
        {
            notification.Reservation.OwnerConfirmedReceipt = isYes;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        if (isOwnerFollowUp && isYes && notification.GiftItemId.HasValue)
        {
            var (deleted, _, _) = await wishlistService.DeleteItemAsync(
                recipientUserId,
                notification.GiftItemId.Value,
                cancellationToken);

            if (deleted)
            {
                notification.GiftItem = null;
                notification.GiftItemId = null;
                notification.ReservationId = null;
            }
        }

        await realtimeNotifier.NotifyUserAsync(
            recipientUserId,
            new RealtimeEvent("notifications.updated", Message: notification.Title),
            cancellationToken);

        var (outgoingMap, incomingMap) = await LoadFollowMapsAsync(recipientUserId, cancellationToken);
        return (true, 200, "پاسخ شما ثبت شد.", MapNotification(notification, outgoingMap, incomingMap));
    }

    private async Task<(Dictionary<Guid, FollowStatus> Outgoing, Dictionary<Guid, FollowStatus> Incoming)> LoadFollowMapsAsync(
        Guid recipientUserId,
        CancellationToken cancellationToken)
    {
        var followRows = await dbContext.UserFollows
            .AsNoTracking()
            .Where(f => f.FollowerId == recipientUserId || f.FolloweeId == recipientUserId)
            .Select(f => new { f.FollowerId, f.FolloweeId, f.Status })
            .ToListAsync(cancellationToken);

        var outgoingMap = new Dictionary<Guid, FollowStatus>();
        var incomingMap = new Dictionary<Guid, FollowStatus>();

        foreach (var row in followRows)
        {
            if (row.FollowerId == recipientUserId)
            {
                outgoingMap[row.FolloweeId] = row.Status;
            }
            if (row.FolloweeId == recipientUserId)
            {
                incomingMap[row.FollowerId] = row.Status;
            }
        }

        return (outgoingMap, incomingMap);
    }

    private static NotificationDto MapNotification(
        Notification n,
        IReadOnlyDictionary<Guid, FollowStatus> outgoingMap,
        IReadOnlyDictionary<Guid, FollowStatus> incomingMap)
    {
        // Preserve complete reserver anonymity on owner follow-up notifications.
        var hideActor = string.Equals(
            n.ActionKind,
            NotificationActionKinds.ReservationOwnerFollowUp,
            StringComparison.Ordinal);

        NotificationUserDto? actorDto = null;
        if (!hideActor && n.ActorUser is not null)
        {
            var hasOut = outgoingMap.TryGetValue(n.ActorUser.Id, out var outStatus);
            var hasIn = incomingMap.TryGetValue(n.ActorUser.Id, out var inStatus);
            actorDto = new NotificationUserDto(
                n.ActorUser.Id,
                n.ActorUser.Name,
                n.ActorUser.Username,
                DefaultAvatars.Resolve(n.ActorUser.AvatarUrl, n.ActorUser.Gender),
                hasOut && outStatus == FollowStatus.Accepted,
                hasOut ? FollowStatusMapper.ToApiString(outStatus) : "none",
                hasIn ? FollowStatusMapper.ToApiString(inStatus) : "none");
        }

        var giftDto = n.GiftItem is null
            ? null
            : new NotificationGiftDto(
                n.GiftItem.Id,
                n.GiftItem.Title,
                WishlistImages.Resolve(n.GiftItem.ImageUrl));

        return new NotificationDto(
            n.Id,
            n.Type.ToString().ToLowerInvariant(),
            n.Title,
            n.Message,
            n.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
            n.CreatedAt,
            n.IsRead,
            actorDto,
            n.TargetUrl,
            n.ReminderGroupKey,
            n.IsReminderMuted,
            giftDto,
            n.ActionKind,
            n.ActionResponse);
    }

    public async Task<bool> MarkAsReadAsync(Guid recipientUserId, Guid notificationId, CancellationToken cancellationToken = default)
    {
        var item = await dbContext.Notifications
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.RecipientUserId == recipientUserId, cancellationToken);
        if (item is null)
        {
            return false;
        }

        item.IsRead = true;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> MuteReminderAsync(Guid recipientUserId, Guid notificationId, CancellationToken cancellationToken = default)
    {
        var item = await dbContext.Notifications
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.RecipientUserId == recipientUserId, cancellationToken);
        if (item is null)
        {
            return false;
        }

        item.IsRead = true;
        item.IsReminderMuted = true;

        if (!string.IsNullOrWhiteSpace(item.ReminderGroupKey))
        {
            var groupKey = item.ReminderGroupKey;
            var siblings = await dbContext.Notifications
                .Where(n => n.RecipientUserId == recipientUserId
                    && n.ReminderGroupKey == groupKey
                    && n.Id != item.Id
                    && !n.IsReminderMuted)
                .ToListAsync(cancellationToken);

            foreach (var sibling in siblings)
            {
                sibling.IsReminderMuted = true;
            }

            var muteKey = BirthdayReminderJob.BuildMuteKey(groupKey);
            var alreadyMuted = await dbContext.SentReminders
                .AnyAsync(s => s.RecipientUserId == recipientUserId && s.DedupeKey == muteKey, cancellationToken);

            if (!alreadyMuted)
            {
                var now = DateTimeOffset.UtcNow;
                dbContext.SentReminders.Add(new SentReminder
                {
                    RecipientUserId = recipientUserId,
                    DedupeKey = muteKey,
                    ScheduledSlotUtc = now,
                    SentAt = now
                });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task MarkAllAsReadAsync(Guid recipientUserId, CancellationToken cancellationToken = default)
    {
        await dbContext.Notifications
            .Where(n => n.RecipientUserId == recipientUserId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true), cancellationToken);
    }

    public async Task<bool> DeleteAsync(Guid recipientUserId, Guid notificationId, CancellationToken cancellationToken = default)
    {
        var item = await dbContext.Notifications
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.RecipientUserId == recipientUserId, cancellationToken);
        if (item is null)
        {
            return false;
        }

        dbContext.Notifications.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task ClearAllAsync(Guid recipientUserId, CancellationToken cancellationToken = default)
    {
        await dbContext.Notifications
            .Where(n => n.RecipientUserId == recipientUserId)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
