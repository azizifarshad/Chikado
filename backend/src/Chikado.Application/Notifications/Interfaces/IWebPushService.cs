using Chikado.Application.Notifications.Contracts;

namespace Chikado.Application.Notifications.Interfaces;

public interface IWebPushService
{
    bool IsConfigured { get; }
    string PublicKey { get; }

    Task UpsertSubscriptionAsync(
        Guid userId,
        UpsertPushSubscriptionRequest request,
        CancellationToken cancellationToken = default);

    Task RemoveSubscriptionAsync(
        Guid userId,
        string endpoint,
        CancellationToken cancellationToken = default);

    Task SendToUserAsync(
        Guid userId,
        WebPushMessage message,
        CancellationToken cancellationToken = default);
}
