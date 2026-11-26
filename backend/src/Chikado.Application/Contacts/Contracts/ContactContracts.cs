namespace Chikado.Application.Contacts.Contracts;

public sealed record ContactDto(
    Guid Id,
    Guid UserId,
    string Name,
    string Username,
    string Avatar);

public sealed record CreateContactRequest(Guid UserId);

public sealed record UpdateContactRequest(string Name);
