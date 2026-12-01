namespace Chikado.Application.Contacts.Contracts;

public sealed record ContactDto(
    Guid Id,
    Guid UserId,
    string Name,
    string Username,
    string Avatar,
    bool IsFollowing = false,
    bool IsMutualFollow = false,
    string FollowStatus = "none",
    string IncomingFollowStatus = "none");

public sealed record CreateContactRequest(Guid UserId);

public sealed record UpdateContactRequest(string Name);
