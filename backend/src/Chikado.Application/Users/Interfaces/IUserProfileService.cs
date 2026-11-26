using Chikado.Application.Users.Contracts;

namespace Chikado.Application.Users.Interfaces;

public interface IUserProfileService
{
    Task<MyProfileResponse?> GetMyProfileAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserProfileDto?> UpdateMyProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken = default);
    Task<string?> UpdateAvatarAsync(Guid userId, Stream content, string fileName, string contentType, CancellationToken cancellationToken = default);
    Task<string?> UpdateCoverAsync(Guid userId, Stream content, string fileName, string contentType, CancellationToken cancellationToken = default);
    Task<UserProfileDto?> GetUserByIdAsync(Guid targetUserId, Guid? requesterId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserProfileDto>> SearchUsersAsync(string query, Guid? requesterId, CancellationToken cancellationToken = default);
    Task<(bool Succeeded, int StatusCode, string Message, FollowResultDto? Result)> SetFollowAsync(
        Guid requesterId,
        Guid targetUserId,
        bool? follow,
        CancellationToken cancellationToken = default);
}
