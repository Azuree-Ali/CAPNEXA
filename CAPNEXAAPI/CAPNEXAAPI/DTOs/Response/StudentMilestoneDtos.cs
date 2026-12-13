using CAPNEXAAPI.Models;

namespace CAPNEXAAPI.DTOs.Response;

public sealed class StudentMilestoneListDto
{
    public int? ProjectId { get; init; }
    public string? ProjectTitle { get; init; }
    public int OverallProgressPercentage { get; init; }
    public DateTime? FinalSubmissionDate { get; init; }
    public int CompletedCount { get; init; }
    public int InProgressCount { get; init; }
    public IReadOnlyList<StudentMilestoneSummaryDto> Milestones { get; init; } = [];
}

public class StudentMilestoneSummaryDto
{
    public int MilestoneId { get; init; }
    public int Order { get; init; }
    public string Title { get; init; } = string.Empty;
    public DateTime? StartDate { get; init; }
    public DateTime? DueDate { get; init; }
    public string Status { get; init; } = MilestoneStatuses.Pending;
    public int ProgressPercentage { get; init; }
    public int? DaysRemaining { get; init; }
    public bool IsOverdue { get; init; }
}

public sealed class StudentMilestoneDetailDto : StudentMilestoneSummaryDto
{
    public int ProjectId { get; init; }
    public int TotalMilestones { get; init; }
    public string? Description { get; init; }
    public IReadOnlyList<string> Requirements { get; init; } = [];
    public string? SupervisorInstructions { get; init; }
}
