using Chikado.Application.Realtime;
using Chikado.Application.Users;
using Chikado.Domain.Enums;
using Chikado.Infrastructure.Realtime;
using Xunit;

namespace Chikado.UnitTests;

public sealed class RealtimeTests
{
    [Fact]
    public async Task SseRealtimeNotifier_DeliversEventsToSubscribedUserOnly_AndCleansUpOnUnsubscribe()
    {
        var notifier = new SseRealtimeNotifier();
        var aliceId = Guid.NewGuid();
        var bobId = Guid.NewGuid();

        var (connAlice, readerAlice) = notifier.Subscribe(aliceId);
        var (connBob, readerBob) = notifier.Subscribe(bobId);

        await notifier.NotifyUserAsync(aliceId, new RealtimeEvent(
            "follow.requested",
            ActorUserId: bobId,
            ActorName: "Bob",
            IncomingFollowStatus: "pending",
            Message: "Bob requested to follow you"));

        Assert.True(readerAlice.TryRead(out var received));
        Assert.Equal("follow.requested", received!.Type);
        Assert.Equal(bobId, received.ActorUserId);
        Assert.Equal("Bob", received.ActorName);
        Assert.NotNull(received.OccurredAt);
        Assert.False(readerBob.TryRead(out _));

        notifier.Unsubscribe(aliceId, connAlice);
        notifier.Unsubscribe(bobId, connBob);

        Assert.True(readerAlice.Completion.IsCompleted);
        Assert.True(readerBob.Completion.IsCompleted);
    }

    [Theory]
    [InlineData(null, "none")]
    [InlineData(FollowStatus.Pending, "pending")]
    [InlineData(FollowStatus.Accepted, "accepted")]
    public void FollowStatusMapper_MapsAllValuesConsistently(FollowStatus? status, string expected)
    {
        Assert.Equal(expected, FollowStatusMapper.ToApiString(status));
    }
}
