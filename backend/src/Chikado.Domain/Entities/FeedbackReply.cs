namespace Chikado.Domain.Entities;

public sealed class FeedbackReply
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid FeedbackId { get; set; }
    public Guid? AdminUserId { get; set; }
    public required string Message { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public Feedback Feedback { get; set; } = null!;
    public User? AdminUser { get; set; }
}
