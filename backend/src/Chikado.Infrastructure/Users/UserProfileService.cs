using Chikado.Application.Storage;
using Chikado.Application.Users.Contracts;
using Chikado.Application.Users.Interfaces;
using Chikado.Domain.Entities;
using Chikado.Domain.Enums;
using Chikado.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Chikado.Infrastructure.Users;

public sealed class UserProfileService(
    ChikadoDbContext dbContext,
    IFileStorageService fileStorageService) : IUserProfileService
{
    private const string DefaultAvatar = "/images/avatar-placeholder.jpg";
    private const string DefaultCover = "/images/cover-placeholder.jpg";
    private const string DefaultWishlistImage = "/images/wishlist-1.jpg";

    public async Task<MyProfileResponse?> GetMyProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var profileDto = await BuildProfileDtoAsync(user, requesterId: null, cancellationToken);

        var reserved = await dbContext.GiftReservations
            .AsNoTracking()
            .Where(r => r.ReserverId == userId && r.Status == ReservationStatus.Active)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReservedItemPreviewDto(
                r.WishlistItem.Id,
                r.WishlistItem.ImageUrl ?? DefaultWishlistImage,
                r.WishlistItem.Title,
                r.WishlistItem.Title,
                "در حال رزرو",
                user.AvatarUrl ?? DefaultAvatar))
            .ToListAsync(cancellationToken);

        return new MyProfileResponse(
            profileDto,
            profileDto.Wishlist,
            profileDto.WishlistCount,
            reserved,
            reserved.Count);
    }

    public async Task<UserProfileDto?> UpdateMyProfileAsync(
        Guid userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            user.Name = request.Name.Trim();
        }

        if (request.Bio is not null)
        {
            user.Bio = string.IsNullOrWhiteSpace(request.Bio) ? null : request.Bio.Trim();
        }

        if (request.BirthDate.HasValue)
        {
            user.BirthDate = request.BirthDate.Value;
        }

        user.UpdatedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return await BuildProfileDtoAsync(user, requesterId: null, cancellationToken);
    }

    public async Task<string?> UpdateAvatarAsync(
        Guid userId,
        Stream content,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var stored = await fileStorageService.SaveImageAsync(content, fileName, contentType, "avatars", cancellationToken);
        user.AvatarUrl = stored.RelativeUrl;
        user.UpdatedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return stored.RelativeUrl;
    }

    public async Task<string?> UpdateCoverAsync(
        Guid userId,
        Stream content,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var stored = await fileStorageService.SaveImageAsync(content, fileName, contentType, "covers", cancellationToken);
        user.CoverUrl = stored.RelativeUrl;
        user.UpdatedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return stored.RelativeUrl;
    }

    public async Task<UserProfileDto?> GetUserByIdAsync(
        Guid targetUserId,
        Guid? requesterId,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == targetUserId && u.IsPhoneVerified, cancellationToken);
        if (user is null)
        {
            return null;
        }

        return await BuildProfileDtoAsync(user, requesterId, cancellationToken);
    }

    public async Task<IReadOnlyList<UserProfileDto>> SearchUsersAsync(
        string query,
        Guid? requesterId,
        CancellationToken cancellationToken = default)
    {
        var norm = query.Trim().ToLowerInvariant().TrimStart('@');
        if (string.IsNullOrWhiteSpace(norm))
        {
            return [];
        }

        var matched = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.IsPhoneVerified
                && (u.Username.Contains(norm) || EF.Functions.ILike(u.Name, $"%{norm}%")))
            .OrderBy(u => u.Username)
            .Take(25)
            .ToListAsync(cancellationToken);

        var results = new List<UserProfileDto>(matched.Count);
        foreach (var user in matched)
        {
            results.Add(await BuildProfileDtoAsync(user, requesterId, cancellationToken));
        }
        return results;
    }

    public async Task<(bool Succeeded, int StatusCode, string Message, FollowResultDto? Result)> SetFollowAsync(
        Guid requesterId,
        Guid targetUserId,
        bool? follow,
        CancellationToken cancellationToken = default)
    {
        if (requesterId == targetUserId)
        {
            return (false, 400, "Users cannot follow themselves.", null);
        }

        var targetExists = await dbContext.Users
            .AnyAsync(u => u.Id == targetUserId && u.IsPhoneVerified, cancellationToken);
        if (!targetExists)
        {
            return (false, 404, "Target user not found.", null);
        }

        var existing = await dbContext.UserFollows
            .FirstOrDefaultAsync(f => f.FollowerId == requesterId && f.FolloweeId == targetUserId, cancellationToken);

        var desiredState = follow ?? (existing is null);

        if (desiredState && existing is null)
        {
            dbContext.UserFollows.Add(new UserFollow
            {
                FollowerId = requesterId,
                FolloweeId = targetUserId
            });
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        else if (!desiredState && existing is not null)
        {
            dbContext.UserFollows.Remove(existing);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var followersCount = await dbContext.UserFollows
            .CountAsync(f => f.FolloweeId == targetUserId, cancellationToken);

        var reverseFollowExists = desiredState && await dbContext.UserFollows
            .AnyAsync(f => f.FollowerId == targetUserId && f.FolloweeId == requesterId, cancellationToken);

        return (true, 200, "Follow state updated.", new FollowResultDto(desiredState, reverseFollowExists, followersCount));
    }

    private async Task<UserProfileDto> BuildProfileDtoAsync(
        User user,
        Guid? requesterId,
        CancellationToken cancellationToken)
    {
        var followersCount = await dbContext.UserFollows.CountAsync(f => f.FolloweeId == user.Id, cancellationToken);
        var followingCount = await dbContext.UserFollows.CountAsync(f => f.FollowerId == user.Id, cancellationToken);

        var isFollowing = requesterId.HasValue && requesterId.Value != user.Id
            && await dbContext.UserFollows.AnyAsync(f => f.FollowerId == requesterId.Value && f.FolloweeId == user.Id, cancellationToken);

        var isMutualFollow = isFollowing
            && await dbContext.UserFollows.AnyAsync(f => f.FollowerId == user.Id && f.FolloweeId == requesterId!.Value, cancellationToken);

        var wishlistItems = await dbContext.WishlistItems
            .AsNoTracking()
            .Where(wi => wi.Wishlist.OwnerId == user.Id)
            .OrderByDescending(wi => wi.CreatedAt)
            .Select(wi => new WishlistPreviewDto(
                wi.Id,
                wi.ImageUrl ?? DefaultWishlistImage,
                wi.Title))
            .ToListAsync(cancellationToken);

        return new UserProfileDto(
            user.Id,
            user.Name,
            user.Username,
            user.Bio,
            user.AvatarUrl ?? DefaultAvatar,
            user.CoverUrl ?? DefaultCover,
            user.BirthDate,
            followersCount,
            followingCount,
            isFollowing,
            isMutualFollow,
            wishlistItems.Count,
            wishlistItems.Take(4).ToList());
    }
}
