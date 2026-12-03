namespace Chikado.Application.Notifications.Contracts;

public sealed record PushSubscriptionKeysDto(string P256dh, string Auth);

public sealed record UpsertPushSubscriptionRequest(
    string Endpoint,
    PushSubscriptionKeysDto Keys,
    string? UserAgent = null);

public sealed record UnsubscribePushRequest(string Endpoint);

public sealed record WebPushMessage(
    string Title,
    string Body,
    string Url = "/notifications",
    string Tag = "chikado-notification");
