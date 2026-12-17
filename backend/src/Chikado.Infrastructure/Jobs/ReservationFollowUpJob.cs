using Chikado.Application.Notifications.Contracts;
using Chikado.Application.Notifications.Interfaces;
using Chikado.Application.Realtime;
using Chikado.Domain.Entities;
using Chikado.Domain.Enums;
using Chikado.Infrastructure.Persistence;
using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace Chikado.Infrastructure.Jobs;

/// <summary>
/// Expires active gift reservations two days after their target date and dispatches
/// follow-up notifications to both reserver and wishlist owner while preserving reserver anonymity.
/// </summary>
public sealed class ReservationFollowUpJob(
    ChikadoDbContext dbContext,
    IWebPushService webPushService,
    IRealtimeNotifier realtimeNotifier)
{
    [DisableConcurrentExecution(timeoutInSeconds: 60)]
    public async Task ExecuteAsync(
        DateTimeOffset? utcNowOverride = null,
        CancellationToken cancellationToken = default)
    {
        var now = utcNowOverride ?? DateTimeOffset.UtcNow;
        var tehranNow = ReminderScheduleSelector.ToTehranDateTime(now);
        var todayTehran = DateOnly.FromDateTime(tehranNow);
        var cutoffTargetDate = todayTehran.AddDays(-2);

        var dueReservations = await dbContext.GiftReservations
            .Include(r => r.WishlistItem)
                .ThenInclude(i => i.Wishlist)
                    .ThenInclude(w => w.Owner)
            .Include(r => r.Reserver)
            .Where(r => r.Status == ReservationStatus.Active
                && r.FollowUpSentAt == null
                && r.TargetDate <= cutoffTargetDate)
            .ToListAsync(cancellationToken);

        if (dueReservations.Count == 0)
        {
            return;
        }

        var pendingNotifications = new List<Notification>();

        foreach (var reservation in dueReservations)
        {
            var dueDate = reservation.TargetDate.AddDays(2);
            var scheduledUtc = ReminderScheduleSelector.GetScheduledUtc(
                dueDate,
                reservation.ReserverId,
                $"reservation-followup:{reservation.Id:N}");

            if (now < scheduledUtc)
            {
                continue;
            }

            var item = reservation.WishlistItem;
            var owner = item.Wishlist.Owner;

            reservation.Status = ReservationStatus.Expired;
            reservation.FollowUpSentAt = now;

            var targetUrl = $"/users/{owner.Id}/wishlist/{item.Id}";

            pendingNotifications.Add(new Notification
            {
                RecipientUserId = reservation.ReserverId,
                ActorUserId = owner.Id,
                GiftItemId = item.Id,
                ReservationId = reservation.Id,
                Type = NotificationType.Gift,
                ActionKind = NotificationActionKinds.ReservationReserverFollowUp,
                Title = "پیگیری کادوی رزروشده",
                Message = $"از تاریخ مشخص‌شده برای کادوی «{item.Title}» برای {owner.Name} دو روز گذشته است؛ آیا این کادو را برایش خریدی؟",
                TargetUrl = targetUrl,
                CreatedAt = now
            });

            // Never set ActorUserId on the owner follow-up notification so reserver identity stays hidden.
            pendingNotifications.Add(new Notification
            {
                RecipientUserId = owner.Id,
                ActorUserId = null,
                GiftItemId = item.Id,
                ReservationId = reservation.Id,
                Type = NotificationType.Gift,
                ActionKind = NotificationActionKinds.ReservationOwnerFollowUp,
                Title = "پیگیری دریافت هدیه",
                Message = $"آیا کادوی «{item.Title}» از لیست کادویت را گرفتی؟",
                TargetUrl = targetUrl,
                CreatedAt = now
            });
        }

        if (pendingNotifications.Count == 0)
        {
            return;
        }

        dbContext.Notifications.AddRange(pendingNotifications);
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
                    $"reservation-followup-{notif.Id:N}"),
                cancellationToken);
        }
    }
}
