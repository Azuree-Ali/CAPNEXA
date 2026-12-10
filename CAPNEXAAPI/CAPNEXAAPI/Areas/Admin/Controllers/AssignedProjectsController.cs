using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.Services;
using CAPNEXAAPI.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CAPNEXAAPI.Areas.Admin.Controllers;

[Area(CD.ADMIN_AREA)]
[ApiController]
[Authorize(Roles = CD.ADMIN_ROLE)]
[Route("api/[area]/[controller]")]
public sealed class AssignedProjectsController : ControllerBase
{
    private readonly IAdminAssignedProjectService _assignedProjects;

    public AssignedProjectsController(IAdminAssignedProjectService assignedProjects)
    {
        _assignedProjects = assignedProjects;
    }

    [HttpGet]
    public async Task<IActionResult> GetAssignedProjects([FromQuery] AdminAssignedProjectQueryDto query)
        => ToResponse(await _assignedProjects.GetAssignedProjectsAsync(query));

    private IActionResult ToResponse<T>(AdminAssignedProjectResult<T> result)
    {
        if (result.Succeeded)
            return Ok(result.Value);

        var code = result.ErrorCode ?? "admin_assigned_project_operation_failed";
        var message = code switch
        {
            "invalid_pagination" => "Page must be at least 1 and pageSize must be between 1 and 100.",
            _ => "The assigned projects operation could not be completed."
        };

        var body = new { code, message };
        return result.Error switch
        {
            AdminAssignedProjectError.InvalidRequest => BadRequest(body),
            _ => StatusCode(StatusCodes.Status500InternalServerError, body)
        };
    }
}
