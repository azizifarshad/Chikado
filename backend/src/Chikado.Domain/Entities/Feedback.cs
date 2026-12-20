namespace Chikado.Domain.Entities;

public sealed class Feedback
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid UserId { get; set; }
    public required string Message { get; set; }
    public string[] ImageUrls { get; set; } = [];
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public User User { get; set; } = null!;
    public ICollection<FeedbackReply> Replies { get; set; } = [];
}
