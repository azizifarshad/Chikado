using Chikado.Application.Admin.Contracts;

namespace Chikado.Application.Admin.Interfaces;

public interface IAdminService
{
    Task<IReadOnlyList<AdminUserSummaryDto>> GetUsersAsync(CancellationToken cancellationToken = default);
    Task<AdminUserRelationsDto?> GetUserRelationsAsync(Guid targetUserId, CancellationToken cancellationToken = default);
}
