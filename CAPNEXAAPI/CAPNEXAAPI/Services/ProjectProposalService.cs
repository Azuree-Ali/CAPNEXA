using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.DTOs.Response;
using CAPNEXAAPI.Models;
using CAPNEXAAPI.Repositories;

namespace CAPNEXAAPI.Services;

public sealed class ProjectProposalService : IProjectProposalService
{
    private readonly IRepository<Project> _projects;
    private readonly IRepository<StudentProfile> _students;
    private readonly IRepository<TeamMember> _members;
    private readonly IRepository<SupervisorProfile> _supervisors;
    private readonly IAdminSupervisorService _adminSupervisors;

    public ProjectProposalService(
        IRepository<Project> projects,
        IRepository<StudentProfile> students,
        IRepository<TeamMember> members,
        IRepository<SupervisorProfile> supervisors,
        IAdminSupervisorService adminSupervisors)
    {
        _projects = projects;
        _students = students;
        _members = members;
        _supervisors = supervisors;
        _adminSupervisors = adminSupervisors;
    }

    public async Task<IReadOnlyList<SupervisorOptionDto>> GetSupervisorsAsync()
    {
        var result = await _adminSupervisors.GetSupervisorsAsync(new AdminSupervisorQueryDto
        {
            IsActive = true,
            HasCapacity = true,
            PageSize = AdminSupervisorService.MaximumPageSize
        });
        return result.Succeeded && result.Value is not null
            ? result.Value.Items.Select(x => new SupervisorOptionDto
            {
                SupervisorId = x.SupervisorId,
                Name = $"{x.FirstName} {x.LastName}".Trim(),
                Department = x.Department,
                Specialization = x.Specialization
            }).ToArray()
            : Array.Empty<SupervisorOptionDto>();
    }

    public async Task<ProjectProposalResult<IReadOnlyList<ProjectProposalDto>>> GetMineAsync(string userId)
    {
        var access = await GetTeamAccessAsync(userId);
        if (access.Error != ProjectProposalError.None)
            return new(null, access.Error);

        var projects = await _projects.GetAllAsync(project => project.TeamId == access.TeamId, [project => project.Supervisor!.User], IsTracking: false);
        var result = projects.OrderByDescending(project => project.CreatedAt)
            .Select(ToDto)
            .ToArray();

        return new(result);
    }

    public async Task<ProjectProposalResult<ProjectProposalDto>> CreateAsync(string userId, CreateProjectProposalDto request)
    {
        var access = await GetTeamAccessAsync(userId);
        if (access.Error != ProjectProposalError.None)
            return new(null, access.Error);

        var activeProposal = await _projects.GetOneAsync(
            project => project.TeamId == access.TeamId && project.Status != ProjectStatuses.Rejected,
            IsTracking: false);
        if (activeProposal is not null)
            return new(null, ProjectProposalError.ActiveProposalExists);

        var project = new Project
        {
            TeamId = access.TeamId,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Status = ProjectStatuses.Draft
        };

        await _projects.CreateAsync(project);
        await _projects.CommitAsync();

        return new(ToDto(project));
    }

    public async Task<ProjectProposalResult<ProjectProposalDto>> UpdateAsync(string userId, int projectId, CreateProjectProposalDto request)
    {
        var access = await GetTeamAccessAsync(userId);
        if (access.Error != ProjectProposalError.None)
            return new(null, access.Error);

        var project = await _projects.GetOneAsync(item => item.Id == projectId && item.TeamId == access.TeamId, [item => item.Supervisor!.User]);
        if (project is null)
            return new(null, ProjectProposalError.ProposalNotFound);
        if (project.Status != ProjectStatuses.Draft)
            return new(null, ProjectProposalError.ProposalNotEditable);

        project.Title = request.Title.Trim();
        project.Description = request.Description.Trim();
        _projects.Update(project);
        await _projects.CommitAsync();

        return new(ToDto(project));
    }

