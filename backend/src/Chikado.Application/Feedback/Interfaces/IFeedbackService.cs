using Chikado.Application.Feedback.Contracts;

namespace Chikado.Application.Feedback.Interfaces;

public interface IFeedbackService
{
    Task<IReadOnlyList<FeedbackItemDto>> GetFeedbacksAsync(
        Guid requesterId,
        bool includeAllForAdmin = true,
        CancellationToken cancellationToken = default);

    Task<(bool Succeeded, int StatusCode, string Message, FeedbackItemDto? Feedback)> CreateFeedbackAsync(
        Guid requesterId,
        CreateFeedbackRequest request,
        CancellationToken cancellationToken = default);

    Task<(bool Succeeded, int StatusCode, string Message, FeedbackItemDto? Feedback)> AddReplyAsync(
        Guid actingAdminId,
        Guid feedbackId,
        CreateFeedbackReplyRequest request,
        CancellationToken cancellationToken = default);

    Task<(bool Succeeded, int StatusCode, string Message)> DeleteFeedbackAsync(
        Guid feedbackId,
        CancellationToken cancellationToken = default);
}
