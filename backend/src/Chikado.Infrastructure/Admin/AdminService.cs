using Chikado.Application.Admin;
using Chikado.Application.Admin.Contracts;
using Chikado.Application.Admin.Interfaces;
using Chikado.Application.Auth;
using Chikado.Application.Storage;
using Chikado.Application.Users;
using Chikado.Domain.Entities;
using Chikado.Domain.Enums;
using Chikado.Infrastructure.Auth;
using Chikado.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Chikado.Infrastructure.Admin;

public sealed class AdminService(
    ChikadoDbContext dbContext,
    IFileStorageService fileStorageService,
    ILogger<AdminService> logger) : IAdminService
{
    public async Task<IReadOnlyList<AdminUserSummaryDto>> GetUsersAsync(CancellationToken cancellationToken = default)
    {
        var users = await dbContext.Users
            .AsNoTracking()
            .OrderByDescending(u => u.CreatedAt)
            .ToListAsync(cancellationToken);

        if (users.Count == 0)
        {
            return [];
        }

        var contactCounts = await dbContext.Contacts
            .AsNoTracking()
            .GroupBy(c => c.OwnerId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count, cancellationToken);

        var followerCounts = await dbContext.UserFollows
            .AsNoTracking()
            .Where(f => f.Status == FollowStatus.Accepted)
            .GroupBy(f => f.FolloweeId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count, cancellationToken);

        var followingCounts = await dbContext.UserFollows
            .AsNoTracking()
            .Where(f => f.Status == FollowStatus.Accepted)
            .GroupBy(f => f.FollowerId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count, cancellationToken);

        return users.Select(u => ToSummaryDto(
            u,
            contactCounts.GetValueOrDefault(u.Id),
            followerCounts.GetValueOrDefault(u.Id),
            followingCounts.GetValueOrDefault(u.Id))).ToList();
    }

    public async Task<AdminUserRelationsDto?> GetUserRelationsAsync(
        Guid targetUserId,
        CancellationToken cancellationToken = default)
    {
        var targetUser = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == targetUserId)
            .Select(u => new
            {
                u.Id,
                u.Name,
                u.Username,
                u.PhoneNumber,
                u.AvatarUrl,
                u.Gender
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (targetUser is null)
        {
            return null;
        }

        var contactRows = await dbContext.Contacts
            .AsNoTracking()
            .Where(c => c.OwnerId == targetUserId)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new
            {
                c.Id,
                c.TargetUserId,
                c.DisplayName,
                TargetName = c.TargetUser.Name,
                c.TargetUser.Username,
                c.TargetUser.PhoneNumber,
                c.TargetUser.AvatarUrl,
                c.TargetUser.Gender,
                c.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var followerRows = await dbContext.UserFollows
            .AsNoTracking()
            .Where(f => f.FolloweeId == targetUserId && f.Status == FollowStatus.Accepted)
            .OrderByDescending(f => f.RespondedAt ?? f.CreatedAt)
            .Select(f => new
            {
                f.Follower.Id,
                f.Follower.Name,
                f.Follower.Username,
                f.Follower.PhoneNumber,
                f.Follower.AvatarUrl,
                f.Follower.Gender,
                ConnectedAt = f.RespondedAt ?? f.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var followingRows = await dbContext.UserFollows
            .AsNoTracking()
            .Where(f => f.FollowerId == targetUserId && f.Status == FollowStatus.Accepted)
            .OrderByDescending(f => f.RespondedAt ?? f.CreatedAt)
            .Select(f => new
            {
                f.Followee.Id,
                f.Followee.Name,
                f.Followee.Username,
                f.Followee.PhoneNumber,
                f.Followee.AvatarUrl,
                f.Followee.Gender,
                ConnectedAt = f.RespondedAt ?? f.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var contacts = contactRows.Select(c => new AdminContactItemDto(
            c.Id,
            c.TargetUserId,
            c.DisplayName,
            c.TargetName,
            c.Username,
            c.PhoneNumber,
            DefaultAvatars.Resolve(c.AvatarUrl, c.Gender),
            c.CreatedAt)).ToList();

        var followers = followerRows.Select(f => new AdminFollowUserDto(
            f.Id,
            f.Name,
            f.Username,
            f.PhoneNumber,
            DefaultAvatars.Resolve(f.AvatarUrl, f.Gender),
            f.ConnectedAt)).ToList();

        var following = followingRows.Select(f => new AdminFollowUserDto(
            f.Id,
            f.Name,
            f.Username,
            f.PhoneNumber,
            DefaultAvatars.Resolve(f.AvatarUrl, f.Gender),
            f.ConnectedAt)).ToList();

        return new AdminUserRelationsDto(
            targetUser.Id,
            targetUser.Name,
            targetUser.Username,
            targetUser.PhoneNumber,
            DefaultAvatars.Resolve(targetUser.AvatarUrl, targetUser.Gender),
            contacts,
            followers,
            following);
    }

    public async Task<(bool Succeeded, int StatusCode, string Message, AdminUserSummaryDto? User)> UpdateUserAsync(
        Guid actingAdminId,
        Guid targetUserId,
        AdminUpdateUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == targetUserId, cancellationToken);
        if (user is null)
        {
            return (false, 404, "کاربر مورد نظر یافت نشد.", null);
        }

        if (request.Name is not null)
        {
            var trimmedName = request.Name.Trim();
            if (string.IsNullOrWhiteSpace(trimmedName))
            {
                return (false, 400, "نام نمایشی نمی‌تواند خالی باشد.", null);
            }

            if (trimmedName.Length > 120)
            {
                return (false, 400, "نام نمایشی نمی‌تواند بیشتر از ۱۲۰ کاراکتر باشد.", null);
            }

            user.Name = trimmedName;
        }

        if (request.Username is not null)
        {
            var normalizedUsername = PhoneNormalizer.NormalizeAndValidateUsername(request.Username, out var usernameError);
            if (normalizedUsername is null)
            {
                return (false, 400, usernameError!, null);
            }

            if (!string.Equals(normalizedUsername, user.Username, StringComparison.Ordinal))
            {
                var taken = await dbContext.Users
                    .AsNoTracking()
                    .AnyAsync(u => u.Username == normalizedUsername && u.Id != targetUserId, cancellationToken);
                if (taken)
                {
                    return (false, 409, "این نام کاربری قبلاً انتخاب شده است.", null);
                }

                user.Username = normalizedUsername;
            }
        }

        if (request.PhoneNumber is not null)
        {
            var normalizedPhone = PhoneNormalizer.NormalizeIranPhone(request.PhoneNumber);
            if (normalizedPhone is null)
            {
                return (false, 400, "شماره موبایل واردشده معتبر نیست.", null);
            }

            if (!string.Equals(normalizedPhone, user.PhoneNumber, StringComparison.Ordinal))
            {
                var phoneTaken = await dbContext.Users
                    .AsNoTracking()
                    .AnyAsync(u => u.PhoneNumber == normalizedPhone && u.Id != targetUserId, cancellationToken);
                if (phoneTaken)
                {
                    return (false, 409, "این شماره موبایل قبلاً ثبت شده است.", null);
                }

                user.PhoneNumber = normalizedPhone;
            }
        }

        if (request.BirthDate.HasValue)
        {
            if (request.BirthDate.Value > DateOnly.FromDateTime(DateTime.UtcNow))
            {
                return (false, 400, "تاریخ تولد نمی‌تواند در آینده باشد.", null);
            }

            user.BirthDate = request.BirthDate.Value;
        }

        if (request.Gender is not null)
        {
            if (string.IsNullOrWhiteSpace(request.Gender)
                || !UserGenderMapper.TryParseApiString(request.Gender, out var parsedGender))
            {
                return (false, 400, "مقدار جنسیت انتخاب‌شده معتبر نیست.", null);
            }

            user.Gender = parsedGender;
        }

        if (request.Bio is not null)
        {
            var trimmedBio = request.Bio.Trim();
            if (trimmedBio.Length > 500)
            {
                return (false, 400, "بیوگرافی نمی‌تواند بیشتر از ۵۰۰ کاراکتر باشد.", null);
            }

            user.Bio = string.IsNullOrEmpty(trimmedBio) ? null : trimmedBio;
        }

        var revokeSessions = false;

        if (request.Role is not null)
        {
            if (!Enum.TryParse<UserRole>(request.Role.Trim(), ignoreCase: true, out var parsedRole)
                || !Enum.IsDefined(parsedRole))
            {
                return (false, 400, "نقش انتخاب‌شده معتبر نیست.", null);
            }

            if (user.Role == UserRole.Admin && parsedRole != UserRole.Admin)
            {
                if (actingAdminId == targetUserId)
                {
                    return (false, 400, "نمی‌توانید نقش مدیریتی حساب خودتان را حذف کنید.", null);
                }

                if (AdminIdentity.IsDesignatedAdmin(user.Username, user.PhoneNumber))
                {
                    return (false, 400, "نقش مدیران اصلی سیستم را نمی‌توان به کاربر عادی تغییر داد.", null);
                }

                var hasOtherAdmins = await dbContext.Users
                    .AsNoTracking()
                    .AnyAsync(u => u.Id != targetUserId && u.Role == UserRole.Admin, cancellationToken);
                if (!hasOtherAdmins)
                {
                    return (false, 400, "امکان حذف نقش آخرین مدیر سیستم وجود ندارد.", null);
                }

                revokeSessions = true;
            }

            user.Role = parsedRole;
        }

        if (request.IsPhoneVerified.HasValue)
        {
            if (actingAdminId == targetUserId && !request.IsPhoneVerified.Value)
            {
                return (false, 400, "نمی‌توانید وضعیت تایید شماره حساب خودتان را لغو کنید.", null);
            }

            if (user.IsPhoneVerified && !request.IsPhoneVerified.Value)
            {
                revokeSessions = true;
            }

            user.IsPhoneVerified = request.IsPhoneVerified.Value;
        }

        if (!string.IsNullOrEmpty(request.NewPassword))
        {
            if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 6)
            {
                return (false, 400, "گذرواژه باید حداقل ۶ کاراکتر باشد.", null);
            }

            user.PasswordHash = PasswordHashHelper.Hash(request.NewPassword);
            revokeSessions = true;
        }

        var now = DateTimeOffset.UtcNow;
        user.UpdatedAt = now;

        if (revokeSessions)
        {
            await RevokeActiveRefreshTokensAsync(targetUserId, now, cancellationToken);
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            return (false, 409, "نام کاربری یا شماره موبایل تکراری است.", null);
        }

        var updatedDto = await BuildUserSummaryDtoAsync(user, cancellationToken);
        return (true, 200, "اطلاعات کاربر با موفقیت به‌روزرسانی شد.", updatedDto);
    }

    public async Task<(bool Succeeded, int StatusCode, string Message)> DeleteUserAsync(
        Guid actingAdminId,
        Guid targetUserId,
        CancellationToken cancellationToken = default)
    {
        if (actingAdminId == targetUserId)
        {
            return (false, 400, "نمی‌توانید حساب کاربری خودتان را حذف کنید.");
        }

        var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == targetUserId, cancellationToken);
        if (user is null)
        {
            return (false, 404, "کاربر مورد نظر یافت نشد.");
        }

        if (AdminIdentity.IsDesignatedAdmin(user.Username, user.PhoneNumber))
        {
            return (false, 400, "حذف مدیر اصلی سیستم مجاز نیست.");
        }

        if (user.Role == UserRole.Admin)
        {
            var hasOtherAdmins = await dbContext.Users
                .AsNoTracking()
                .AnyAsync(u => u.Id != targetUserId && u.Role == UserRole.Admin, cancellationToken);
            if (!hasOtherAdmins)
            {
                return (false, 400, "امکان حذف آخرین مدیر سیستم وجود ندارد.");
            }
        }

        var wishlistImageUrls = await dbContext.WishlistItems
            .AsNoTracking()
            .Where(wi => wi.Wishlist.OwnerId == targetUserId && wi.ImageUrl != null)
            .Select(wi => wi.ImageUrl!)
            .ToListAsync(cancellationToken);

        var feedbackImageUrls = (await dbContext.Feedbacks
            .AsNoTracking()
            .Where(f => f.UserId == targetUserId)
            .Select(f => f.ImageUrls)
            .ToListAsync(cancellationToken))
            .SelectMany(urls => urls)
            .Where(url => !string.IsNullOrWhiteSpace(url))
            .ToList();

        var uploadUrlsToDelete = new List<string>(wishlistImageUrls.Count + feedbackImageUrls.Count + 2);
        if (!string.IsNullOrWhiteSpace(user.AvatarUrl)) uploadUrlsToDelete.Add(user.AvatarUrl);
        if (!string.IsNullOrWhiteSpace(user.CoverUrl)) uploadUrlsToDelete.Add(user.CoverUrl);
        uploadUrlsToDelete.AddRange(wishlistImageUrls);
        uploadUrlsToDelete.AddRange(feedbackImageUrls);

        dbContext.Users.Remove(user);
        await dbContext.SaveChangesAsync(cancellationToken);

        foreach (var url in uploadUrlsToDelete.Distinct(StringComparer.Ordinal))
        {
            try
            {
                await fileStorageService.DeleteAsync(url, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Failed to remove uploaded file {RelativeUrl} after deleting user {UserId}", url, targetUserId);
            }
        }

        return (true, 200, "حساب کاربری با موفقیت حذف شد.");
    }

    private async Task RevokeActiveRefreshTokensAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var activeTokens = await dbContext.RefreshTokens
            .Where(rt => rt.UserId == userId && rt.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
        {
            token.RevokedAt = now;
        }
    }

    private async Task<AdminUserSummaryDto> BuildUserSummaryDtoAsync(User user, CancellationToken cancellationToken)
    {
        var contactsCount = await dbContext.Contacts
            .AsNoTracking()
            .CountAsync(c => c.OwnerId == user.Id, cancellationToken);

        var followersCount = await dbContext.UserFollows
            .AsNoTracking()
            .CountAsync(f => f.FolloweeId == user.Id && f.Status == FollowStatus.Accepted, cancellationToken);

        var followingCount = await dbContext.UserFollows
            .AsNoTracking()
            .CountAsync(f => f.FollowerId == user.Id && f.Status == FollowStatus.Accepted, cancellationToken);

        return ToSummaryDto(user, contactsCount, followersCount, followingCount);
    }

    private static AdminUserSummaryDto ToSummaryDto(
        User u,
        int contactsCount,
        int followersCount,
        int followingCount) => new(
            u.Id,
            u.Username,
            u.Name,
            u.PhoneNumber,
            u.BirthDate,
            UserGenderMapper.ToApiString(u.Gender),
            u.Bio,
            DefaultAvatars.Resolve(u.AvatarUrl, u.Gender),
            u.Role.ToString(),
            u.IsPhoneVerified,
            u.CreatedAt,
            contactsCount,
            followersCount,
            followingCount);
}
