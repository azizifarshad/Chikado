namespace Chikado.Domain.Entities;

public sealed class SentReminder
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid RecipientUserId { get; set; }
    public required string DedupeKey { get; set; }
    public DateTimeOffset ScheduledSlotUtc { get; set; }
    public DateTimeOffset SentAt { get; set; } = DateTimeOffset.UtcNow;

    public User RecipientUser { get; set; } = null!;
}
