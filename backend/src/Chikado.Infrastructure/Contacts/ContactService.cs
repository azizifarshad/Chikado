using Chikado.Application.Auth;
using Chikado.Application.Contacts.Contracts;
using Chikado.Application.Contacts.Interfaces;
using Chikado.Application.Users;
using Chikado.Domain.Entities;
using Chikado.Domain.Enums;
using Chikado.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Chikado.Infrastructure.Contacts;

public sealed class ContactService(ChikadoDbContext dbContext) : IContactService
{
    public async Task<IReadOnlyList<ContactDto>> GetContactsAsync(Guid ownerId, CancellationToken cancellationToken = default)
    {
        var rows = await dbContext.Contacts
            .AsNoTracking()
            .Where(c => c.OwnerId == ownerId)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new
            {
                c.Id,
                c.TargetUserId,
                c.DisplayName,
                c.TargetUser.Username,
                c.TargetUser.AvatarUrl,
                c.TargetUser.Gender
            })
            .ToListAsync(cancellationToken);

        if (rows.Count == 0)
        {
            return [];
        }

        var targetIds = rows.Select(r => r.TargetUserId).Distinct().ToList();
        var (outgoingMap, incomingMap) = await LoadFollowStatusesAsync(ownerId, targetIds, cancellationToken);

