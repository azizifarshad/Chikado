using Chikado.Application.Notifications.Contracts;
using Chikado.Application.Notifications.Interfaces;
using Chikado.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Chikado.Infrastructure.Notifications;

public sealed class NotificationService(ChikadoDbContext dbContext) : INotificationService
{
    private const string DefaultAvatar = "/images/avatar-placeholder.jpg";

    public async Task<IReadOnlyList<NotificationDto>> GetNotificationsAsync(
        Guid recipientUserId,
        CancellationToken cancellationToken = default)
    {
        var followingIds = await dbContext.UserFollows
            .AsNoTracking()
            .Where(f => f.FollowerId == recipientUserId)
            .Select(f => f.FolloweeId)
            .ToHashSetAsync(cancellationToken);

        var items = await dbContext.Notifications
            .AsNoTracking()
            .Include(n => n.ActorUser)
            .Where(n => n.RecipientUserId == recipientUserId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(100)
            .ToListAsync(cancellationToken);

        return items.Select(n => new NotificationDto(
            n.Id,
            n.Type.ToString().ToLowerInvariant(),
            n.Title,
            n.Message,
            n.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
            n.CreatedAt,
            n.IsRead,
            n.ActorUser is null
                ? null
                : new NotificationUserDto(
                    n.ActorUser.Id,
                    n.ActorUser.Name,
                    n.ActorUser.Username,
                    n.ActorUser.AvatarUrl ?? DefaultAvatar,
                    followingIds.Contains(n.ActorUser.Id)),
            n.TargetUrl)).ToList();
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
