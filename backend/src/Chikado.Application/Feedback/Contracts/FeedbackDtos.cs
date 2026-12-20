namespace Chikado.Application.Feedback.Contracts;

public sealed record FeedbackAuthorDto(
    Guid Id,
    string Name,
    string Username,
    string Avatar);

public sealed record FeedbackReplyDto(
    Guid Id,
    string Message,
    FeedbackAuthorDto? Admin,
    DateTimeOffset CreatedAt);

public sealed record FeedbackItemDto(
    Guid Id,
    string Message,
    IReadOnlyList<string> ImageUrls,
    FeedbackAuthorDto Author,
    bool IsMine,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<FeedbackReplyDto> Replies);

public sealed record CreateFeedbackRequest(
    string? Message,
    IReadOnlyList<string>? ImageUrls);

public sealed record CreateFeedbackReplyRequest(
    string Message);
