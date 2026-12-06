using System.Security.Claims;
using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.Services;
using CAPNEXAAPI.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CAPNEXAAPI.Areas.Admin.Controllers;

[Area(CD.ADMIN_AREA)]
[ApiController]
[Authorize(Roles = CD.ADMIN_ROLE)]
[Route("api/[area]/Staff")]
public sealed class StaffRolesController : ControllerBase
{
    private readonly IAdminStaffRoleService _staffRoles;

    public StaffRolesController(IAdminStaffRoleService staffRoles)
    {
        _staffRoles = staffRoles;
    }

    [HttpPut("{userId}/role")]
    public async Task<IActionResult> UpdateRole(
        string userId,
        [FromBody] UpdateStaffRoleDto? request)
        => ToResponse(await _staffRoles.UpdateRoleAsync(GetUserId(), userId, request));

    [HttpGet("admins")]
    public async Task<IActionResult> GetAdmins([FromQuery] AdminStaffAdminsQueryDto query)
        => ToResponse(await _staffRoles.GetAdminsAsync(GetUserId(), query));

    private string GetUserId()
        => User?.FindFirstValue(ClaimTypes.NameIdentifier)
           ?? User?.FindFirstValue("sub")
           ?? string.Empty;

    private IActionResult ToResponse<T>(AdminStaffRoleResult<T> result)
    {
        if (result.Succeeded)
            return Ok(result.Value);

        var code = result.ErrorCode ?? "staff_role_operation_failed";
        var message = result.Message ?? code switch
        {
            "user_not_found" => "The user was not found.",
            "user_not_staff" => "Only Admin and Supervisor accounts can have their role changed.",
            "invalid_role" => "Role must be Admin or Supervisor.",
            "cannot_change_own_role" => "You cannot change your own role.",
            "user_inactive" => "The user account is inactive.",
            "protected_admin" => "The seeded admin account cannot have its role changed.",
            "supervisor_has_assigned_projects" => "The supervisor cannot be changed to Admin while assigned to projects.",
            "last_admin_cannot_be_demoted" => "The last active admin cannot be changed to Supervisor.",
            "supervisor_profile_required" => "Supervisor profile data is required to change an Admin without a supervisor profile to Supervisor.",
            "invalid_supervisor_profile" => "The supervisor profile data is invalid.",
            "invalid_role_payload" => "Role is required.",
            "invalid_pagination" => "Page must be at least 1 and pageSize must be between 1 and 100.",
            "staff_list_failed" => "The admin staff list could not be loaded.",
            "staff_role_update_failed" => "The staff role update could not be completed.",
            _ => "The staff role operation could not be completed."
        };

        var body = new { code, message };
        return result.Error switch
        {
            AdminStaffRoleError.NotFound => NotFound(body),
            AdminStaffRoleError.Conflict => Conflict(body),
            AdminStaffRoleError.InvalidRequest => BadRequest(body),
            _ => StatusCode(StatusCodes.Status500InternalServerError, body)
        };
    }
}
