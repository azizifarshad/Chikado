namespace Chikado.Application.Notifications.Contracts;

public sealed record NotificationUserDto(
    Guid Id,
    string Name,
    string Username,
    string Avatar,
    bool IsFollowing,
    string FollowStatus = "none",
    string IncomingFollowStatus = "none");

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
    bool IsReminderMuted = false);
