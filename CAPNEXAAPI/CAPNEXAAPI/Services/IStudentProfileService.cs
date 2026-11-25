using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.DTOs.Response;

namespace CAPNEXAAPI.Services;

public enum ProfileOperationError
{
    None,
    NotFound,
    Forbidden,
    Conflict,
    InvalidRequest,
    ServiceUnavailable
}

public sealed record ProfileOperationResult<T>(
    T? Value,
    ProfileOperationError Error = ProfileOperationError.None,
    string? ErrorCode = null)
{
    public bool Succeeded => Error == ProfileOperationError.None;
}

public interface IStudentProfileService
{
    Task<ProfileOperationResult<StudentProfileDto>> GetOwnProfileAsync(string userId);
    Task<ProfileOperationResult<StudentProfileDto>> UpdateOwnProfileAsync(string userId, UpdateStudentProfileDto request, string? ipAddress);
    Task<ProfileOperationResult<bool>> ChangeOwnPasswordAsync(string userId, ChangeStudentPasswordDto request, string? ipAddress);
    Task<ProfileOperationResult<StudentProfileDto>> CompleteOwnProfileAsync(string userId, CompleteStudentProfileDto request, string? ipAddress);
    Task<ProfileOperationResult<bool>> RequestEmailChangeAsync(string userId, string newEmail, string? ipAddress);
    Task<ProfileOperationResult<bool>> ConfirmEmailChangeAsync(string userId, string newEmail, string token, string? ipAddress);
    Task<ProfileOperationResult<StudentProfileDto>> GetStudentProfileForAdminAsync(string userId);
}
