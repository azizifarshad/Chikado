using Chikado.Application.Users.Contracts;

namespace Chikado.Application.Users.Interfaces;

public interface IUserProfileService
{
    Task<MyProfileResponse?> GetMyProfileAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<(bool Succeeded, int StatusCode, string Message, UserProfileDto? Profile)> UpdateMyProfileAsync(
        Guid userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default);
    Task<string?> UpdateAvatarAsync(Guid userId, Stream content, string fileName, string contentType, CancellationToken cancellationToken = default);
    Task<string?> UpdateCoverAsync(Guid userId, Stream content, string fileName, string contentType, CancellationToken cancellationToken = default);
    Task<string?> DeleteAvatarAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<string?> DeleteCoverAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserProfileDto?> GetUserByIdAsync(Guid targetUserId, Guid? requesterId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserProfileDto>> SearchUsersAsync(string query, Guid? requesterId, CancellationToken cancellationToken = default);
    Task<(bool Succeeded, int StatusCode, string Message, FollowResultDto? Result)> SetFollowAsync(
        Guid requesterId,
        Guid targetUserId,
        bool? follow,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FollowUserDto>> GetFollowersAsync(Guid targetUserId, Guid? requesterId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FollowUserDto>> GetFollowingAsync(Guid targetUserId, Guid? requesterId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FollowUserDto>> GetPendingFollowRequestsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FollowUserDto>> GetSentFollowRequestsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<(bool Succeeded, int StatusCode, string Message, FollowActionResultDto? Result)> RespondToFollowRequestAsync(
        Guid userId,
        Guid followerId,
        bool accept,
        CancellationToken cancellationToken = default);
    Task<(bool Succeeded, int StatusCode, string Message, FollowActionResultDto? Result)> RemoveFollowerAsync(
        Guid userId,
        Guid followerId,
        CancellationToken cancellationToken = default);
}
