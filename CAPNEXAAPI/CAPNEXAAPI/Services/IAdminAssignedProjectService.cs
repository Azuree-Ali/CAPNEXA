using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.DTOs.Response;

namespace CAPNEXAAPI.Services;

public enum AdminAssignedProjectError
{
    None,
    InvalidRequest,
    OperationFailed
}

public sealed record AdminAssignedProjectResult<T>(
    T? Value,
    AdminAssignedProjectError Error = AdminAssignedProjectError.None,
    string? ErrorCode = null)
{
    public bool Succeeded => Error == AdminAssignedProjectError.None;
}

public interface IAdminAssignedProjectService
{
    Task<AdminAssignedProjectResult<AdminAssignedProjectListDto>> GetAssignedProjectsAsync(
        AdminAssignedProjectQueryDto query);
}
