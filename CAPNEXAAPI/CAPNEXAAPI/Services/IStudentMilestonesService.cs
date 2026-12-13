using CAPNEXAAPI.DTOs.Response;

namespace CAPNEXAAPI.Services;

public interface IStudentMilestonesService
{
    Task<StudentMilestonesResult<StudentMilestoneListDto>> GetMineAsync(string userId);
    Task<StudentMilestonesResult<StudentMilestoneDetailDto>> GetByIdAsync(string userId, int milestoneId);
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
