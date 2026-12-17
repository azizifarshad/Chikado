namespace Chikado.Application.Notifications.Contracts;

public static class NotificationActionKinds
{
    public const string ReservationReserverFollowUp = "reservation_reserver_followup";
    public const string ReservationOwnerFollowUp = "reservation_owner_followup";
}

public sealed record NotificationUserDto(
    Guid Id,
    string Name,
    string Username,
    string Avatar,
    bool IsFollowing,
    string FollowStatus = "none",
    string IncomingFollowStatus = "none");

public sealed record NotificationGiftDto(
    Guid Id,
    string Title,
    string Image);

public sealed record RespondReservationFollowUpRequest(string Answer);

public sealed record NotificationDto(
    Guid Id,
    string Type,
    string Title,
    string Message,
    string Time,
    DateTimeOffset CreatedAt,
    bool IsRead,
    NotificationUserDto? User,
    string? TargetUrl,
    string? ReminderGroupKey = null,
    bool IsReminderMuted = false,
    NotificationGiftDto? Gift = null,
    string? ActionKind = null,
    string? ActionResponse = null);
