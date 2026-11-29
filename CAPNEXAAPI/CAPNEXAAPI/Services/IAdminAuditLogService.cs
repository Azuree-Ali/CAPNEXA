using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.DTOs.Response;

namespace CAPNEXAAPI.Services;

public enum AdminAuditLogError
{
    None,
    NotFound,
    InvalidRequest,
    OperationFailed
}

public sealed record AdminAuditLogResult<T>(
    T? Value,
    AdminAuditLogError Error = AdminAuditLogError.None,
    string? ErrorCode = null)
{
    public bool Succeeded => Error == AdminAuditLogError.None;
}

public interface IAdminAuditLogService
{
    Task<AdminAuditLogResult<AdminAuditLogListDto>> GetLogsAsync(
        AdminAuditLogQueryDto query);

    Task<AdminAuditLogResult<AdminAuditLogItemDto>> GetLogAsync(int id);

    Task<AdminAuditLogResult<AdminAuditLogActionsDto>> GetActionsAsync();
}
