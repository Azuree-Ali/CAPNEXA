using CAPNEXAAPI.Models;
using Microsoft.AspNetCore.Identity;

namespace CAPNEXAAPI.Utils;

public static class SupervisorRoleQueries
{
    public static IQueryable<SupervisorProfile> WhereUserIsInSupervisorRole(
        this IQueryable<SupervisorProfile> supervisors,
        IQueryable<IdentityUserRole<string>> userRoles,
        IQueryable<IdentityRole> roles)
    {
        var supervisorRoleIds = roles
            .Where(role => role.NormalizedName == CD.SUPERVISOR_ROLE.ToUpperInvariant())
            .Select(role => role.Id);

        var supervisorUserIds = userRoles
            .Where(link => supervisorRoleIds.Contains(link.RoleId))
            .Select(link => link.UserId);

        return supervisors.Where(supervisor => supervisorUserIds.Contains(supervisor.UserId));
    }
}