    public async Task<ProjectProposalResult<ProjectProposalDto>> SubmitAsync(string userId, int projectId, int supervisorId)
    {
        var access = await GetTeamAccessAsync(userId, requireLeader: true);
        if (access.Error != ProjectProposalError.None)
            return new(null, access.Error);

        var project = await _projects.GetOneAsync(item => item.Id == projectId && item.TeamId == access.TeamId);
        if (project is null)
            return new(null, ProjectProposalError.ProposalNotFound);
        if (project.Status != ProjectStatuses.Draft)
            return new(null, ProjectProposalError.ProposalNotEditable);
        if (string.IsNullOrWhiteSpace(project.Title) || string.IsNullOrWhiteSpace(project.Description))
            return new(null, ProjectProposalError.ProposalNotReady);
        var supervisorResult = await _adminSupervisors.GetSupervisorAsync(supervisorId);
        var supervisor = supervisorResult.Value;
        if (!supervisorResult.Succeeded || supervisor is null || !supervisor.IsActive)
            return new(null, ProjectProposalError.SupervisorNotFound);
        if (supervisor.AvailableCapacity < 1)
            return new(null, ProjectProposalError.SupervisorAtCapacity);

        project.SupervisorId = supervisor.SupervisorId;
        project.Status = ProjectStatuses.PendingReview;
        project.SubmittedAt = DateTime.UtcNow;
        _projects.Update(project);
        await _projects.CommitAsync();

        return new(ToDto(project));
    }

    public async Task<IReadOnlyList<ProjectProposalDto>> GetAssignedAsync(string userId)
    {
        var supervisor = await _supervisors.GetOneAsync(x => x.UserId == userId && x.User.IsActive, [x => x.User], IsTracking: false);
        if (supervisor is null) return Array.Empty<ProjectProposalDto>();
        var projects = await _projects.GetAllAsync(x => x.SupervisorId == supervisor.Id && x.Status == ProjectStatuses.PendingReview, [x => x.Supervisor!.User], IsTracking: false);
        return projects.OrderBy(x => x.SubmittedAt).Select(ToDto).ToArray();
    }

    public async Task<ProjectProposalResult<ProjectProposalDto>> AcceptAsync(string userId, int projectId)
        => await DecideAsync(userId, projectId, ProjectStatuses.Approved, null);

    public async Task<ProjectProposalResult<ProjectProposalDto>> RejectAsync(string userId, int projectId, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) return new(null, ProjectProposalError.InvalidDecision);
        return await DecideAsync(userId, projectId, ProjectStatuses.Rejected, reason.Trim());
    }

    private async Task<ProjectProposalResult<ProjectProposalDto>> DecideAsync(string userId, int projectId, string status, string? reason)
    {
        var supervisor = await _supervisors.GetOneAsync(x => x.UserId == userId && x.User.IsActive, [x => x.User], IsTracking: false);
        if (supervisor is null) return new(null, ProjectProposalError.ProposalNotAssigned);
        var project = await _projects.GetOneAsync(x => x.Id == projectId && x.SupervisorId == supervisor.Id, [x => x.Supervisor!.User]);
        if (project is null) return new(null, ProjectProposalError.ProposalNotAssigned);
        if (project.Status != ProjectStatuses.PendingReview) return new(null, ProjectProposalError.InvalidDecision);
        project.Status = status;
        project.RejectionReason = reason;
        project.ReviewReason = reason;
        project.ReviewedByUserId = userId;
        project.ReviewedAt = DateTime.UtcNow;
        _projects.Update(project);
        await _projects.CommitAsync();
        return new(ToDto(project));
    }

    private async Task<(int TeamId, ProjectProposalError Error)> GetTeamAccessAsync(string userId, bool requireLeader = false)
    {
        var student = await _students.GetOneAsync(profile => profile.UserId == userId, [profile => profile.User]);
        if (student is null ||
            string.IsNullOrWhiteSpace(student.StudentNumber) ||
            string.IsNullOrWhiteSpace(student.Department) ||
            string.IsNullOrWhiteSpace(student.AcademicYear))
            return (0, ProjectProposalError.ProfileRequired);

        if (!student.User.IsActive)
            return (0, ProjectProposalError.AccountDisabled);

        var membership = await _members.GetOneAsync(member => member.StudentId == student.Id);
        if (membership is null)
            return (0, ProjectProposalError.TeamRequired);
        if (requireLeader && !membership.IsLeader)
            return (0, ProjectProposalError.NotTeamLeader);

        return (membership.TeamId, ProjectProposalError.None);
    }

    private static ProjectProposalDto ToDto(Project project)
        => new()
        {
            ProjectId = project.Id,
            TeamId = project.TeamId,
            Title = project.Title,
            Description = project.Description,
            Status = project.Status,
            RejectionReason = project.RejectionReason,
            SupervisorId = project.SupervisorId,
            SupervisorName = project.Supervisor is null ? null : $"{project.Supervisor.User.FirstName} {project.Supervisor.User.LastName}".Trim(),
            CreatedAt = project.CreatedAt,
            SubmittedAt = project.SubmittedAt,
            ReviewedAt = project.ReviewedAt
        };
}
