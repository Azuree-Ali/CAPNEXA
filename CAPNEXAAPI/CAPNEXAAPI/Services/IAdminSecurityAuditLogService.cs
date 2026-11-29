using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.DTOs.Response;

namespace CAPNEXAAPI.Services;

public enum AdminSecurityAuditError
{
    None,
    InvalidRequest
}

public sealed record AdminSecurityAuditResult<T>(
    T? Value,
    AdminSecurityAuditError Error = AdminSecurityAuditError.None,
    string? ErrorCode = null)
{
    public bool Succeeded => Error == AdminSecurityAuditError.None;
}

public interface IAdminSecurityAuditLogService
{
    Task<AdminSecurityAuditResult<SecurityAuditLogListDto>> GetLogsAsync(SecurityAuditLogQueryDto query);
}
