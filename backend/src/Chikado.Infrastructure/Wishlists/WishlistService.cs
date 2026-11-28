using Chikado.Application.Users;
using Chikado.Application.Wishlists.Contracts;
using Chikado.Application.Wishlists.Interfaces;
using Chikado.Domain.Entities;
using Chikado.Domain.Enums;
using Chikado.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Chikado.Infrastructure.Wishlists;

public sealed class WishlistService(ChikadoDbContext dbContext) : IWishlistService
{
    private const string DefaultItemImage = "/images/wishlist-1.jpg";

    public async Task<WishlistDataDto?> GetWishlistByUserIdAsync(
        Guid targetUserId,
        Guid? requesterId,
        CancellationToken cancellationToken = default)
    {
        var owner = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == targetUserId && u.IsPhoneVerified, cancellationToken);
        if (owner is null)
        {
            return null;
        }

        var wishlist = await dbContext.Wishlists
            .AsNoTracking()
            .Include(w => w.Items)
                .ThenInclude(i => i.Reservations.Where(r => r.Status == ReservationStatus.Active))
                    .ThenInclude(r => r.Reserver)
            .Include(w => w.Items)
                .ThenInclude(i => i.Favorites)
            .FirstOrDefaultAsync(w => w.OwnerId == targetUserId, cancellationToken);

