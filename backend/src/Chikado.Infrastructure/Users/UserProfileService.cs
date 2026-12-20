using Chikado.Application.Auth;
using Chikado.Application.Notifications.Contracts;
using Chikado.Application.Notifications.Interfaces;
using Chikado.Application.Realtime;
using Chikado.Application.Storage;
using Chikado.Application.Users;
using Chikado.Application.Users.Contracts;
using Chikado.Application.Users.Interfaces;
using Chikado.Application.Wishlists;
using Chikado.Application.Wishlists.Contracts;
using Chikado.Domain.Entities;
using Chikado.Domain.Enums;
using Chikado.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Chikado.Infrastructure.Users;

public sealed class UserProfileService(
    ChikadoDbContext dbContext,
    IFileStorageService fileStorageService,
    IRealtimeNotifier realtimeNotifier,
    IWebPushService webPushService) : IUserProfileService
{
    private const string DefaultCover = "/images/cover-placeholder.jpg";

    public async Task<MyProfileResponse?> GetMyProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var profileDto = await BuildProfileDtoAsync(user, requesterId: userId, cancellationToken);
        var myAvatar = DefaultAvatars.Resolve(user.AvatarUrl, user.Gender);

        var reservedRows = await dbContext.GiftReservations
            .AsNoTracking()
            .Where(r => r.ReserverId == userId && r.Status == ReservationStatus.Active)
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

        var reserved = reservedRows
            .Select(r => new ReservedItemPreviewDto(
                r.Id,
                WishlistImages.Resolve(r.ImageUrl),
                r.Title,
                r.Title,
                "در حال رزرو",
                myAvatar,
                r.OwnerId,
                r.OwnerName,
                r.TargetDate))
            .ToList();

        return new MyProfileResponse(
            profileDto,
            profileDto.Wishlist,
            profileDto.WishlistCount,
            reserved,
            reserved.Count);
    }

    public async Task<(bool Succeeded, int StatusCode, string Message, UserProfileDto? Profile)> UpdateMyProfileAsync(
        Guid userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return (false, 404, "کاربر یافت نشد.", null);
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
                    .AnyAsync(u => u.Username == normalizedUsername && u.Id != userId, cancellationToken);
                if (taken)
                {
                    return (false, 409, "این نام کاربری قبلاً انتخاب شده است.", null);
                }

                user.Username = normalizedUsername;
            }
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

        if (!string.IsNullOrWhiteSpace(request.Gender) && UserGenderMapper.TryParseApiString(request.Gender, out var parsedGender))
        {
            user.Gender = parsedGender;
        }

        user.UpdatedAt = DateTimeOffset.UtcNow;

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            return (false, 409, "این نام کاربری قبلاً انتخاب شده است.", null);
        }

        var profile = await BuildProfileDtoAsync(user, requesterId: userId, cancellationToken);
        return (true, 200, "Profile updated.", profile);
    }

    public Task<string?> UpdateAvatarAsync(
        Guid userId,
        Stream content,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default) =>
        UpdateMediaAsync(userId, content, fileName, contentType, "avatars", (u, url) =>
        {
            var prev = u.AvatarUrl;
            u.AvatarUrl = url;
            return prev;
        }, cancellationToken);

    public Task<string?> UpdateCoverAsync(
        Guid userId,
        Stream content,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default) =>
        UpdateMediaAsync(userId, content, fileName, contentType, "covers", (u, url) =>
        {
            var prev = u.CoverUrl;
            u.CoverUrl = url;
            return prev;
        }, cancellationToken);

    public async Task<string?> DeleteAvatarAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await ResetMediaAsync(userId, u =>
        {
            var prev = u.AvatarUrl;
            u.AvatarUrl = null;
            return prev;
        }, cancellationToken);

        return user is null ? null : DefaultAvatars.Resolve(null, user.Gender);
    }

    public async Task<string?> DeleteCoverAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await ResetMediaAsync(userId, u =>
        {
            var prev = u.CoverUrl;
            u.CoverUrl = null;
            return prev;
        }, cancellationToken);

        return user is null ? null : DefaultCover;
    }

    private async Task<string?> UpdateMediaAsync(
        Guid userId,
        Stream content,
        string fileName,
        string contentType,
        string folder,
        Func<User, string, string?> swapUrl,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var stored = await fileStorageService.SaveImageAsync(content, fileName, contentType, folder, cancellationToken);
        var previousUrl = swapUrl(user, stored.RelativeUrl);
        user.UpdatedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        await fileStorageService.DeleteAsync(previousUrl, cancellationToken);
        return stored.RelativeUrl;
    }

    private async Task<User?> ResetMediaAsync(
        Guid userId,
        Func<User, string?> clearUrl,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var previousUrl = clearUrl(user);
        if (!string.IsNullOrWhiteSpace(previousUrl))
        {
            user.UpdatedAt = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
            await fileStorageService.DeleteAsync(previousUrl, cancellationToken);
        }

        return user;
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

    public static string NormalizeExactUsernameQuery(string? query) =>
        string.IsNullOrWhiteSpace(query)
            ? string.Empty
            : PhoneNormalizer.NormalizeUsername(query).TrimStart('@').Trim();

    public async Task<IReadOnlyList<UserProfileDto>> SearchUsersAsync(
        string query,
        Guid? requesterId,
        CancellationToken cancellationToken = default)
    {
        var norm = NormalizeExactUsernameQuery(query);
        if (string.IsNullOrWhiteSpace(norm))
        {
            return [];
        }

        var matched = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.IsPhoneVerified && u.Username == norm)
            .OrderBy(u => u.Username)
            .Take(25)
            .ToListAsync(cancellationToken);

        if (matched.Count == 0)
        {
            return [];
        }

        var matchedIds = matched.Select(u => u.Id).ToList();

        var followerCounts = await dbContext.UserFollows
            .AsNoTracking()
            .Where(f => matchedIds.Contains(f.FolloweeId) && f.Status == FollowStatus.Accepted)
            .GroupBy(f => f.FolloweeId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count, cancellationToken);

        var followingCounts = await dbContext.UserFollows
            .AsNoTracking()
            .Where(f => matchedIds.Contains(f.FollowerId) && f.Status == FollowStatus.Accepted)
            .GroupBy(f => f.FollowerId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count, cancellationToken);

        var wishlistCounts = await dbContext.WishlistItems
            .AsNoTracking()
            .Where(wi => matchedIds.Contains(wi.Wishlist.OwnerId) && wi.Wishlist.Visibility == WishlistVisibility.Followers)
            .GroupBy(wi => wi.Wishlist.OwnerId)
            .Select(g => new { OwnerId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.OwnerId, x => x.Count, cancellationToken);

        var outgoingStatuses = new Dictionary<Guid, FollowStatus>();
        var incomingStatuses = new Dictionary<Guid, FollowStatus>();
        if (requesterId.HasValue)
        {
            var reqId = requesterId.Value;
            var relRows = await dbContext.UserFollows
                .AsNoTracking()
                .Where(f => (f.FollowerId == reqId && matchedIds.Contains(f.FolloweeId))
                         || (f.FolloweeId == reqId && matchedIds.Contains(f.FollowerId)))
                .Select(f => new { f.FollowerId, f.FolloweeId, f.Status })
                .ToListAsync(cancellationToken);

            foreach (var row in relRows)
            {
                if (row.FollowerId == reqId)
                {
                    outgoingStatuses[row.FolloweeId] = row.Status;
                }
                if (row.FolloweeId == reqId)
                {
                    incomingStatuses[row.FollowerId] = row.Status;
                }
            }
        }

        return matched.Select(u =>
        {
            var hasOut = outgoingStatuses.TryGetValue(u.Id, out var outStatus);
            var hasIn = incomingStatuses.TryGetValue(u.Id, out var inStatus);
            var isFollowing = hasOut && outStatus == FollowStatus.Accepted;
            var isMutual = isFollowing && hasIn && inStatus == FollowStatus.Accepted;

            return new UserProfileDto(
                u.Id,
                u.Name,
                u.Username,
                u.Bio,
                DefaultAvatars.Resolve(u.AvatarUrl, u.Gender),
                u.CoverUrl ?? DefaultCover,
                u.BirthDate,
                UserGenderMapper.ToApiString(u.Gender),
                followerCounts.GetValueOrDefault(u.Id),
                followingCounts.GetValueOrDefault(u.Id),
                isFollowing,
                isMutual,
                isFollowing ? wishlistCounts.GetValueOrDefault(u.Id) : 0,
                [],
                [],
                hasOut ? MapStatus(outStatus) : "none",
                hasIn ? MapStatus(inStatus) : "none",
                0,
                0,
                !isFollowing && wishlistCounts.GetValueOrDefault(u.Id) > 0);
        }).ToList();
    }

    public async Task<(bool Succeeded, int StatusCode, string Message, FollowResultDto? Result)> SetFollowAsync(
        Guid requesterId,
        Guid targetUserId,
        bool? follow,
        CancellationToken cancellationToken = default)
    {
        if (requesterId == targetUserId)
        {
            return (false, 400, "امکان دنبال کردن خودتان وجود ندارد.", null);
        }

        var users = await dbContext.Users
            .AsNoTracking()
            .Where(u => (u.Id == targetUserId && u.IsPhoneVerified) || u.Id == requesterId)
            .Select(u => new { u.Id, u.Name })
            .ToListAsync(cancellationToken);

        var target = users.FirstOrDefault(u => u.Id == targetUserId);
        if (target is null)
        {
            return (false, 404, "کاربر مورد نظر یافت نشد.", null);
        }

        var requesterName = users.FirstOrDefault(u => u.Id == requesterId)?.Name ?? "کاربر چیکادو";

        var relationRows = await dbContext.UserFollows
            .Where(f => (f.FollowerId == requesterId && f.FolloweeId == targetUserId)
                     || (f.FollowerId == targetUserId && f.FolloweeId == requesterId))
            .ToListAsync(cancellationToken);

        var outgoing = relationRows.FirstOrDefault(f => f.FollowerId == requesterId);
        var incoming = relationRows.FirstOrDefault(f => f.FollowerId == targetUserId);

        var desiredState = follow ?? (outgoing is null);

        if (desiredState && outgoing is null)
        {
            outgoing = new UserFollow
            {
                FollowerId = requesterId,
                FolloweeId = targetUserId,
                Status = FollowStatus.Pending
            };
            dbContext.UserFollows.Add(outgoing);

            var staleNotifications = await dbContext.Notifications
                .Where(n => n.RecipientUserId == targetUserId
                    && n.ActorUserId == requesterId
                    && n.Type == NotificationType.Follow)
                .ToListAsync(cancellationToken);
            if (staleNotifications.Count > 0)
            {
                dbContext.Notifications.RemoveRange(staleNotifications);
            }

            dbContext.Notifications.Add(new Notification
            {
                RecipientUserId = targetUserId,
                ActorUserId = requesterId,
                Type = NotificationType.Follow,
                Title = "درخواست دنبال کردن جدید 👥",
                Message = $"{requesterName} درخواست دنبال کردن شما را ارسال کرد.",
                TargetUrl = $"/users/{requesterId}"
            });

            await dbContext.SaveChangesAsync(cancellationToken);

            await realtimeNotifier.NotifyUserAsync(
                targetUserId,
                new RealtimeEvent(
                    "follow.requested",
                    ActorUserId: requesterId,
                    ActorName: requesterName,
                    IncomingFollowStatus: "pending",
                    Message: $"{requesterName} درخواست دنبال کردن شما را ارسال کرد."),
                cancellationToken);

            await webPushService.SendToUserAsync(
                targetUserId,
                new WebPushMessage(
                    "درخواست دنبال کردن جدید 👥",
                    $"{requesterName} درخواست دنبال کردن شما را ارسال کرد.",
                    $"/users/{requesterId}",
                    $"follow-req-{requesterId:N}"),
                cancellationToken);
        }
        else if (!desiredState && outgoing is not null)
        {
            var wasPending = outgoing.Status == FollowStatus.Pending;
            dbContext.UserFollows.Remove(outgoing);
            outgoing = null;

            if (wasPending)
            {
                var pendingNotifications = await dbContext.Notifications
                    .Where(n => n.RecipientUserId == targetUserId
                        && n.ActorUserId == requesterId
                        && n.Type == NotificationType.Follow)
                    .ToListAsync(cancellationToken);
                if (pendingNotifications.Count > 0)
                {
                    dbContext.Notifications.RemoveRange(pendingNotifications);
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            await realtimeNotifier.NotifyUserAsync(
                targetUserId,
                new RealtimeEvent(
                    "follow.canceled",
                    ActorUserId: requesterId,
                    ActorName: requesterName,
                    IncomingFollowStatus: "none",
                    IsMutualFollow: false),
                cancellationToken);
        }

        var targetCounts = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == targetUserId)
            .Select(u => new
            {
                Followers = dbContext.UserFollows.Count(f => f.FolloweeId == targetUserId && f.Status == FollowStatus.Accepted),
                Following = dbContext.UserFollows.Count(f => f.FollowerId == targetUserId && f.Status == FollowStatus.Accepted)
            })
            .FirstAsync(cancellationToken);

        var isFollowing = outgoing?.Status == FollowStatus.Accepted;
        var isMutual = isFollowing && incoming?.Status == FollowStatus.Accepted;

        return (
            true,
            200,
            "Follow state updated.",
            new FollowResultDto(
                isFollowing,
                isMutual,
                targetCounts.Followers,
                MapStatus(outgoing?.Status),
                MapStatus(incoming?.Status),
                targetCounts.Following));
    }

    public async Task<IReadOnlyList<FollowUserDto>> GetFollowersAsync(
        Guid targetUserId,
        Guid? requesterId,
        CancellationToken cancellationToken = default)
    {
        var rows = await dbContext.UserFollows
            .AsNoTracking()
            .Where(f => f.FolloweeId == targetUserId
                && f.Status == FollowStatus.Accepted
                && f.Follower.IsPhoneVerified)
            .OrderByDescending(f => f.RespondedAt ?? f.CreatedAt)
            .Select(f => new
            {
                f.Follower.Id,
                f.Follower.Name,
                f.Follower.Username,
                f.Follower.AvatarUrl,
                f.Follower.Gender,
                RequestedAt = f.RespondedAt ?? f.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return await MapFollowUserListAsync(
            rows.Select(r => (r.Id, r.Name, r.Username, DefaultAvatars.Resolve(r.AvatarUrl, r.Gender), r.RequestedAt)).ToList(),
            requesterId,
            cancellationToken);
    }

    public async Task<IReadOnlyList<FollowUserDto>> GetFollowingAsync(
        Guid targetUserId,
        Guid? requesterId,
        CancellationToken cancellationToken = default)
    {
        var rows = await dbContext.UserFollows
            .AsNoTracking()
            .Where(f => f.FollowerId == targetUserId
                && f.Status == FollowStatus.Accepted
                && f.Followee.IsPhoneVerified)
            .OrderByDescending(f => f.RespondedAt ?? f.CreatedAt)
            .Select(f => new
            {
                f.Followee.Id,
                f.Followee.Name,
                f.Followee.Username,
                f.Followee.AvatarUrl,
                f.Followee.Gender,
                RequestedAt = f.RespondedAt ?? f.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return await MapFollowUserListAsync(
            rows.Select(r => (r.Id, r.Name, r.Username, DefaultAvatars.Resolve(r.AvatarUrl, r.Gender), r.RequestedAt)).ToList(),
            requesterId,
            cancellationToken);
    }

    public Task<IReadOnlyList<FollowUserDto>> GetPendingFollowRequestsAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        GetPendingFollowUsersAsync(userId, incoming: true, cancellationToken);

    public Task<IReadOnlyList<FollowUserDto>> GetSentFollowRequestsAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        GetPendingFollowUsersAsync(userId, incoming: false, cancellationToken);

    private async Task<IReadOnlyList<FollowUserDto>> GetPendingFollowUsersAsync(
        Guid userId,
        bool incoming,
        CancellationToken cancellationToken)
    {
        var query = incoming
            ? dbContext.UserFollows
                .AsNoTracking()
                .Where(f => f.FolloweeId == userId
                    && f.Status == FollowStatus.Pending
                    && f.Follower.IsPhoneVerified)
                .OrderByDescending(f => f.CreatedAt)
                .Select(f => new
                {
                    f.Follower.Id,
                    f.Follower.Name,
                    f.Follower.Username,
                    f.Follower.AvatarUrl,
                    f.Follower.Gender,
                    RequestedAt = f.CreatedAt
                })
            : dbContext.UserFollows
                .AsNoTracking()
                .Where(f => f.FollowerId == userId
                    && f.Status == FollowStatus.Pending
                    && f.Followee.IsPhoneVerified)
                .OrderByDescending(f => f.CreatedAt)
                .Select(f => new
                {
                    f.Followee.Id,
                    f.Followee.Name,
                    f.Followee.Username,
                    f.Followee.AvatarUrl,
                    f.Followee.Gender,
                    RequestedAt = f.CreatedAt
                });

        var rows = await query.ToListAsync(cancellationToken);

        return await MapFollowUserListAsync(
            rows.Select(r => (r.Id, r.Name, r.Username, DefaultAvatars.Resolve(r.AvatarUrl, r.Gender), r.RequestedAt)).ToList(),
            userId,
            cancellationToken);
    }

    public async Task<(bool Succeeded, int StatusCode, string Message, FollowActionResultDto? Result)> RespondToFollowRequestAsync(
        Guid userId,
        Guid followerId,
        bool accept,
        CancellationToken cancellationToken = default)
    {
        var follow = await dbContext.UserFollows
            .FirstOrDefaultAsync(f => f.FollowerId == followerId && f.FolloweeId == userId, cancellationToken);

        if (follow is null)
        {
            return (false, 404, "درخواست دنبال کردن یافت نشد.", null);
        }

        var users = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == userId || u.Id == followerId)
            .Select(u => new { u.Id, u.Name })
            .ToListAsync(cancellationToken);

        var myName = users.FirstOrDefault(u => u.Id == userId)?.Name ?? "کاربر چیکادو";
        var followerName = users.FirstOrDefault(u => u.Id == followerId)?.Name ?? "کاربر چیکادو";

        var relatedNotifications = await dbContext.Notifications
            .Where(n => n.RecipientUserId == userId
                && n.ActorUserId == followerId
                && n.Type == NotificationType.Follow)
            .ToListAsync(cancellationToken);

        if (accept)
        {
            var wasPending = follow.Status == FollowStatus.Pending;
            follow.Status = FollowStatus.Accepted;
            follow.RespondedAt = DateTimeOffset.UtcNow;

            foreach (var notif in relatedNotifications)
            {
                notif.IsRead = true;
                notif.Title = "درخواست دنبال کردن تایید شد ✓";
                notif.Message = $"{followerName} اکنون شما را دنبال می‌کند.";
            }

            if (wasPending)
            {
                dbContext.Notifications.Add(new Notification
                {
                    RecipientUserId = followerId,
                    ActorUserId = userId,
                    Type = NotificationType.Follow,
                    Title = "درخواست شما تایید شد ✓",
                    Message = $"{myName} درخواست دنبال کردن شما را پذیرفت.",
                    TargetUrl = $"/users/{userId}"
                });
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }
        else
        {
            dbContext.UserFollows.Remove(follow);
            if (relatedNotifications.Count > 0)
            {
                dbContext.Notifications.RemoveRange(relatedNotifications);
            }
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var result = await BuildActionResultAsync(
            userId,
            followerId,
            accept ? "Follow request accepted." : "Follow request rejected.",
            cancellationToken);

        await realtimeNotifier.NotifyUserAsync(
            followerId,
            new RealtimeEvent(
                accept ? "follow.accepted" : "follow.rejected",
                ActorUserId: userId,
                ActorName: myName,
                FollowStatus: accept ? "accepted" : "none",
                IsFollowing: accept,
                IsMutualFollow: result.IsMutualFollow,
                Message: accept ? $"{myName} درخواست دنبال کردن شما را پذیرفت." : null),
            cancellationToken);

        await realtimeNotifier.NotifyUserAsync(
            userId,
            new RealtimeEvent("notifications.updated", ActorUserId: followerId),
            cancellationToken);

        if (accept)
        {
            await webPushService.SendToUserAsync(
                followerId,
                new WebPushMessage(
                    "درخواست شما تایید شد ✓",
                    $"{myName} درخواست دنبال کردن شما را پذیرفت.",
                    $"/users/{userId}",
                    $"follow-acc-{userId:N}"),
                cancellationToken);
        }

        return (true, 200, result.Message, result);
    }

    public async Task<(bool Succeeded, int StatusCode, string Message, FollowActionResultDto? Result)> RemoveFollowerAsync(
        Guid userId,
        Guid followerId,
        CancellationToken cancellationToken = default)
    {
        var follow = await dbContext.UserFollows
            .FirstOrDefaultAsync(f => f.FollowerId == followerId && f.FolloweeId == userId, cancellationToken);

        if (follow is null)
        {
            return (false, 404, "این دنبال‌کننده یافت نشد.", null);
        }

        dbContext.UserFollows.Remove(follow);

        var relatedNotifications = await dbContext.Notifications
            .Where(n => n.RecipientUserId == userId
                && n.ActorUserId == followerId
                && n.Type == NotificationType.Follow)
            .ToListAsync(cancellationToken);

        if (relatedNotifications.Count > 0)
        {
            dbContext.Notifications.RemoveRange(relatedNotifications);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var result = await BuildActionResultAsync(
            userId,
            followerId,
            "Follower removed.",
            cancellationToken);

        await realtimeNotifier.NotifyUserAsync(
            followerId,
            new RealtimeEvent(
                "follow.removed",
                ActorUserId: userId,
                FollowStatus: "none",
                IsFollowing: false,
                IsMutualFollow: false),
            cancellationToken);

        await realtimeNotifier.NotifyUserAsync(
            userId,
            new RealtimeEvent("notifications.updated", ActorUserId: followerId),
            cancellationToken);

        return (true, 200, result.Message, result);
    }

    private async Task<FollowActionResultDto> BuildActionResultAsync(
        Guid userId,
        Guid otherUserId,
        string message,
        CancellationToken cancellationToken)
    {
        var myFollowRows = await dbContext.UserFollows
            .AsNoTracking()
            .Where(f => f.FolloweeId == userId || f.FollowerId == userId)
            .Select(f => new { f.FollowerId, f.FolloweeId, f.Status })
            .ToListAsync(cancellationToken);

        var followersCount = myFollowRows.Count(f => f.FolloweeId == userId && f.Status == FollowStatus.Accepted);
        var followingCount = myFollowRows.Count(f => f.FollowerId == userId && f.Status == FollowStatus.Accepted);
        var pendingRequestsCount = myFollowRows.Count(f => f.FolloweeId == userId && f.Status == FollowStatus.Pending);

        var outgoing = myFollowRows.FirstOrDefault(f => f.FollowerId == userId && f.FolloweeId == otherUserId);
        var incoming = myFollowRows.FirstOrDefault(f => f.FollowerId == otherUserId && f.FolloweeId == userId);

        var isFollowing = outgoing?.Status == FollowStatus.Accepted;
        var isMutual = isFollowing && incoming?.Status == FollowStatus.Accepted;

        return new FollowActionResultDto(
            true,
            message,
            followersCount,
            followingCount,
            pendingRequestsCount,
            isFollowing,
            MapStatus(outgoing?.Status),
            MapStatus(incoming?.Status),
            isMutual);
    }

    private async Task<IReadOnlyList<FollowUserDto>> MapFollowUserListAsync(
        IReadOnlyList<(Guid Id, string Name, string Username, string Avatar, DateTimeOffset RequestedAt)> users,
        Guid? requesterId,
        CancellationToken cancellationToken)
    {
        if (users.Count == 0)
        {
            return [];
        }

        var outgoingStatuses = new Dictionary<Guid, FollowStatus>();
        var incomingStatuses = new Dictionary<Guid, FollowStatus>();

        if (requesterId.HasValue)
        {
            var reqId = requesterId.Value;
            var targetIds = users.Select(u => u.Id).ToList();
            var relRows = await dbContext.UserFollows
                .AsNoTracking()
                .Where(f => (f.FollowerId == reqId && targetIds.Contains(f.FolloweeId))
                         || (f.FolloweeId == reqId && targetIds.Contains(f.FollowerId)))
                .Select(f => new { f.FollowerId, f.FolloweeId, f.Status })
                .ToListAsync(cancellationToken);

            foreach (var row in relRows)
            {
                if (row.FollowerId == reqId)
                {
                    outgoingStatuses[row.FolloweeId] = row.Status;
                }
                if (row.FolloweeId == reqId)
                {
                    incomingStatuses[row.FollowerId] = row.Status;
                }
            }
        }

        return users.Select(u =>
        {
            var hasOut = outgoingStatuses.TryGetValue(u.Id, out var outStatus);
            var hasIn = incomingStatuses.TryGetValue(u.Id, out var inStatus);
            var isFollowing = hasOut && outStatus == FollowStatus.Accepted;
            var isMutual = isFollowing && hasIn && inStatus == FollowStatus.Accepted;

            return new FollowUserDto(
                u.Id,
                u.Name,
                u.Username,
                u.Avatar,
                isFollowing,
                hasOut ? MapStatus(outStatus) : "none",
                hasIn ? MapStatus(inStatus) : "none",
                isMutual,
                u.RequestedAt);
        }).ToList();
    }

    private async Task<UserProfileDto> BuildProfileDtoAsync(
        User user,
        Guid? requesterId,
        CancellationToken cancellationToken)
    {
        var followRows = await dbContext.UserFollows
            .AsNoTracking()
            .Where(f => f.FolloweeId == user.Id || f.FollowerId == user.Id)
            .Select(f => new { f.FollowerId, f.FolloweeId, f.Status })
            .ToListAsync(cancellationToken);

        var followersCount = followRows.Count(f => f.FolloweeId == user.Id && f.Status == FollowStatus.Accepted);
        var followingCount = followRows.Count(f => f.FollowerId == user.Id && f.Status == FollowStatus.Accepted);

        var includePendingCount = !requesterId.HasValue || requesterId.Value == user.Id;
        var pendingFollowRequestsCount = includePendingCount
            ? followRows.Count(f => f.FolloweeId == user.Id && f.Status == FollowStatus.Pending)
            : 0;

        FollowStatus? outgoingStatus = null;
        FollowStatus? incomingStatus = null;

        if (requesterId.HasValue && requesterId.Value != user.Id)
        {
            var reqId = requesterId.Value;
            outgoingStatus = followRows
                .FirstOrDefault(f => f.FollowerId == reqId && f.FolloweeId == user.Id)?.Status;
            incomingStatus = followRows
                .FirstOrDefault(f => f.FollowerId == user.Id && f.FolloweeId == reqId)?.Status;
        }

        var isOwner = requesterId.HasValue && requesterId.Value == user.Id;
        var sentFollowRequestsCount = isOwner
            ? followRows.Count(f => f.FollowerId == user.Id && f.Status == FollowStatus.Pending)
            : 0;
        var isFollowing = outgoingStatus == FollowStatus.Accepted;
        var isMutualFollow = isFollowing && incomingStatus == FollowStatus.Accepted;

        var userWishlists = await dbContext.Wishlists
            .AsNoTracking()
            .Include(w => w.Items)
                .ThenInclude(wi => wi.Reservations.Where(r => r.Status == ReservationStatus.Active))
            .Where(w => w.OwnerId == user.Id)
            .ToListAsync(cancellationToken);

        var followersWishlist = userWishlists.FirstOrDefault(w => w.Visibility == WishlistVisibility.Followers);
        var closeFriendsWishlist = userWishlists.FirstOrDefault(w => w.Visibility == WishlistVisibility.CloseFriends);

        var canViewCloseFriends = isOwner || (requesterId.HasValue
            && closeFriendsWishlist is not null
            && await dbContext.WishlistAllowedViewers.AsNoTracking().AnyAsync(
                v => v.WishlistId == closeFriendsWishlist.Id && v.ViewerUserId == requesterId.Value,
                cancellationToken));

        var visibleWishlists = new List<UserWishlistSummaryDto>();

        var isFollowersListPublic = followersWishlist?.IsPublic ?? false;

        if (isOwner || isFollowing || isFollowersListPublic)
        {
            var items = BuildWishlistPreviewItems(followersWishlist, isOwner, requesterId);

            visibleWishlists.Add(new UserWishlistSummaryDto(
                followersWishlist?.Id ?? Guid.Empty,
                WishlistVisibilityMapper.ResolveTitle(
                    followersWishlist?.Title,
                    WishlistVisibility.Followers,
                    isOwner,
                    user.Name,
                    user.Username),
                WishlistVisibilityMapper.ToApiString(WishlistVisibility.Followers),
                items.Count,
                items,
                isFollowersListPublic));
        }

        if (isOwner || canViewCloseFriends)
        {
            var items = BuildWishlistPreviewItems(closeFriendsWishlist, isOwner, requesterId);

            visibleWishlists.Add(new UserWishlistSummaryDto(
                closeFriendsWishlist?.Id ?? Guid.Empty,
                WishlistVisibilityMapper.ResolveTitle(
                    closeFriendsWishlist?.Title,
                    WishlistVisibility.CloseFriends,
                    isOwner,
                    user.Name,
                    user.Username),
                WishlistVisibilityMapper.ToApiString(WishlistVisibility.CloseFriends),
                items.Count,
                items,
                false));
        }

        var primaryPreview = visibleWishlists.FirstOrDefault()?.Items ?? [];
        var totalVisibleCount = visibleWishlists.Sum(w => w.ItemCount);
        var hasLockedWishlist = !isOwner && !isFollowing && !isFollowersListPublic && (followersWishlist?.Items.Count ?? 0) > 0;

        return new UserProfileDto(
            user.Id,
            user.Name,
            user.Username,
            user.Bio,
            DefaultAvatars.Resolve(user.AvatarUrl, user.Gender),
            user.CoverUrl ?? DefaultCover,
            user.BirthDate,
            UserGenderMapper.ToApiString(user.Gender),
            followersCount,
            followingCount,
            isFollowing,
            isMutualFollow,
            totalVisibleCount,
            primaryPreview,
            visibleWishlists,
            MapStatus(outgoingStatus),
            MapStatus(incomingStatus),
            pendingFollowRequestsCount,
            sentFollowRequestsCount,
            hasLockedWishlist);
    }

    private static List<WishlistPreviewDto> BuildWishlistPreviewItems(Wishlist? wishlist, bool isOwner, Guid? requesterId)
    {
        var canSeeReservationStatus = !isOwner && requesterId.HasValue;
        return wishlist?.Items
            .OrderByDescending(wi => wi.CreatedAt)
            .Select(wi => new WishlistPreviewDto(
                wi.Id,
                WishlistImages.Resolve(wi.ImageUrl),
                wi.Title,
                canSeeReservationStatus && wi.Reservations.Any(r => r.Status == ReservationStatus.Active)))
            .ToList() ?? [];
    }

    private static string MapStatus(FollowStatus? status) => FollowStatusMapper.ToApiString(status);
}
