using System.Globalization;
using Chikado.Application.Notifications.Contracts;
using Chikado.Application.Notifications.Interfaces;
using Chikado.Application.Realtime;
using Chikado.Domain.Entities;
using Chikado.Domain.Enums;
using Chikado.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Chikado.Infrastructure.Jobs;

/// <summary>
/// Dispatches idempotent 10/7/1/0-day reminder notifications for accepted followee birthdays
/// and personal user calendar events within random Tehran time windows.
/// </summary>
public sealed class BirthdayReminderJob(
    ChikadoDbContext dbContext,
    IWebPushService webPushService,
    IRealtimeNotifier realtimeNotifier)
{
    private static readonly PersianCalendar PersianCalendar = new();
    public static readonly int[] ReminderOffsetsDays = [10, 7, 1, 0];

    public static string BuildMuteKey(string reminderGroupKey) => $"{reminderGroupKey}:muted";

    public async Task ExecuteAsync(
        DateTimeOffset? utcNowOverride = null,
        CancellationToken cancellationToken = default)
    {
        var now = utcNowOverride ?? DateTimeOffset.UtcNow;
        var tehranNow = ReminderScheduleSelector.ToTehranDateTime(now);
        var todayTehran = DateOnly.FromDateTime(tehranNow);

        var milestoneTargets = ReminderOffsetsDays
            .Select(offset =>
            {
                var targetDate = todayTehran.AddDays(offset);
                var dt = targetDate.ToDateTime(TimeOnly.MinValue);
                return new
                {
                    OffsetDays = offset,
                    JalaliYear = PersianCalendar.GetYear(dt),
                    JalaliMonth = PersianCalendar.GetMonth(dt),
                    JalaliDay = PersianCalendar.GetDayOfMonth(dt)
                };
            })
            .ToList();

        var existingSentSet = (await dbContext.SentReminders
            .AsNoTracking()
            .Select(s => new { s.RecipientUserId, s.DedupeKey })
            .ToListAsync(cancellationToken))
            .Select(s => (s.RecipientUserId, s.DedupeKey))
            .ToHashSet();

        var pendingNotifications = new List<Notification>();
        var pendingSentMarkers = new List<SentReminder>();

        // 1) Birthdays for all accepted followees (even one-way accepted follows)
        var followRelations = await dbContext.UserFollows
            .AsNoTracking()
            .Where(f => f.Status == FollowStatus.Accepted
                && f.Follower.IsPhoneVerified
                && f.Followee.IsPhoneVerified)
            .Select(f => new
            {
                RecipientId = f.FollowerId,
                FriendId = f.FolloweeId,
                FriendName = f.Followee.Name,
                FriendBirthDate = f.Followee.BirthDate
            })
            .ToListAsync(cancellationToken);

        foreach (var rel in followRelations)
        {
            var birthDt = rel.FriendBirthDate.ToDateTime(TimeOnly.MinValue);
            var birthJm = PersianCalendar.GetMonth(birthDt);
            var birthJd = PersianCalendar.GetDayOfMonth(birthDt);

            foreach (var milestone in milestoneTargets)
            {
                var effectiveDay = ReminderScheduleSelector.ResolveEffectiveJalaliDay(
                    PersianCalendar,
                    milestone.JalaliYear,
                    birthJm,
                    birthJd);

                if (birthJm != milestone.JalaliMonth || effectiveDay != milestone.JalaliDay)
                {
                    continue;
                }

                var groupKey = $"bday:{rel.FriendId:N}:{milestone.JalaliYear}";
                if (existingSentSet.Contains((rel.RecipientId, BuildMuteKey(groupKey))))
                {
                    continue;
                }

                var dedupeKey = $"{groupKey}:{milestone.OffsetDays}";
                if (!existingSentSet.Add((rel.RecipientId, dedupeKey)))
                {
                    continue;
                }

                var scheduledUtc = ReminderScheduleSelector.GetScheduledUtc(todayTehran, rel.RecipientId, dedupeKey);
                if (now < scheduledUtc)
                {
                    continue;
                }

                var (title, message) = BuildBirthdayCopy(rel.FriendName, milestone.OffsetDays);

                pendingNotifications.Add(new Notification
                {
                    RecipientUserId = rel.RecipientId,
                    ActorUserId = rel.FriendId,
                    Type = NotificationType.Event,
                    Title = title,
                    Message = message,
                    TargetUrl = $"/users/{rel.FriendId}/wishlist",
                    ReminderGroupKey = groupKey,
                    CreatedAt = now
                });

                pendingSentMarkers.Add(new SentReminder
                {
                    RecipientUserId = rel.RecipientId,
                    DedupeKey = dedupeKey,
                    ScheduledSlotUtc = scheduledUtc,
                    SentAt = now
                });
            }
        }

        // 2) Personal calendar events added by users themselves
        var userEvents = await dbContext.CalendarEvents
            .AsNoTracking()
            .Where(e => e.Source == CalendarEventSource.User && e.OwnerUserId != null)
            .ToListAsync(cancellationToken);

        foreach (var ev in userEvents)
        {
            var ownerId = ev.OwnerUserId!.Value;

            foreach (var milestone in milestoneTargets)
            {
                var yearAllowed = ev.Repeat == CalendarEventRepeat.Yearly
                    ? (!ev.JalaliYear.HasValue || milestone.JalaliYear >= ev.JalaliYear.Value)
                    : (!ev.JalaliYear.HasValue || ev.JalaliYear.Value == milestone.JalaliYear);

                if (!yearAllowed || ev.ExcludedYears.Contains(milestone.JalaliYear))
                {
                    continue;
                }

                var effectiveDay = ReminderScheduleSelector.ResolveEffectiveJalaliDay(
                    PersianCalendar,
                    milestone.JalaliYear,
                    ev.JalaliMonth,
                    ev.JalaliDay);

                if (ev.JalaliMonth != milestone.JalaliMonth || effectiveDay != milestone.JalaliDay)
                {
                    continue;
                }

                var groupKey = $"cevt:{ev.Id:N}:{milestone.JalaliYear}";
                if (existingSentSet.Contains((ownerId, BuildMuteKey(groupKey))))
                {
                    continue;
                }

                var dedupeKey = $"{groupKey}:{milestone.OffsetDays}";
                if (!existingSentSet.Add((ownerId, dedupeKey)))
                {
                    continue;
                }

                var scheduledUtc = ReminderScheduleSelector.GetScheduledUtc(todayTehran, ownerId, dedupeKey);
                if (now < scheduledUtc)
                {
                    continue;
                }

                var (title, message) = BuildEventCopy(ev.Title, milestone.OffsetDays);

                pendingNotifications.Add(new Notification
                {
                    RecipientUserId = ownerId,
                    Type = NotificationType.Event,
                    Title = title,
                    Message = message,
                    TargetUrl = "/calendar",
                    ReminderGroupKey = groupKey,
                    CreatedAt = now
                });

                pendingSentMarkers.Add(new SentReminder
                {
                    RecipientUserId = ownerId,
                    DedupeKey = dedupeKey,
                    ScheduledSlotUtc = scheduledUtc,
                    SentAt = now
                });
            }
        }

        if (pendingNotifications.Count == 0)
        {
            return;
        }

        dbContext.Notifications.AddRange(pendingNotifications);
        dbContext.SentReminders.AddRange(pendingSentMarkers);
        await dbContext.SaveChangesAsync(cancellationToken);

        foreach (var notif in pendingNotifications)
        {
            await realtimeNotifier.NotifyUserAsync(
                notif.RecipientUserId,
                new RealtimeEvent(
                    "notifications.updated",
                    ActorUserId: notif.ActorUserId,
                    Message: notif.Title),
                cancellationToken);

            await webPushService.SendToUserAsync(
                notif.RecipientUserId,
                new WebPushMessage(
                    notif.Title,
                    notif.Message,
                    notif.TargetUrl ?? "/notifications",
                    $"reminder-{notif.Id:N}"),
                cancellationToken);
        }
    }

    public static (string Title, string Message) BuildBirthdayCopy(string friendName, int offsetDays) =>
        offsetDays switch
        {
            10 => (
                $"۱۰ روز مونده به تولد {friendName}",
                "وقتشه ببینی چی دوست داره و برای خرید کادو مناسب برنامه‌ریزی کنی و رزروش کنی که کسی نخره"
            ),
            7 => (
                $"تولد {friendName} نزدیکه",
                $"یک هفته مونده به تولد {friendName}؛ وقتشه برای هدیه‌اش آماده بشی!"
            ),
            1 => (
                $"فردا تولد {friendName} هستش",
                $"فردا تولد {friendName} هستش یادت نره بهش تبریک بگی."
            ),
            0 => (
                $"امروز تولد {friendName} هستش",
                $"امروز تولد {friendName} هستش؛ وقتشه بهش تبریک بگی و خوشحالش کنی!"
            ),
            _ => (
                $"یادآور تولد {friendName}",
                $"تولد {friendName} نزدیک است."
            )
        };

    public static (string Title, string Message) BuildEventCopy(string eventTitle, int offsetDays) =>
        offsetDays switch
        {
            10 => ($"۱۰ روز مونده تا {eventTitle}", $"۱۰ روز مونده تا {eventTitle}"),
            7 => ($"یک هفته مونده {eventTitle}", $"یک هفته مونده {eventTitle}"),
            1 => ($"یک روز مونده تا {eventTitle}", $"یک روز مونده تا {eventTitle}"),
            0 => ($"امروز {eventTitle} هستش", $"امروز {eventTitle} هستش؛ فراموش نکن!"),
            _ => (eventTitle, eventTitle)
        };
}
