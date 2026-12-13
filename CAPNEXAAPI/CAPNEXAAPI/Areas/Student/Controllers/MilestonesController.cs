using System.Security.Claims;
using CAPNEXAAPI.Services;
using CAPNEXAAPI.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CAPNEXAAPI.Areas.Student.Controllers;

[Area(CD.STUDENT_AREA)]
[ApiController]
[Authorize(Roles = CD.STUDENT_ROLE)]
[Route("api/[area]/[controller]")]
public sealed class MilestonesController : ControllerBase
{
    private readonly IStudentMilestonesService _milestones;

    public MilestonesController(IStudentMilestonesService milestones)
    {
        _milestones = milestones;
    }

    [HttpGet]
    public async Task<IActionResult> GetMine()
        => ToResponse(await _milestones.GetMineAsync(GetUserId()));

    [HttpGet("{milestoneId:int}")]
    public async Task<IActionResult> GetById(int milestoneId)
        => ToResponse(await _milestones.GetByIdAsync(GetUserId(), milestoneId));

    private string GetUserId()
        => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? string.Empty;

    private IActionResult ToResponse<T>(StudentMilestonesResult<T> result)
    {
        if (result.Succeeded)
            return Ok(result.Value);

        var (status, code, message) = result.Error switch
        {
            StudentMilestonesError.ProfileRequired => (403, "profile_completion_required", "Complete your academic profile before viewing milestones."),
            StudentMilestonesError.AccountDisabled => (403, "account_disabled", "This account has been disabled."),
            StudentMilestonesError.MilestoneNotFound => (404, "milestone_not_found", "The milestone was not found for your approved project."),
            _ => (400, "milestone_operation_failed", "The milestone operation could not be completed.")
        };

        return StatusCode(status, new { code, message });
    }
}
