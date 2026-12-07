namespace Chikado.Application.Admin.Contracts;

public sealed record AdminUserSummaryDto(
    Guid Id,
    string Username,
    string Name,
    string PhoneNumber,
    DateOnly BirthDate,
    string Gender,
    string? Bio,
    string Avatar,
    string Role,
    bool IsPhoneVerified,
    DateTimeOffset CreatedAt,
    int ContactsCount,
    int FollowersCount,
    int FollowingCount);

public sealed record AdminUpdateUserRequest(
    string? Name = null,
    string? Username = null,
    string? PhoneNumber = null,
    DateOnly? BirthDate = null,
    string? Gender = null,
    string? Bio = null,
    string? Role = null,
    bool? IsPhoneVerified = null,
    string? NewPassword = null);

public sealed record AdminContactItemDto(
    Guid ContactId,
    Guid UserId,
    string SavedName,
    string Name,
    string Username,
    string PhoneNumber,
    string Avatar,
    DateTimeOffset CreatedAt);

public sealed record AdminFollowUserDto(
    Guid UserId,
    string Name,
    string Username,
    string PhoneNumber,
    string Avatar,
    DateTimeOffset ConnectedAt);

public sealed record AdminUserRelationsDto(
    Guid UserId,
    string Name,
    string Username,
    string PhoneNumber,
    string Avatar,
    IReadOnlyList<AdminContactItemDto> Contacts,
    IReadOnlyList<AdminFollowUserDto> Followers,
    IReadOnlyList<AdminFollowUserDto> Following);
