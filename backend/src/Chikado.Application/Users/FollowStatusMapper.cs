using Chikado.Domain.Enums;

namespace Chikado.Application.Users;

public static class FollowStatusMapper
{
    public static string ToApiString(FollowStatus? status) => status switch
    {
        FollowStatus.Pending => "pending",
        FollowStatus.Accepted => "accepted",
        _ => "none"
    };
}
