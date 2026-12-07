using Chikado.Application.Admin.Contracts;
using Chikado.Application.Admin.Interfaces;
using Chikado.Application.Users;
using Chikado.Domain.Enums;
using Chikado.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Chikado.Infrastructure.Admin;

public sealed class AdminService(ChikadoDbContext dbContext) : IAdminService
{
    public async Task<IReadOnlyList<AdminUserSummaryDto>> GetUsersAsync(CancellationToken cancellationToken = default)
    {
        var users = await dbContext.Users
            .AsNoTracking()
            .OrderByDescending(u => u.CreatedAt)
            .Select(u => new
            {
                u.Id,
                u.Username,
                u.Name,
                u.PhoneNumber,
                u.BirthDate,
                u.AvatarUrl,
                u.Gender,
                u.Role,
                u.IsPhoneVerified,
                u.CreatedAt
            })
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

        return users.Select(u => new AdminUserSummaryDto(
            u.Id,
            u.Username,
            u.Name,
            u.PhoneNumber,
            u.BirthDate,
            DefaultAvatars.Resolve(u.AvatarUrl, u.Gender),
            u.Role.ToString(),
            u.IsPhoneVerified,
            u.CreatedAt,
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
}
