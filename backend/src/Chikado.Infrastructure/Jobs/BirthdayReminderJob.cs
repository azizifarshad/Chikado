using System.Globalization;
using Chikado.Domain.Entities;
using Chikado.Domain.Enums;
using Chikado.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Chikado.Infrastructure.Jobs;

/// <summary>
/// Generates idempotent daily birthday reminder notifications for mutual-follow friends.
/// </summary>
public sealed class BirthdayReminderJob(ChikadoDbContext dbContext)
{
    private static readonly PersianCalendar PersianCalendar = new();

    public async Task ExecuteAsync(DateTimeOffset? utcNowOverride = null, CancellationToken cancellationToken = default)
    {
        var now = utcNowOverride ?? DateTimeOffset.UtcNow;
        var todayUtc = now.UtcDateTime.Date;
        var todayJm = PersianCalendar.GetMonth(todayUtc);
        var todayJd = PersianCalendar.GetDayOfMonth(todayUtc);

        var allFollows = await dbContext.UserFollows
            .AsNoTracking()
            .Where(f => f.Status == FollowStatus.Accepted)
            .Select(f => new { f.FollowerId, f.FolloweeId })
            .ToListAsync(cancellationToken);

        var followSet = allFollows
            .Select(f => (f.FollowerId, f.FolloweeId))
            .ToHashSet();

        var mutualPairs = allFollows
            .Where(f => followSet.Contains((f.FolloweeId, f.FollowerId)))
            .ToList();

        if (mutualPairs.Count == 0)
        {
            return;
        }

        var friendIds = mutualPairs.Select(p => p.FolloweeId).Distinct().ToList();
        var users = await dbContext.Users
            .AsNoTracking()
            .Where(u => friendIds.Contains(u.Id) && u.IsPhoneVerified)
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        var startOfDay = new DateTimeOffset(todayUtc, TimeSpan.Zero);
        var existingToday = await dbContext.Notifications
            .AsNoTracking()
            .Where(n => n.Type == NotificationType.Event && n.CreatedAt >= startOfDay)
            .Select(n => new { n.RecipientUserId, n.ActorUserId })
            .ToHashSetAsync(cancellationToken);

        var newNotifications = new List<Notification>();

        foreach (var pair in mutualPairs)
        {
            if (!users.TryGetValue(pair.FolloweeId, out var friend))
            {
                continue;
            }

            var birthDt = friend.BirthDate.ToDateTime(TimeOnly.MinValue);
            if (PersianCalendar.GetMonth(birthDt) != todayJm || PersianCalendar.GetDayOfMonth(birthDt) != todayJd)
            {
                continue;
            }

            if (existingToday.Contains(new { RecipientUserId = pair.FollowerId, ActorUserId = (Guid?)friend.Id }))
            {
                continue;
            }

            newNotifications.Add(new Notification
            {
                RecipientUserId = pair.FollowerId,
                ActorUserId = friend.Id,
                Type = NotificationType.Event,
                Title = $"تولد {friend.Name} مبارک!",
                Message = $"امروز تولد {friend.Name} است. به ویش‌لیستش سر بزن!",
                TargetUrl = $"/users/{friend.Id}/wishlist",
                CreatedAt = now
            });
        }

        if (newNotifications.Count > 0)
        {
            dbContext.Notifications.AddRange(newNotifications);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
