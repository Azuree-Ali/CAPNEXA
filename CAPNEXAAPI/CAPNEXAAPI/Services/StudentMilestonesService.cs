using CAPNEXAAPI.DTOs.Response;
using CAPNEXAAPI.Models;
using CAPNEXAAPI.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CAPNEXAAPI.Services;

public sealed class StudentMilestonesService : IStudentMilestonesService
{
    private readonly IRepository<StudentProfile> _students;
    private readonly IRepository<TeamMember> _teamMembers;
    private readonly IRepository<Project> _projects;

    public StudentMilestonesService(
        IRepository<StudentProfile> students,
        IRepository<TeamMember> teamMembers,
        IRepository<Project> projects)
    {
        _students = students;
        _teamMembers = teamMembers;
        _projects = projects;
    }

    public async Task<StudentMilestonesResult<StudentMilestoneListDto>> GetMineAsync(string userId)
    {
        var access = await GetAccessAsync(userId);
        if (access.Error != StudentMilestonesError.None)
            return new(null, access.Error);

        var membership = await _teamMembers.GetOneAsync(
            member => member.StudentId == access.Student!.Id,
            IsTracking: false);

        if (membership is null)
            return new(new StudentMilestoneListDto());

        var project = await GetApprovedProjectAsync(membership.TeamId);
        if (project is null)
            return new(new StudentMilestoneListDto());

        var milestones = project.Milestones.OrderBy(milestone => milestone.Order).ToArray();
        var completedCount = milestones.Count(milestone => milestone.Status == MilestoneStatuses.Completed);
        var inProgressCount = milestones.Count(milestone => milestone.Status == MilestoneStatuses.InProgress);
        var finalSubmissionDate = milestones
            .Where(milestone => milestone.DueDate.HasValue)
            .MaxBy(milestone => milestone.DueDate)
            ?.DueDate;

        return new(new StudentMilestoneListDto
        {
            ProjectId = project.Id,
            ProjectTitle = project.Title,
            OverallProgressPercentage = CalculateOverallProgress(milestones),
            FinalSubmissionDate = finalSubmissionDate,
            CompletedCount = completedCount,
            InProgressCount = inProgressCount,
            Milestones = milestones.Select(ToSummary).ToArray()
        });
    }

    public async Task<StudentMilestonesResult<StudentMilestoneDetailDto>> GetByIdAsync(string userId, int milestoneId)
    {
        var access = await GetAccessAsync(userId);
        if (access.Error != StudentMilestonesError.None)
            return new(null, access.Error);

        var membership = await _teamMembers.GetOneAsync(
            member => member.StudentId == access.Student!.Id,
            IsTracking: false);

        if (membership is null)
            return new(null, StudentMilestonesError.MilestoneNotFound);

        var project = await GetApprovedProjectAsync(membership.TeamId);
        if (project is null)
            return new(null, StudentMilestonesError.MilestoneNotFound);

        var orderedMilestones = project.Milestones.OrderBy(milestone => milestone.Order).ToArray();
        var milestone = orderedMilestones.FirstOrDefault(item => item.Id == milestoneId);
        if (milestone is null)
            return new(null, StudentMilestonesError.MilestoneNotFound);

        return new(new StudentMilestoneDetailDto
        {
            MilestoneId = milestone.Id,
            ProjectId = project.Id,
            Order = milestone.Order,
            TotalMilestones = orderedMilestones.Length,
            Title = milestone.Title,
            Description = milestone.Description,
            StartDate = milestone.StartDate,
            DueDate = milestone.DueDate,
            Status = milestone.Status,
            ProgressPercentage = milestone.ProgressPercentage,
            DaysRemaining = GetDaysRemaining(milestone.DueDate, milestone.Status),
            IsOverdue = IsOverdue(milestone.DueDate, milestone.Status),
            Requirements = milestone.Requirements
                .OrderBy(requirement => requirement.Order)
                .Select(requirement => requirement.Text)
                .ToArray(),
            SupervisorInstructions = milestone.SupervisorInstructions
        });
    }

    private async Task<(StudentProfile? Student, StudentMilestonesError Error)> GetAccessAsync(string userId)
    {
        var student = await _students.GetOneAsync(
            profile => profile.UserId == userId,
            [profile => profile.User],
            IsTracking: false);

        if (student is null ||
            string.IsNullOrWhiteSpace(student.StudentNumber) ||
            string.IsNullOrWhiteSpace(student.Department) ||
            string.IsNullOrWhiteSpace(student.AcademicYear))
            return (null, StudentMilestonesError.ProfileRequired);

        if (!student.User.IsActive)
            return (null, StudentMilestonesError.AccountDisabled);

        return (student, StudentMilestonesError.None);
    }

    private async Task<Project?> GetApprovedProjectAsync(int teamId)
        => await _projects.GetQueryable(IsTracking: false)
            .Where(project => project.TeamId == teamId && project.Status == ProjectStatuses.Approved)
            .Include(project => project.Milestones)
                .ThenInclude(milestone => milestone.Requirements)
            .OrderByDescending(project => project.CreatedAt)
            .FirstOrDefaultAsync();

    private static StudentMilestoneSummaryDto ToSummary(Milestone milestone)
        => new()
        {
            MilestoneId = milestone.Id,
            Order = milestone.Order,
            Title = milestone.Title,
            StartDate = milestone.StartDate,
            DueDate = milestone.DueDate,
            Status = milestone.Status,
            ProgressPercentage = milestone.ProgressPercentage,
            DaysRemaining = GetDaysRemaining(milestone.DueDate, milestone.Status),
            IsOverdue = IsOverdue(milestone.DueDate, milestone.Status)
        };

    private static int CalculateOverallProgress(IReadOnlyCollection<Milestone> milestones)
        => milestones.Count == 0
            ? 0
            : (int)Math.Round(milestones.Average(milestone => milestone.ProgressPercentage), MidpointRounding.AwayFromZero);

    private static int? GetDaysRemaining(DateTime? dueDate, string status)
        => dueDate is null || status == MilestoneStatuses.Completed
            ? null
            : Math.Max(0, (dueDate.Value.Date - DateTime.UtcNow.Date).Days);

    private static bool IsOverdue(DateTime? dueDate, string status)
        => dueDate.HasValue && status != MilestoneStatuses.Completed && dueDate.Value.Date < DateTime.UtcNow.Date;
}
