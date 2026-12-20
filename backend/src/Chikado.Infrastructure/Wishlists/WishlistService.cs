using Chikado.Application.Storage;
using Chikado.Application.Users;
using Chikado.Application.Wishlists;
using Chikado.Application.Wishlists.Contracts;
using Chikado.Application.Wishlists.Interfaces;
using Chikado.Domain.Entities;
using Chikado.Domain.Enums;
using Chikado.Infrastructure.Jobs;
using Chikado.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Chikado.Infrastructure.Wishlists;

public sealed class WishlistService(
    ChikadoDbContext dbContext,
    IFileStorageService fileStorageService) : IWishlistService
{

    public async Task<(bool Found, bool Forbidden, bool InvalidVisibility, WishlistDataDto? Data)> GetWishlistByUserIdAsync(
        Guid targetUserId,
        Guid? requesterId,
        string? visibility = null,
        CancellationToken cancellationToken = default)
    {
        if (!WishlistVisibilityMapper.TryParseApiString(visibility, out var parsedVisibility))
        {
            return (false, false, true, null);
        }

        var isOwner = requesterId.HasValue && requesterId.Value == targetUserId;

        var owner = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == targetUserId && (u.IsPhoneVerified || isOwner), cancellationToken);
        if (owner is null)
        {
            return (false, false, false, null);
        }

        var wishlist = await dbContext.Wishlists
            .AsNoTracking()
            .Include(w => w.Items)
                .ThenInclude(i => i.Reservations.Where(r => r.Status == ReservationStatus.Active))
                    .ThenInclude(r => r.Reserver)
            .Include(w => w.Items)
                .ThenInclude(i => i.Favorites)
            .FirstOrDefaultAsync(w => w.OwnerId == targetUserId && w.Visibility == parsedVisibility, cancellationToken);

        var isPublic = parsedVisibility == WishlistVisibility.Followers && (wishlist?.IsPublic ?? false);
        var hasAccess = await CanAccessWishlistAsync(targetUserId, parsedVisibility, wishlist?.Id, requesterId, isPublic, cancellationToken);
        if (!hasAccess)
        {
            return (true, true, false, null);
        }

        var items = wishlist?.Items
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => MapItem(i, isOwner, requesterId))
            .ToList() ?? [];

        var data = new WishlistDataDto(
            wishlist?.Id ?? Guid.Empty,
            WishlistVisibilityMapper.ToApiString(parsedVisibility),
            new WishlistOwnerDto(owner.Id, owner.Name, owner.Username, DefaultAvatars.Resolve(owner.AvatarUrl, owner.Gender)),
            WishlistVisibilityMapper.ResolveTitle(wishlist?.Title, parsedVisibility, isOwner, owner.Name, owner.Username),
            items,
            isPublic);

        return (true, false, false, data);
    }

    public async Task<(bool Found, bool Forbidden, WishlistItemDetailDto? Detail)> GetWishlistItemAsync(
        Guid targetUserId,
        Guid itemId,
        Guid? requesterId,
        CancellationToken cancellationToken = default)
    {
        var isOwner = requesterId.HasValue && requesterId.Value == targetUserId;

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
            return (false, false, null);
        }

        var owner = item.Wishlist.Owner;
        if (!owner.IsPhoneVerified && !isOwner)
        {
            return (false, false, null);
        }

        var isPublic = item.Wishlist.Visibility == WishlistVisibility.Followers && item.Wishlist.IsPublic;
        var hasAccess = await CanAccessWishlistAsync(
            targetUserId,
            item.Wishlist.Visibility,
            item.Wishlist.Id,
            requesterId,
            isPublic,
            cancellationToken);

        if (!hasAccess)
        {
            return (true, true, null);
        }

        var detail = new WishlistItemDetailDto(
            new WishlistOwnerDto(owner.Id, owner.Name, owner.Username, DefaultAvatars.Resolve(owner.AvatarUrl, owner.Gender)),
            MapItem(item, isOwner, requesterId),
            WishlistVisibilityMapper.ToApiString(item.Wishlist.Visibility),
            WishlistVisibilityMapper.ResolveTitle(item.Wishlist.Title, item.Wishlist.Visibility, isOwner, owner.Name, owner.Username),
            isPublic);

        return (true, false, detail);
    }

    public async Task<(bool Succeeded, int StatusCode, string Message, WishlistEntryDto? Item)> CreateItemAsync(
        Guid requesterId,
        Guid targetUserId,
        CreateWishlistItemRequest request,
        CancellationToken cancellationToken = default)
    {
        if (requesterId != targetUserId)
        {
            return (false, 403, "فقط می‌توانید به لیست کادو خودتان کادو اضافه کنید.", null);
        }

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return (false, 400, "عنوان کادو الزامی است.", null);
        }

        if (request.Price is < 0)
        {
            return (false, 400, "مبلغ کادو نمی‌تواند منفی باشد.", null);
        }

        if (!IsSafeOptionalUrl(request.Link))
        {
            return (false, 400, "لینک خرید باید یک آدرس معتبر (HTTP یا HTTPS) باشد.", null);
        }

        if (!WishlistVisibilityMapper.TryParseApiString(request.Visibility, out var parsedVisibility))
        {
            return (false, 400, "نوع دسترسی لیست کادو نامعتبر است.", null);
        }

        var owner = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == targetUserId, cancellationToken);
        if (owner is null)
        {
            return (false, 404, "کاربر یافت نشد.", null);
        }

        var wishlist = await GetOrCreateWishlistAsync(owner, parsedVisibility, cancellationToken);

        var item = new WishlistItem
        {
            WishlistId = wishlist.Id,
            Title = request.Title.Trim(),
            Price = request.Price ?? 0m,
            Brand = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            ImageUrl = WishlistImages.Resolve(request.Image),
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
            return (false, 404, "کادوی مورد نظر یافت نشد.", null);
        }

        if (item.Wishlist.OwnerId != requesterId)
        {
            return (false, 403, "فقط امکان ویرایش کادوهای خودتان وجود دارد.", null);
        }

        if (request.Price is < 0)
        {
            return (false, 400, "مبلغ کادو نمی‌تواند منفی باشد.", null);
        }

        if (request.Link is not null && !IsSafeOptionalUrl(request.Link))
        {
            return (false, 400, "لینک خرید باید یک آدرس معتبر (HTTP یا HTTPS) باشد.", null);
        }

        if (!string.IsNullOrWhiteSpace(request.Visibility))
        {
            if (!WishlistVisibilityMapper.TryParseApiString(request.Visibility, out var targetVisibility))
            {
                return (false, 400, "نوع دسترسی لیست کادو نامعتبر است.", null);
            }

            if (targetVisibility != item.Wishlist.Visibility)
            {
                var owner = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == requesterId, cancellationToken);
                if (owner is null)
                {
                    return (false, 404, "کاربر یافت نشد.", null);
                }

                var targetWishlist = await GetOrCreateWishlistAsync(owner, targetVisibility, cancellationToken);
                item.WishlistId = targetWishlist.Id;
                item.Wishlist = targetWishlist;
            }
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
        string? previousImageUrl = null;
        if (request.Image is not null)
        {
            var resolvedImage = WishlistImages.Resolve(request.Image);
            if (!string.Equals(item.ImageUrl, resolvedImage, StringComparison.OrdinalIgnoreCase))
            {
                previousImageUrl = item.ImageUrl;
                item.ImageUrl = resolvedImage;
            }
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
        await DeleteUnreferencedImagesAsync([previousImageUrl], cancellationToken);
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
            return (false, 404, "کادوی مورد نظر یافت نشد.");
        }

        if (item.Wishlist.OwnerId != requesterId)
        {
            return (false, 403, "فقط امکان حذف کادوهای خودتان وجود دارد.");
        }

        var imageUrl = item.ImageUrl;
        dbContext.WishlistItems.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        await DeleteUnreferencedImagesAsync([imageUrl], cancellationToken);
        return (true, 200, "Wishlist item deleted.");
    }

    public async Task<(bool Succeeded, int StatusCode, string Message, WishlistSummaryDto? Summary)> UpdateWishlistTitleAsync(
        Guid ownerId,
        string visibility,
        string title,
        CancellationToken cancellationToken = default)
    {
        if (!WishlistVisibilityMapper.TryParseApiString(visibility, out var parsedVisibility))
        {
            return (false, 400, "نوع دسترسی لیست کادو نامعتبر است.", null);
        }

        var trimmed = title?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmed) || trimmed.Length > 200)
        {
            return (false, 400, "عنوان لیست کادو باید بین ۱ تا ۲۰۰ کاراکتر باشد.", null);
        }

        var owner = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == ownerId, cancellationToken);
        if (owner is null)
        {
            return (false, 404, "کاربر یافت نشد.", null);
        }

        var wishlist = await GetOrCreateWishlistAsync(owner, parsedVisibility, cancellationToken);
        wishlist.Title = trimmed;
        await dbContext.SaveChangesAsync(cancellationToken);

        var count = await dbContext.WishlistItems.CountAsync(i => i.WishlistId == wishlist.Id, cancellationToken);
        return (true, 200, "Wishlist title updated.", new WishlistSummaryDto(
            wishlist.Id,
            wishlist.Title,
            WishlistVisibilityMapper.ToApiString(wishlist.Visibility),
            count,
            wishlist.IsPublic));
    }

    public async Task<(bool Succeeded, int StatusCode, string Message, WishlistSummaryDto? Summary)> UpdateWishlistPrivacyAsync(
        Guid ownerId,
        string visibility,
        bool isPublic,
        CancellationToken cancellationToken = default)
    {
        if (!WishlistVisibilityMapper.TryParseApiString(visibility, out var parsedVisibility))
        {
            return (false, 400, "نوع دسترسی لیست کادو نامعتبر است.", null);
        }

        if (parsedVisibility != WishlistVisibility.Followers)
        {
            return (false, 400, "فقط لیست کادو اصلی می‌تواند عمومی شود؛ لیست دوستای خاص همیشه خصوصی می‌ماند.", null);
        }

        var owner = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == ownerId, cancellationToken);
        if (owner is null)
        {
            return (false, 404, "کاربر یافت نشد.", null);
        }

        var wishlist = await GetOrCreateWishlistAsync(owner, parsedVisibility, cancellationToken);
        wishlist.IsPublic = isPublic;
        await dbContext.SaveChangesAsync(cancellationToken);

        var count = await dbContext.WishlistItems.CountAsync(i => i.WishlistId == wishlist.Id, cancellationToken);
        return (true, 200, "Wishlist privacy updated.", new WishlistSummaryDto(
            wishlist.Id,
            wishlist.Title,
            WishlistVisibilityMapper.ToApiString(wishlist.Visibility),
            count,
            wishlist.IsPublic));
    }

    public async Task<(bool Succeeded, int StatusCode, string Message)> DeleteWishlistAsync(
        Guid ownerId,
        string visibility,
        CancellationToken cancellationToken = default)
    {
        if (!WishlistVisibilityMapper.TryParseApiString(visibility, out var parsedVisibility))
        {
            return (false, 400, "نوع دسترسی لیست کادو نامعتبر است.");
        }

        var wishlist = await dbContext.Wishlists
            .FirstOrDefaultAsync(w => w.OwnerId == ownerId && w.Visibility == parsedVisibility, cancellationToken);

        if (wishlist is not null)
        {
            var imageUrls = await dbContext.WishlistItems
                .Where(i => i.WishlistId == wishlist.Id && i.ImageUrl != null)
                .Select(i => i.ImageUrl!)
                .Distinct()
                .ToListAsync(cancellationToken);

            dbContext.Wishlists.Remove(wishlist);
            await dbContext.SaveChangesAsync(cancellationToken);
            await DeleteUnreferencedImagesAsync(imageUrls, cancellationToken);
        }

        return (true, 200, "Wishlist deleted.");
    }

    public async Task<IReadOnlyList<CloseFriendUserDto>> GetCloseFriendsAsync(
        Guid ownerId,
        CancellationToken cancellationToken = default)
    {
        var rows = await dbContext.WishlistAllowedViewers
            .AsNoTracking()
            .Where(v => v.Wishlist.OwnerId == ownerId && v.Wishlist.Visibility == WishlistVisibility.CloseFriends)
            .OrderByDescending(v => v.CreatedAt)
            .Select(v => new
            {
                v.ViewerUser.Id,
                v.ViewerUser.Name,
                v.ViewerUser.Username,
                v.ViewerUser.AvatarUrl,
                v.ViewerUser.Gender
            })
            .ToListAsync(cancellationToken);

        return rows.Select(u => new CloseFriendUserDto(
            u.Id,
            u.Name,
            u.Username,
            DefaultAvatars.Resolve(u.AvatarUrl, u.Gender))).ToList();
    }

    public async Task<(bool Succeeded, int StatusCode, string Message, CloseFriendUserDto? Friend)> AddCloseFriendAsync(
        Guid ownerId,
        Guid viewerUserId,
        CancellationToken cancellationToken = default)
    {
        if (ownerId == viewerUserId)
        {
            return (false, 400, "نمی‌توانید خودتان را به دوستای خاص اضافه کنید.", null);
        }

        var owner = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == ownerId, cancellationToken);
        if (owner is null)
        {
            return (false, 404, "صاحب لیست کادو یافت نشد.", null);
        }

        var target = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == viewerUserId && u.IsPhoneVerified, cancellationToken);
        if (target is null)
        {
            return (false, 404, "کاربر مورد نظر یافت نشد.", null);
        }

        var wishlist = await GetOrCreateWishlistAsync(owner, WishlistVisibility.CloseFriends, cancellationToken);
        var exists = await dbContext.WishlistAllowedViewers
            .AnyAsync(v => v.WishlistId == wishlist.Id && v.ViewerUserId == viewerUserId, cancellationToken);

        if (!exists)
        {
            dbContext.WishlistAllowedViewers.Add(new WishlistAllowedViewer
            {
                WishlistId = wishlist.Id,
                ViewerUserId = viewerUserId
            });
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return (true, 200, "Close friend added.", new CloseFriendUserDto(
            target.Id,
            target.Name,
            target.Username,
            DefaultAvatars.Resolve(target.AvatarUrl, target.Gender)));
    }

    public async Task<bool> RemoveCloseFriendAsync(
        Guid ownerId,
        Guid viewerUserId,
        CancellationToken cancellationToken = default)
    {
        var entry = await dbContext.WishlistAllowedViewers
            .FirstOrDefaultAsync(
                v => v.Wishlist.OwnerId == ownerId
                    && v.Wishlist.Visibility == WishlistVisibility.CloseFriends
                    && v.ViewerUserId == viewerUserId,
                cancellationToken);

        if (entry is null)
        {
            return false;
        }

        dbContext.WishlistAllowedViewers.Remove(entry);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<(bool Succeeded, int StatusCode, string Message, ReserveResultDto? Result)> SetReserveAsync(
        Guid requesterId,
        Guid targetUserId,
        Guid itemId,
        bool? reserve,
        DateOnly? targetDate = null,
        CancellationToken cancellationToken = default)
    {
        if (requesterId == targetUserId)
        {
            return (false, 400, "امکان رزرو کردن کادوی خودتان وجود ندارد.", null);
        }

        var item = await dbContext.WishlistItems
            .Include(i => i.Wishlist)
            .FirstOrDefaultAsync(i => i.Id == itemId && i.Wishlist.OwnerId == targetUserId, cancellationToken);

        if (item is null)
        {
            return (false, 404, "کادوی مورد نظر یافت نشد.", null);
        }

        var hasAccess = await CanAccessWishlistAsync(
            targetUserId,
            item.Wishlist.Visibility,
            item.Wishlist.Id,
            requesterId,
            item.Wishlist.Visibility == WishlistVisibility.Followers && item.Wishlist.IsPublic,
            cancellationToken);

        if (!hasAccess)
        {
            return (false, 403, "شما به این لیست کادو دسترسی ندارید.", null);
        }

        var activeReservation = await dbContext.GiftReservations
            .FirstOrDefaultAsync(r => r.WishlistItemId == itemId && r.Status == ReservationStatus.Active, cancellationToken);

        var desiredReserve = reserve ?? (targetDate.HasValue || activeReservation is null || activeReservation.ReserverId != requesterId);

        if (desiredReserve)
        {
            if (activeReservation is not null && activeReservation.ReserverId != requesterId)
            {
                return (false, 409, "این کادو قبلاً توسط کاربر دیگری رزرو شده است.", null);
            }

            if (targetDate.HasValue)
            {
                var todayTehran = DateOnly.FromDateTime(ReminderScheduleSelector.ToTehranDateTime(DateTimeOffset.UtcNow));
                var maxTargetDate = todayTehran.AddYears(1);
                if (targetDate.Value < todayTehran || targetDate.Value > maxTargetDate)
                {
                    return (false, 400, "تاریخ انتخاب‌شده باید از امروز تا حداکثر یک سال آینده باشد.", null);
                }
            }
            else if (activeReservation is null)
            {
                return (false, 400, "لطفاً تاریخ اهدای کادو را مشخص کنید.", null);
            }

            if (activeReservation is not null)
            {
                if (targetDate.HasValue && activeReservation.TargetDate != targetDate.Value)
                {
                    activeReservation.TargetDate = targetDate.Value;
                    await dbContext.SaveChangesAsync(cancellationToken);
                }

                return (true, 200, "Reservation updated.", new ReserveResultDto(true, true, null, activeReservation.TargetDate));
            }

            var hasOtherProfileReservation = await dbContext.GiftReservations
                .AnyAsync(
                    r => r.OwnerId == targetUserId
                        && r.ReserverId == requesterId
                        && r.Status == ReservationStatus.Active,
                    cancellationToken);

            if (hasOtherProfileReservation)
            {
                return (false, 409, "شما در این پروفایل قبلاً یک کادو رزرو کرده‌اید؛ برای رزرو این کادو ابتدا رزرو قبلی را لغو کنید.", null);
            }

            var createdReservation = new GiftReservation
            {
                WishlistItemId = itemId,
                OwnerId = targetUserId,
                ReserverId = requesterId,
                TargetDate = targetDate!.Value,
                Status = ReservationStatus.Active
            };
            dbContext.GiftReservations.Add(createdReservation);

            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" } pgEx)
            {
                var isPerProfileConflict = string.Equals(
                    pgEx.ConstraintName,
                    "ix_gift_reservations_owner_id_reserver_id",
                    StringComparison.OrdinalIgnoreCase);

                var conflictMessage = isPerProfileConflict
                    ? "شما در این پروفایل قبلاً یک کادو رزرو کرده‌اید؛ برای رزرو این کادو ابتدا رزرو قبلی را لغو کنید."
                    : "این کادو قبلاً توسط کاربر دیگری رزرو شده است.";

                return (false, 409, conflictMessage, null);
            }

            return (true, 200, "Gift reserved.", new ReserveResultDto(true, true, null, createdReservation.TargetDate));
        }

        if (activeReservation is null)
        {
            return (true, 200, "Gift is not reserved.", new ReserveResultDto(false, false, null));
        }

        if (activeReservation.ReserverId != requesterId)
        {
            return (false, 403, "شما اجازه لغو رزرو کاربر دیگری را ندارید.", null);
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
        var item = await dbContext.WishlistItems
            .AsNoTracking()
            .Include(i => i.Wishlist)
            .FirstOrDefaultAsync(i => i.Id == itemId && i.Wishlist.OwnerId == targetUserId, cancellationToken);
        if (item is null)
        {
            return (false, 404, "کادوی مورد نظر یافت نشد.", null);
        }

        var hasAccess = await CanAccessWishlistAsync(
            targetUserId,
            item.Wishlist.Visibility,
            item.Wishlist.Id,
            requesterId,
            item.Wishlist.Visibility == WishlistVisibility.Followers && item.Wishlist.IsPublic,
            cancellationToken);

        if (!hasAccess)
        {
            return (false, 403, "شما به این لیست کادو دسترسی ندارید.", null);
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

        var reservedRows = await dbContext.GiftReservations
            .AsNoTracking()
            .Where(r => r.ReserverId == requesterId && r.Status == ReservationStatus.Active)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new
            {
                r.WishlistItem.Id,
                r.WishlistItem.Wishlist.OwnerId,
                OwnerName = r.WishlistItem.Wishlist.Owner.Name,
                r.WishlistItem.ImageUrl,
                r.WishlistItem.Title,
                r.TargetDate
            })
            .ToListAsync(cancellationToken);

        return reservedRows
            .Select(r => new ReservedByMeItemDto(
                r.Id,
                r.OwnerId,
                r.OwnerName,
                WishlistImages.Resolve(r.ImageUrl),
                r.Title,
                r.Title,
                "در حال رزرو",
                avatar,
                r.TargetDate))
            .ToList();
    }

    private async Task<Wishlist> GetOrCreateWishlistAsync(
        User owner,
        WishlistVisibility visibility,
        CancellationToken cancellationToken)
    {
        var existing = await dbContext.Wishlists
            .FirstOrDefaultAsync(w => w.OwnerId == owner.Id && w.Visibility == visibility, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var created = new Wishlist
        {
            OwnerId = owner.Id,
            Title = WishlistVisibilityMapper.DefaultTitle(visibility),
            Visibility = visibility
        };
        dbContext.Wishlists.Add(created);
        return created;
    }

    private async Task<bool> CanAccessWishlistAsync(
        Guid ownerId,
        WishlistVisibility visibility,
        Guid? wishlistId,
        Guid? requesterId,
        bool isWishlistPublic,
        CancellationToken cancellationToken)
    {
        if (requesterId.HasValue && requesterId.Value == ownerId)
        {
            return true;
        }

        if (visibility == WishlistVisibility.Followers && isWishlistPublic)
        {
            return true;
        }

        if (!requesterId.HasValue)
        {
            return false;
        }

        if (visibility == WishlistVisibility.Followers)
        {
            return await dbContext.UserFollows.AsNoTracking().AnyAsync(
                f => f.FollowerId == requesterId.Value
                    && f.FolloweeId == ownerId
                    && f.Status == FollowStatus.Accepted,
                cancellationToken);
        }

        if (wishlistId.HasValue)
        {
            return await dbContext.WishlistAllowedViewers.AsNoTracking().AnyAsync(
                v => v.WishlistId == wishlistId.Value && v.ViewerUserId == requesterId.Value,
                cancellationToken);
        }

        return false;
    }

    private static WishlistEntryDto MapItem(WishlistItem item, bool isOwner, Guid? requesterId)
    {
        var activeReservation = item.Reservations.FirstOrDefault(r => r.Status == ReservationStatus.Active);

        // Server-side privacy enforcement: hide reservation status and reserver identity from the owner,
        // hide reservation status from unauthenticated visitors on public wishlists so an incognito owner
        // never gets spoiled, and always omit reserver identity for third-party visitors.
        var canSeeReservationStatus = !isOwner && requesterId.HasValue;
        var isReserved = canSeeReservationStatus && activeReservation is not null;
        IReadOnlyList<WishlistReserverDto>? reservedBy = null;
        var reservedByMe = !isOwner
            && activeReservation is not null
            && requesterId.HasValue
            && activeReservation.ReserverId == requesterId.Value;

        DateOnly? reservationDate = reservedByMe ? activeReservation!.TargetDate : null;

        var isFavorite = requesterId.HasValue
            && item.Favorites.Any(f => f.UserId == requesterId.Value);

        return new WishlistEntryDto(
            item.Id,
            item.Title,
            item.Price,
            item.Brand,
            WishlistImages.Resolve(item.ImageUrl),
            item.Size,
            item.Colors,
            item.ShopUrl,
            isReserved,
            reservedBy,
            reservedByMe,
            isFavorite,
            reservationDate);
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

    private async Task DeleteUnreferencedImagesAsync(
        IEnumerable<string?> candidateUrls,
        CancellationToken cancellationToken)
    {
        var uploadUrls = candidateUrls
            .Where(u => !string.IsNullOrWhiteSpace(u) && u.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
            .Select(u => u!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (uploadUrls.Count == 0)
        {
            return;
        }

        var stillReferenced = await dbContext.WishlistItems
            .AsNoTracking()
            .Where(i => i.ImageUrl != null && uploadUrls.Contains(i.ImageUrl))
            .Select(i => i.ImageUrl!)
            .Distinct()
            .ToListAsync(cancellationToken);

        var referencedSet = new HashSet<string>(stillReferenced, StringComparer.OrdinalIgnoreCase);
        foreach (var url in uploadUrls)
        {
            if (!referencedSet.Contains(url))
            {
                await fileStorageService.DeleteAsync(url, cancellationToken);
            }
        }
    }
}
