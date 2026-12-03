using Chikado.Application.Notifications.Contracts;
using Chikado.Application.Notifications.Interfaces;
using Chikado.Application.Users;
using Chikado.Domain.Entities;
using Chikado.Domain.Enums;
using Chikado.Infrastructure.Jobs;
using Chikado.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Chikado.Infrastructure.Notifications;

public sealed class NotificationService(ChikadoDbContext dbContext) : INotificationService
{

    public async Task<IReadOnlyList<NotificationDto>> GetNotificationsAsync(
        Guid recipientUserId,
        CancellationToken cancellationToken = default)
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

        var items = await dbContext.Notifications
            .AsNoTracking()
            .Include(n => n.ActorUser)
            .Where(n => n.RecipientUserId == recipientUserId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(100)
            .ToListAsync(cancellationToken);

        return items.Select(n =>
        {
            NotificationUserDto? actorDto = null;
            if (n.ActorUser is not null)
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
                n.IsReminderMuted);
        }).ToList();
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
