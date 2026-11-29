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
public sealed class AuditLogsController : ControllerBase
{
    private readonly IAdminAuditLogService _auditLogs;

    public AuditLogsController(IAdminAuditLogService auditLogs)
    {
        _auditLogs = auditLogs;
    }

    [HttpGet("actions")]
    public async Task<IActionResult> GetActions()
        => ToResponse(await _auditLogs.GetActionsAsync());

    [HttpGet]
    public async Task<IActionResult> GetLogs(
        [FromQuery] AdminAuditLogQueryDto query)
        => ToResponse(await _auditLogs.GetLogsAsync(query));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetLog(int id)
        => ToResponse(await _auditLogs.GetLogAsync(id));

    private IActionResult ToResponse<T>(AdminAuditLogResult<T> result)
    {
        if (result.Succeeded)
            return Ok(result.Value);

        var code = result.ErrorCode ?? "admin_audit_log_operation_failed";
        var message = code switch
        {
            "audit_log_not_found" => "The audit log entry was not found.",
            "invalid_action_filter" => "Action must be one of the supported audit log actions.",
            "invalid_date_range" => "From must be less than or equal to To.",
            "invalid_pagination" => "Page must be at least 1 and pageSize must be between 1 and 100.",
            _ => "The audit log operation could not be completed."
        };

        var body = new { code, message };
        return result.Error switch
        {
            AdminAuditLogError.NotFound => NotFound(body),
            AdminAuditLogError.InvalidRequest => BadRequest(body),
            _ => StatusCode(StatusCodes.Status500InternalServerError, body)
        };
    }
}
