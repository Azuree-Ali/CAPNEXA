using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.DTOs.Response;

namespace CAPNEXAAPI.Services;

public enum AdminStaffRoleError
{
    None,
    NotFound,
    InvalidRequest,
    Conflict,
    OperationFailed
}

public sealed record AdminStaffRoleResult<T>(
    T? Value,
    AdminStaffRoleError Error = AdminStaffRoleError.None,
    string? ErrorCode = null,
    string? Message = null)
{
    public bool Succeeded => Error == AdminStaffRoleError.None;
}

public interface IAdminStaffRoleService
{
    Task<AdminStaffRoleResult<AdminStaffRoleDto>> UpdateRoleAsync(
        string adminUserId,
        string targetUserId,
        UpdateStaffRoleDto? request);

    Task<AdminStaffRoleResult<AdminStaffAdminListDto>> GetAdminsAsync(
        string adminUserId,
        AdminStaffAdminsQueryDto query);
}
