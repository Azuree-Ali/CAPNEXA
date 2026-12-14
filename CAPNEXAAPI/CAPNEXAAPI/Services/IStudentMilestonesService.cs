using CAPNEXAAPI.DTOs.Response;
using Microsoft.AspNetCore.Http;

namespace CAPNEXAAPI.Services;

public interface IStudentMilestonesService
{
    Task<StudentMilestonesResult<StudentMilestoneListDto>> GetMineAsync(string userId);
    Task<StudentMilestonesResult<StudentMilestoneDetailDto>> GetByIdAsync(string userId, int milestoneId);
    Task<StudentSubmissionResult<StudentSubmissionDto>> UploadSubmissionAsync(string userId, int milestoneId, IFormFile? file, CancellationToken cancellationToken = default);
    Task<StudentSubmissionResult<IReadOnlyList<StudentSubmissionDto>>> GetSubmissionsAsync(string userId, int milestoneId, CancellationToken cancellationToken = default);
    Task<StudentSubmissionResult<StudentSubmissionDownloadDto>> GetSubmissionDownloadAsync(string userId, int milestoneId, int submissionId, CancellationToken cancellationToken = default);
}

public enum StudentMilestonesError
{
    None,
    ProfileRequired,
    AccountDisabled,
    MilestoneNotFound
}

public sealed record StudentMilestonesResult<T>(T? Value, StudentMilestonesError Error = StudentMilestonesError.None)
{
    public bool Succeeded => Error == StudentMilestonesError.None;
}

public enum StudentSubmissionError
{
    None,
    ProfileRequired,
    AccountDisabled,
    MilestoneNotFound,
    MilestoneCompleted,
    FileRequired,
    EmptyFile,
    FileTooLarge,
    InvalidFileType,
    SubmissionNotFound,
    StorageUnavailable,
    OperationFailed
}

public sealed record StudentSubmissionResult<T>(T? Value, StudentSubmissionError Error = StudentSubmissionError.None)
{
    public bool Succeeded => Error == StudentSubmissionError.None;
}
