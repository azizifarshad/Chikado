using Chikado.Application.Contacts.Contracts;
using Chikado.Application.Contacts.Interfaces;
using Chikado.Domain.Entities;
using Chikado.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Chikado.Infrastructure.Contacts;

public sealed class ContactService(ChikadoDbContext dbContext) : IContactService
{
    private const string DefaultAvatar = "/images/avatar-placeholder.jpg";

    public async Task<IReadOnlyList<ContactDto>> GetContactsAsync(Guid ownerId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Contacts
            .AsNoTracking()
            .Where(c => c.OwnerId == ownerId)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new ContactDto(
                c.Id,
                c.TargetUserId,
                c.DisplayName,
                c.TargetUser.Username,
                c.TargetUser.AvatarUrl ?? DefaultAvatar))
            .ToListAsync(cancellationToken);
    }

    public async Task<(bool Succeeded, int StatusCode, string Message, ContactDto? Contact)> AddContactAsync(
        Guid ownerId,
        Guid targetUserId,
        CancellationToken cancellationToken = default)
    {
        if (ownerId == targetUserId)
        {
            return (false, 400, "Cannot add yourself as a contact.", null);
        }

        var existing = await dbContext.Contacts
            .Include(c => c.TargetUser)
            .FirstOrDefaultAsync(c => c.OwnerId == ownerId && c.TargetUserId == targetUserId, cancellationToken);

        if (existing is not null)
        {
            return (true, 200, "Contact already exists.", new ContactDto(
                existing.Id,
                existing.TargetUserId,
                existing.DisplayName,
                existing.TargetUser.Username,
                existing.TargetUser.AvatarUrl ?? DefaultAvatar));
        }

        var target = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == targetUserId && u.IsPhoneVerified, cancellationToken);
        if (target is null)
        {
            return (false, 404, "Target user not found.", null);
        }

        var contact = new Contact
        {
            OwnerId = ownerId,
            TargetUserId = target.Id,
            DisplayName = target.Name
        };

        dbContext.Contacts.Add(contact);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (true, 201, "Contact added.", new ContactDto(
            contact.Id,
            target.Id,
            contact.DisplayName,
            target.Username,
            target.AvatarUrl ?? DefaultAvatar));
    }

    public async Task<(bool Succeeded, int StatusCode, string Message, ContactDto? Contact)> UpdateContactAsync(
        Guid ownerId,
        Guid contactId,
        string name,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return (false, 400, "Contact name is required.", null);
        }

        var contact = await dbContext.Contacts
            .Include(c => c.TargetUser)
            .FirstOrDefaultAsync(c => c.Id == contactId && c.OwnerId == ownerId, cancellationToken);
        if (contact is null)
        {
            return (false, 404, "Contact not found.", null);
        }

        contact.DisplayName = name.Trim();
        await dbContext.SaveChangesAsync(cancellationToken);

        return (true, 200, "Contact updated.", new ContactDto(
            contact.Id,
            contact.TargetUserId,
            contact.DisplayName,
            contact.TargetUser.Username,
            contact.TargetUser.AvatarUrl ?? DefaultAvatar));
    }

    public async Task<bool> DeleteContactAsync(Guid ownerId, Guid contactId, CancellationToken cancellationToken = default)
    {
        var contact = await dbContext.Contacts
            .FirstOrDefaultAsync(c => c.Id == contactId && c.OwnerId == ownerId, cancellationToken);
        if (contact is null)
        {
            return false;
        }

        dbContext.Contacts.Remove(contact);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
