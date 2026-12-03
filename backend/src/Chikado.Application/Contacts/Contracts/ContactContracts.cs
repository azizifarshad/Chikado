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

public sealed record MatchPhoneEntry(string? Name, string PhoneNumber);

public sealed record MatchPhonesRequest(IReadOnlyList<MatchPhoneEntry> Entries);

public sealed record MatchedPhoneUserDto(
    Guid UserId,
    string Name,
    string Username,
    string Avatar,
    bool IsFollowing = false,
    bool IsMutualFollow = false,
    string FollowStatus = "none",
    string IncomingFollowStatus = "none");

public sealed record MatchedPhoneContactDto(
    string ContactName,
    string PhoneNumber,
    string? NormalizedPhone,
    MatchedPhoneUserDto? RegisteredUser);
