using Chikado.Application.Contacts.Contracts;

namespace Chikado.Application.Contacts.Interfaces;

public interface IContactService
{
    Task<IReadOnlyList<ContactDto>> GetContactsAsync(Guid ownerId, CancellationToken cancellationToken = default);
    Task<(bool Succeeded, int StatusCode, string Message, ContactDto? Contact)> AddContactAsync(
        Guid ownerId,
        Guid targetUserId,
        CancellationToken cancellationToken = default);
    Task<(bool Succeeded, int StatusCode, string Message, ContactDto? Contact)> UpdateContactAsync(
        Guid ownerId,
        Guid contactId,
        string name,
        CancellationToken cancellationToken = default);
    Task<bool> DeleteContactAsync(Guid ownerId, Guid contactId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MatchedPhoneContactDto>> MatchPhonesAsync(
        Guid ownerId,
        IReadOnlyList<MatchPhoneEntry> entries,
        CancellationToken cancellationToken = default);
}
