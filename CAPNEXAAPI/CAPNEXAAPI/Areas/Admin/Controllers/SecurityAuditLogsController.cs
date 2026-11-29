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
public sealed class SecurityAuditLogsController : ControllerBase
{
    private readonly IAdminSecurityAuditLogService _securityAuditLogs;

    public SecurityAuditLogsController(IAdminSecurityAuditLogService securityAuditLogs)
    {
        _securityAuditLogs = securityAuditLogs;
    }

    [HttpGet]
    public async Task<IActionResult> GetLogs([FromQuery] SecurityAuditLogQueryDto query)
    {
        var result = await _securityAuditLogs.GetLogsAsync(query);
        if (result.Succeeded)
            return Ok(result.Value);

        var code = result.ErrorCode ?? "security_audit_operation_failed";
        var message = code switch
        {
            "invalid_pagination" => "Page must be at least 1 and pageSize must be between 1 and 100.",
            "invalid_event_type" => "EventType is not a recognized security audit event.",
            "invalid_outcome" => "Outcome must be Success or Failure.",
            "invalid_provider" => "Provider must be Password, Google, or GitHub.",
            "invalid_date_range" => "The from date must be before or equal to the to date.",
            _ => "The security audit operation could not be completed."
        };

        return BadRequest(new { code, message });
    }
}