        var isOwner = requesterId.HasValue && requesterId.Value == targetUserId;
        var items = wishlist?.Items
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => MapItem(i, isOwner, requesterId))
            .ToList() ?? [];

        return new WishlistDataDto(
            new WishlistOwnerDto(owner.Id, owner.Name, owner.Username, DefaultAvatars.Resolve(owner.AvatarUrl, owner.Gender)),
            wishlist?.Title ?? $"ویش‌لیست {owner.Name}",
            items);
    }

    public async Task<WishlistItemDetailDto?> GetWishlistItemAsync(
        Guid targetUserId,
        Guid itemId,
        Guid? requesterId,
        CancellationToken cancellationToken = default)
    {
        var item = await dbContext.WishlistItems
            .AsNoTracking()
            .Include(i => i.Wishlist)
                .ThenInclude(w => w.Owner)
            .Include(i => i.Reservations.Where(r => r.Status == ReservationStatus.Active))
                .ThenInclude(r => r.Reserver)
            .Include(i => i.Favorites)
            .FirstOrDefaultAsync(i => i.Id == itemId && i.Wishlist.OwnerId == targetUserId, cancellationToken);

        if (item is null)
        {
            return null;
        }

        var isOwner = requesterId.HasValue && requesterId.Value == targetUserId;
        var owner = item.Wishlist.Owner;

        return new WishlistItemDetailDto(
            new WishlistOwnerDto(owner.Id, owner.Name, owner.Username, DefaultAvatars.Resolve(owner.AvatarUrl, owner.Gender)),
            MapItem(item, isOwner, requesterId));
    }

    public async Task<(bool Succeeded, int StatusCode, string Message, WishlistEntryDto? Item)> CreateItemAsync(
        Guid requesterId,
        Guid targetUserId,
        CreateWishlistItemRequest request,
        CancellationToken cancellationToken = default)
    {
        if (requesterId != targetUserId)
        {
            return (false, 403, "You can only add items to your own wishlist.", null);
        }

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return (false, 400, "Item title is required.", null);
        }

        if (request.Price is < 0)
        {
            return (false, 400, "Price cannot be negative.", null);
        }

        if (!IsSafeOptionalUrl(request.Link))
        {
            return (false, 400, "Shop link must be an HTTP or HTTPS URL.", null);
        }

        var owner = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == targetUserId, cancellationToken);
        if (owner is null)
        {
            return (false, 404, "User not found.", null);
        }

        var wishlist = await dbContext.Wishlists.FirstOrDefaultAsync(w => w.OwnerId == targetUserId, cancellationToken);
        if (wishlist is null)
        {
            wishlist = new Wishlist
            {
                OwnerId = targetUserId,
                Title = $"ویش‌لیست {owner.Name}"
            };
            dbContext.Wishlists.Add(wishlist);
        }

        var item = new WishlistItem
        {
            WishlistId = wishlist.Id,
            Title = request.Title.Trim(),
            Price = request.Price ?? 0m,
            Brand = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            ImageUrl = string.IsNullOrWhiteSpace(request.Image) ? DefaultItemImage : request.Image.Trim(),
            Size = string.IsNullOrWhiteSpace(request.Size) ? null : request.Size.Trim(),
            Colors = request.Colors ?? [],
            ShopUrl = string.IsNullOrWhiteSpace(request.Link) ? null : request.Link.Trim()
        };

        dbContext.WishlistItems.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (true, 201, "Wishlist item created.", MapItem(item, isOwner: true, requesterId));
    }

    public async Task<(bool Succeeded, int StatusCode, string Message, WishlistEntryDto? Item)> UpdateItemAsync(
        Guid requesterId,
        Guid itemId,
        UpdateWishlistItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var item = await dbContext.WishlistItems
            .Include(i => i.Wishlist)
            .Include(i => i.Reservations.Where(r => r.Status == ReservationStatus.Active))
            .FirstOrDefaultAsync(i => i.Id == itemId, cancellationToken);

        if (item is null)
        {
            return (false, 404, "Wishlist item not found.", null);
        }

        if (item.Wishlist.OwnerId != requesterId)
        {
            return (false, 403, "You can only edit your own wishlist items.", null);
        }

        if (request.Price is < 0)
        {
            return (false, 400, "Price cannot be negative.", null);
        }

        if (request.Link is not null && !IsSafeOptionalUrl(request.Link))
        {
            return (false, 400, "Shop link must be an HTTP or HTTPS URL.", null);
        }

        if (!string.IsNullOrWhiteSpace(request.Title))
        {
            item.Title = request.Title.Trim();
        }
        if (request.Price.HasValue)
        {
            item.Price = request.Price.Value;
        }
        if (request.Note is not null)
        {
            item.Brand = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        }
        if (request.Link is not null)
        {
            item.ShopUrl = string.IsNullOrWhiteSpace(request.Link) ? null : request.Link.Trim();
        }
        if (!string.IsNullOrWhiteSpace(request.Image))
        {
            item.ImageUrl = request.Image.Trim();
        }
        if (request.Size is not null)
        {
            item.Size = string.IsNullOrWhiteSpace(request.Size) ? null : request.Size.Trim();
        }
        if (request.Colors is not null)
        {
            item.Colors = request.Colors;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return (true, 200, "Wishlist item updated.", MapItem(item, isOwner: true, requesterId));
    }

    public async Task<(bool Succeeded, int StatusCode, string Message)> DeleteItemAsync(
        Guid requesterId,
        Guid itemId,
        CancellationToken cancellationToken = default)
    {
        var item = await dbContext.WishlistItems
            .Include(i => i.Wishlist)
            .FirstOrDefaultAsync(i => i.Id == itemId, cancellationToken);

        if (item is null)
        {
            return (false, 404, "Wishlist item not found.");
        }

        if (item.Wishlist.OwnerId != requesterId)
        {
            return (false, 403, "You can only delete your own wishlist items.");
        }

        dbContext.WishlistItems.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return (true, 200, "Wishlist item deleted.");
    }

    public async Task<(bool Succeeded, int StatusCode, string Message, ReserveResultDto? Result)> SetReserveAsync(
        Guid requesterId,
        Guid targetUserId,
        Guid itemId,
        bool? reserve,
        CancellationToken cancellationToken = default)
    {
        if (requesterId == targetUserId)
        {
            return (false, 400, "Owners cannot reserve their own wishlist items.", null);
        }

        var item = await dbContext.WishlistItems
            .Include(i => i.Wishlist)
            .FirstOrDefaultAsync(i => i.Id == itemId && i.Wishlist.OwnerId == targetUserId, cancellationToken);

        if (item is null)
        {
            return (false, 404, "Wishlist item not found.", null);
        }

        var activeReservation = await dbContext.GiftReservations
            .Include(r => r.Reserver)
            .FirstOrDefaultAsync(r => r.WishlistItemId == itemId && r.Status == ReservationStatus.Active, cancellationToken);

        var desiredReserve = reserve ?? (activeReservation is null || activeReservation.ReserverId != requesterId);

        if (desiredReserve)
        {
            if (activeReservation is not null)
            {
                if (activeReservation.ReserverId == requesterId)
                {
                    var avatar = DefaultAvatars.Resolve(activeReservation.Reserver.AvatarUrl, activeReservation.Reserver.Gender);
                    return (true, 200, "Already reserved by you.", new ReserveResultDto(true, true, [new WishlistReserverDto(requesterId, avatar)]));
                }

                return (false, 409, "This gift is already reserved by another user.", null);
            }

            dbContext.GiftReservations.Add(new GiftReservation
            {
                WishlistItemId = itemId,
                ReserverId = requesterId,
                Status = ReservationStatus.Active
            });

            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
            {
                return (false, 409, "This gift was just reserved by another user.", null);
            }

            var reserverInfo = await dbContext.Users
                .Where(u => u.Id == requesterId)
                .Select(u => new { u.AvatarUrl, u.Gender })
                .FirstOrDefaultAsync(cancellationToken);
            var reserverAvatar = reserverInfo is null
                ? DefaultAvatars.PreferNotToSay
                : DefaultAvatars.Resolve(reserverInfo.AvatarUrl, reserverInfo.Gender);

            return (true, 200, "Gift reserved.", new ReserveResultDto(true, true, [new WishlistReserverDto(requesterId, reserverAvatar)]));
        }

        if (activeReservation is null)
        {
            return (true, 200, "Gift is not reserved.", new ReserveResultDto(false, false, null));
        }

        if (activeReservation.ReserverId != requesterId)
        {
            return (false, 403, "You cannot cancel another user's reservation.", null);
        }

        activeReservation.Status = ReservationStatus.Cancelled;
        await dbContext.SaveChangesAsync(cancellationToken);
        return (true, 200, "Reservation cancelled.", new ReserveResultDto(false, false, null));
    }

    public async Task<(bool Succeeded, int StatusCode, string Message, FavoriteResultDto? Result)> SetFavoriteAsync(
        Guid requesterId,
        Guid targetUserId,
        Guid itemId,
        bool? favorite,
        CancellationToken cancellationToken = default)
    {
        var itemExists = await dbContext.WishlistItems
            .AnyAsync(i => i.Id == itemId && i.Wishlist.OwnerId == targetUserId, cancellationToken);
        if (!itemExists)
        {
            return (false, 404, "Wishlist item not found.", null);
        }

        var existing = await dbContext.WishlistFavorites
            .FirstOrDefaultAsync(f => f.UserId == requesterId && f.WishlistItemId == itemId, cancellationToken);

        var desiredFav = favorite ?? (existing is null);

        if (desiredFav && existing is null)
        {
            dbContext.WishlistFavorites.Add(new WishlistFavorite
            {
                UserId = requesterId,
                WishlistItemId = itemId
            });
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        else if (!desiredFav && existing is not null)
        {
            dbContext.WishlistFavorites.Remove(existing);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return (true, 200, "Favorite updated.", new FavoriteResultDto(desiredFav));
    }

    public async Task<IReadOnlyList<ReservedByMeItemDto>> GetReservedByMeAsync(
        Guid requesterId,
        CancellationToken cancellationToken = default)
    {
        var userInfo = await dbContext.Users
            .Where(u => u.Id == requesterId)
            .Select(u => new { u.AvatarUrl, u.Gender })
            .FirstOrDefaultAsync(cancellationToken);
        var avatar = userInfo is null
            ? DefaultAvatars.PreferNotToSay
            : DefaultAvatars.Resolve(userInfo.AvatarUrl, userInfo.Gender);

        return await dbContext.GiftReservations
            .AsNoTracking()
            .Where(r => r.ReserverId == requesterId && r.Status == ReservationStatus.Active)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReservedByMeItemDto(
                r.WishlistItem.Id,
                r.WishlistItem.Wishlist.OwnerId,
                r.WishlistItem.Wishlist.Owner.Name,
                r.WishlistItem.ImageUrl ?? DefaultItemImage,
                r.WishlistItem.Title,
                r.WishlistItem.Title,
                "در حال رزرو",
                avatar))
            .ToListAsync(cancellationToken);
    }

    private static WishlistEntryDto MapItem(WishlistItem item, bool isOwner, Guid? requesterId)
    {
        var activeReservation = item.Reservations.FirstOrDefault(r => r.Status == ReservationStatus.Active);
        var isReserved = activeReservation is not null;

        // Server-side privacy enforcement: never expose reserver identity to the wishlist owner
        IReadOnlyList<WishlistReserverDto>? reservedBy = null;
        var reservedByMe = false;

        if (!isOwner && activeReservation is not null)
        {
            reservedByMe = requesterId.HasValue && activeReservation.ReserverId == requesterId.Value;
            reservedBy =
            [
                new WishlistReserverDto(
                    activeReservation.ReserverId,
                    activeReservation.Reserver is null
                        ? DefaultAvatars.PreferNotToSay
                        : DefaultAvatars.Resolve(activeReservation.Reserver.AvatarUrl, activeReservation.Reserver.Gender))
            ];
        }

        var isFavorite = requesterId.HasValue
            && item.Favorites.Any(f => f.UserId == requesterId.Value);

        return new WishlistEntryDto(
            item.Id,
            item.Title,
            item.Price,
            item.Brand,
            item.ImageUrl ?? DefaultItemImage,
            item.Size,
            item.Colors,
            item.ShopUrl,
            isReserved,
            reservedBy,
            reservedByMe,
            isFavorite);
    }

    private static bool IsSafeOptionalUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return true;
        }

        return Uri.TryCreate(url.Trim(), UriKind.Absolute, out var parsed)
            && (parsed.Scheme == Uri.UriSchemeHttp || parsed.Scheme == Uri.UriSchemeHttps);
    }
}
