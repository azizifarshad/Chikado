using Chikado.Application.Admin.Contracts;

namespace Chikado.Application.Admin.Interfaces;

public interface IAdminService
{
    Task<IReadOnlyList<AdminUserSummaryDto>> GetUsersAsync(CancellationToken cancellationToken = default);
    Task<AdminUserRelationsDto?> GetUserRelationsAsync(Guid targetUserId, CancellationToken cancellationToken = default);
    Task<(bool Succeeded, int StatusCode, string Message, AdminUserSummaryDto? User)> UpdateUserAsync(
        Guid actingAdminId,
        Guid targetUserId,
        AdminUpdateUserRequest request,
        CancellationToken cancellationToken = default);
    Task<(bool Succeeded, int StatusCode, string Message)> DeleteUserAsync(
        Guid actingAdminId,
        Guid targetUserId,
        CancellationToken cancellationToken = default);
}