        return rows.Select(c => BuildContactDto(
            c.Id,
            c.TargetUserId,
            c.DisplayName,
            c.Username,
            DefaultAvatars.Resolve(c.AvatarUrl, c.Gender),
            outgoingMap,
            incomingMap)).ToList();
    }

    public async Task<(bool Succeeded, int StatusCode, string Message, ContactDto? Contact)> AddContactAsync(
        Guid ownerId,
        Guid targetUserId,
        CancellationToken cancellationToken = default)
    {
        if (ownerId == targetUserId)
        {
            return (false, 400, "نمی‌توانید خودتان را به مخاطبین اضافه کنید.", null);
        }

        var existing = await dbContext.Contacts
            .Include(c => c.TargetUser)
            .FirstOrDefaultAsync(c => c.OwnerId == ownerId && c.TargetUserId == targetUserId, cancellationToken);

        if (existing is not null)
        {
            var (outMap, inMap) = await LoadFollowStatusesAsync(ownerId, [existing.TargetUserId], cancellationToken);
            return (true, 200, "Contact already exists.", BuildContactDto(
                existing.Id,
                existing.TargetUserId,
                existing.DisplayName,
                existing.TargetUser.Username,
                DefaultAvatars.Resolve(existing.TargetUser.AvatarUrl, existing.TargetUser.Gender),
                outMap,
                inMap));
        }

        var target = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == targetUserId && u.IsPhoneVerified, cancellationToken);
        if (target is null)
        {
            return (false, 404, "کاربر مورد نظر یافت نشد.", null);
        }

        var contact = new Contact
        {
            OwnerId = ownerId,
            TargetUserId = target.Id,
            DisplayName = target.Name
        };

        dbContext.Contacts.Add(contact);
        await dbContext.SaveChangesAsync(cancellationToken);

        var (outgoingMap, incomingMap) = await LoadFollowStatusesAsync(ownerId, [target.Id], cancellationToken);
        return (true, 201, "Contact added.", BuildContactDto(
            contact.Id,
            target.Id,
            contact.DisplayName,
            target.Username,
            DefaultAvatars.Resolve(target.AvatarUrl, target.Gender),
            outgoingMap,
            incomingMap));
    }

    public async Task<(bool Succeeded, int StatusCode, string Message, ContactDto? Contact)> UpdateContactAsync(
        Guid ownerId,
        Guid contactId,
        string name,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return (false, 400, "نام مخاطب الزامی است.", null);
        }

        var contact = await dbContext.Contacts
            .Include(c => c.TargetUser)
            .FirstOrDefaultAsync(c => c.Id == contactId && c.OwnerId == ownerId, cancellationToken);
        if (contact is null)
        {
            return (false, 404, "مخاطب مورد نظر یافت نشد.", null);
        }

        contact.DisplayName = name.Trim();
        await dbContext.SaveChangesAsync(cancellationToken);

        var (outgoingMap, incomingMap) = await LoadFollowStatusesAsync(ownerId, [contact.TargetUserId], cancellationToken);
        return (true, 200, "Contact updated.", BuildContactDto(
            contact.Id,
            contact.TargetUserId,
            contact.DisplayName,
            contact.TargetUser.Username,
            DefaultAvatars.Resolve(contact.TargetUser.AvatarUrl, contact.TargetUser.Gender),
            outgoingMap,
            incomingMap));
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

    public async Task<IReadOnlyList<MatchedPhoneContactDto>> MatchPhonesAsync(
        Guid ownerId,
        IReadOnlyList<MatchPhoneEntry> entries,
        CancellationToken cancellationToken = default)
    {
        if (entries.Count == 0)
        {
            return [];
        }

        var normalizedEntries = new List<(string ContactName, string RawPhone, string? NormalizedPhone)>();
        var seenKeys = new HashSet<string>(StringComparer.Ordinal);

        foreach (var entry in entries.Take(500))
        {
            var rawPhone = entry.PhoneNumber?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(rawPhone))
            {
                continue;
            }

            var normalized = PhoneNormalizer.NormalizeIranPhone(rawPhone);
            var dedupeKey = normalized ?? rawPhone;
            if (!seenKeys.Add(dedupeKey))
            {
                continue;
            }

            var contactName = string.IsNullOrWhiteSpace(entry.Name) ? rawPhone : entry.Name.Trim();
            normalizedEntries.Add((contactName, rawPhone, normalized));
        }

        if (normalizedEntries.Count == 0)
        {
            return [];
        }

        var lookupPhones = normalizedEntries
            .Where(e => e.NormalizedPhone is not null)
            .Select(e => e.NormalizedPhone!)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var matchedUsers = lookupPhones.Count == 0
            ? []
            : await dbContext.Users
                .AsNoTracking()
                .Where(u => u.IsPhoneVerified && u.Id != ownerId && lookupPhones.Contains(u.PhoneNumber))
                .Select(u => new
                {
                    u.Id,
                    u.PhoneNumber,
                    u.Name,
                    u.Username,
                    u.AvatarUrl,
                    u.Gender
                })
                .ToListAsync(cancellationToken);

        var matchedIds = matchedUsers.Select(u => u.Id).ToList();
        var (outgoingMap, incomingMap) = await LoadFollowStatusesAsync(ownerId, matchedIds, cancellationToken);

        var userByPhone = matchedUsers.ToDictionary(
            u => u.PhoneNumber,
            u =>
            {
                var hasOut = outgoingMap.TryGetValue(u.Id, out var outStatus);
                var hasIn = incomingMap.TryGetValue(u.Id, out var inStatus);
                var isFollowing = hasOut && outStatus == FollowStatus.Accepted;
                var isMutual = isFollowing && hasIn && inStatus == FollowStatus.Accepted;

                return new MatchedPhoneUserDto(
                    u.Id,
                    u.Name,
                    u.Username,
                    DefaultAvatars.Resolve(u.AvatarUrl, u.Gender),
                    isFollowing,
                    isMutual,
                    hasOut ? FollowStatusMapper.ToApiString(outStatus) : "none",
                    hasIn ? FollowStatusMapper.ToApiString(inStatus) : "none");
            },
            StringComparer.Ordinal);

        return normalizedEntries
            .Select(e =>
            {
                MatchedPhoneUserDto? matchedUser = e.NormalizedPhone is not null && userByPhone.TryGetValue(e.NormalizedPhone, out var found)
                    ? found
                    : null;

                return new MatchedPhoneContactDto(
                    e.ContactName,
                    e.RawPhone,
                    e.NormalizedPhone,
                    matchedUser);
            })
            .OrderByDescending(x => x.RegisteredUser is not null)
            .ThenBy(x => x.ContactName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private async Task<(Dictionary<Guid, FollowStatus> Outgoing, Dictionary<Guid, FollowStatus> Incoming)> LoadFollowStatusesAsync(
        Guid ownerId,
        IReadOnlyCollection<Guid> targetIds,
        CancellationToken cancellationToken)
    {
        var outgoing = new Dictionary<Guid, FollowStatus>();
        var incoming = new Dictionary<Guid, FollowStatus>();

        if (targetIds.Count == 0)
        {
            return (outgoing, incoming);
        }

        var relRows = await dbContext.UserFollows
            .AsNoTracking()
            .Where(f => (f.FollowerId == ownerId && targetIds.Contains(f.FolloweeId))
                     || (f.FolloweeId == ownerId && targetIds.Contains(f.FollowerId)))
            .Select(f => new { f.FollowerId, f.FolloweeId, f.Status })
            .ToListAsync(cancellationToken);

        foreach (var row in relRows)
        {
            if (row.FollowerId == ownerId)
            {
                outgoing[row.FolloweeId] = row.Status;
            }
            if (row.FolloweeId == ownerId)
            {
                incoming[row.FollowerId] = row.Status;
            }
        }

        return (outgoing, incoming);
    }

    private static ContactDto BuildContactDto(
        Guid id,
        Guid userId,
        string name,
        string username,
        string avatar,
        Dictionary<Guid, FollowStatus> outgoingMap,
        Dictionary<Guid, FollowStatus> incomingMap)
    {
        var hasOut = outgoingMap.TryGetValue(userId, out var outStatus);
        var hasIn = incomingMap.TryGetValue(userId, out var inStatus);
        var isFollowing = hasOut && outStatus == FollowStatus.Accepted;
        var isMutual = isFollowing && hasIn && inStatus == FollowStatus.Accepted;

        return new ContactDto(
            id,
            userId,
            name,
            username,
            avatar,
            isFollowing,
            isMutual,
            hasOut ? FollowStatusMapper.ToApiString(outStatus) : "none",
            hasIn ? FollowStatusMapper.ToApiString(inStatus) : "none");
    }
}
