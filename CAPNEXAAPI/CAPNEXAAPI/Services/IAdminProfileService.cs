using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.DTOs.Response;

namespace CAPNEXAAPI.Services;

public enum AdminProfileError
{
    None,
    NotFound,
    Forbidden,
    InvalidRequest,
    Conflict,
    ServiceUnavailable,
    OperationFailed
}

public sealed record AdminProfileResult<T>(
    T? Value,
    AdminProfileError Error = AdminProfileError.None,
    string? ErrorCode = null)
{
    public bool Succeeded => Error == AdminProfileError.None;
}

public interface IAdminProfileService
{
    Task<AdminProfileResult<AdminProfileDto>> GetProfileAsync(string userId);
    Task<AdminProfileResult<AdminProfileDto>> UpdateProfileAsync(string adminUserId, UpdateAdminProfileDto request, string? ipAddress);
    Task<AdminProfileResult<bool>> ChangePasswordAsync(string adminUserId, ChangeAdminPasswordDto request, string? ipAddress);
    Task<AdminProfileResult<bool>> RequestEmailChangeAsync(string adminUserId, ChangeAdminEmailDto request, string apiBaseUrl);
    Task<AdminProfileResult<bool>> ConfirmEmailChangeAsync(ConfirmAdminEmailChangeDto request, string? ipAddress);
}
