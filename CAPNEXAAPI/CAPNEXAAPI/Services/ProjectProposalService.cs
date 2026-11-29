using CAPNEXAAPI.DataAccess;
using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.DTOs.Response;
using CAPNEXAAPI.Models;
using CAPNEXAAPI.Repositories;
using CAPNEXAAPI.Utils;

namespace CAPNEXAAPI.Services;

public sealed class ProjectProposalService : IProjectProposalService
{
    private readonly IRepository<Project> _projects;
    private readonly IRepository<StudentProfile> _students;
    private readonly IRepository<TeamMember> _members;
    private readonly ApplicationDbContext _db;
    private readonly IRepository<AuditLog> _auditLogs;
    private readonly ISecurityAuditService? _securityAudit;

    public ProjectProposalService(
        IRepository<Project> projects,
        IRepository<StudentProfile> students,
        IRepository<TeamMember> members,
        ApplicationDbContext db,
        IRepository<AuditLog> auditLogs,
        ISecurityAuditService? securityAudit = null)
    {
        _projects = projects;
        _students = students;
        _members = members;
        _db = db;
        _auditLogs = auditLogs;
        _securityAudit = securityAudit;
    }

    public async Task<ProjectProposalResult<IReadOnlyList<ProjectProposalDto>>> GetMineAsync(string userId)
    {
        var access = await GetTeamAccessAsync(userId);
        if (access.Error != ProjectProposalError.None)
            return new(null, access.Error);

        var projects = await _projects.GetAllAsync(project => project.TeamId == access.TeamId, IsTracking: false);
        var result = projects.OrderByDescending(project => project.CreatedAt)
            .Select(ToDto)
            .ToArray();

        return new(result);
    }

    public async Task<ProjectProposalResult<ProjectProposalDto>> CreateAsync(
        string userId,
        CreateProjectProposalDto request,
        string? ipAddress)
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

        await using var transaction = await _db.Database.BeginTransactionAsync();

        await _projects.CreateAsync(project);
        await _projects.CommitAsync();

        await _auditLogs.CreateAsync(new AuditLog
        {
            UserId = userId,
            IpAddress = ipAddress,
            Action = "ProjectProposalCreated",
            EntityName = "Project",
            EntityId = project.Id.ToString(),
            Description = "Project proposal draft created."
        });
        await _auditLogs.CommitAsync();
        await transaction.CommitAsync();

        return new(ToDto(project));
    }

    public async Task<ProjectProposalResult<ProjectProposalDto>> UpdateAsync(
        string userId,
        int projectId,
        CreateProjectProposalDto request,
        string? ipAddress)
    {
        var access = await GetTeamAccessAsync(userId);
        if (access.Error != ProjectProposalError.None)
            return new(null, access.Error);

        var project = await _projects.GetOneAsync(item => item.Id == projectId && item.TeamId == access.TeamId);
        if (project is null)
            return new(null, ProjectProposalError.ProposalNotFound);
        if (project.Status != ProjectStatuses.Draft)
            return new(null, ProjectProposalError.ProposalNotEditable);

        var title = request.Title.Trim();
        var description = request.Description.Trim();
        if (title == project.Title && description == project.Description)
            return new(ToDto(project));

        project.Title = title;
        project.Description = description;
        _projects.Update(project);
        await _auditLogs.CreateAsync(new AuditLog
        {
            UserId = userId,
            IpAddress = ipAddress,
            Action = "ProjectProposalUpdated",
            EntityName = "Project",
            EntityId = project.Id.ToString(),
            Description = "Project proposal draft updated."
        });
        await _projects.CommitAsync();

        return new(ToDto(project));
    }

    public async Task<ProjectProposalResult<ProjectProposalDto>> SubmitAsync(
        string userId,
        int projectId,
        string? ipAddress)
    {
        var access = await GetTeamAccessAsync(userId, requireLeader: true);
        if (access.Error == ProjectProposalError.NotTeamLeader)
        {
            await RecordUnauthorizedAccessAsync(
                userId,
                SecurityAuditReasons.TeamLeaderRequired,
                SecurityAuditResourceTypes.Project,
                projectId.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return new(null, access.Error);
        }
        if (access.Error != ProjectProposalError.None)
            return new(null, access.Error);

        var project = await _projects.GetOneAsync(item => item.Id == projectId && item.TeamId == access.TeamId);
        if (project is null)
            return new(null, ProjectProposalError.ProposalNotFound);
        if (project.Status != ProjectStatuses.Draft)
            return new(null, ProjectProposalError.ProposalNotEditable);
        if (string.IsNullOrWhiteSpace(project.Title) || string.IsNullOrWhiteSpace(project.Description))
            return new(null, ProjectProposalError.ProposalNotReady);

        project.Status = ProjectStatuses.PendingReview;
        project.SubmittedAt = DateTime.UtcNow;
        _projects.Update(project);
        await _auditLogs.CreateAsync(new AuditLog
        {
            UserId = userId,
            IpAddress = ipAddress,
            Action = "ProjectProposalSubmitted",
            EntityName = "Project",
            EntityId = project.Id.ToString(),
            Description = "Project proposal submitted for review."
        });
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
        {
            await RecordUnauthorizedAccessAsync(
                userId,
                SecurityAuditReasons.AccountDisabled,
                SecurityAuditResourceTypes.Account,
                userId);
            return (0, ProjectProposalError.AccountDisabled);
        }

        var membership = await _members.GetOneAsync(member => member.StudentId == student.Id);
        if (membership is null)
            return (0, ProjectProposalError.TeamRequired);
        if (requireLeader && !membership.IsLeader)
            return (0, ProjectProposalError.NotTeamLeader);

        return (membership.TeamId, ProjectProposalError.None);
    }

    private Task RecordUnauthorizedAccessAsync(
        string userId,
        string reasonCode,
        string resourceType,
        string resourceId)
        => _securityAudit?.RecordAsync(new SecurityAuditEntry
        {
            EventType = SecurityAuditEvents.UnauthorizedResourceAccess,
            Outcome = SecurityAuditOutcomes.Failure,
            ReasonCode = reasonCode,
            ActorUserId = userId,
            TargetUserId = userId,
            ResourceType = resourceType,
            ResourceId = resourceId
        }) ?? Task.CompletedTask;

    private static ProjectProposalDto ToDto(Project project)
        => new()
        {
            ProjectId = project.Id,
            TeamId = project.TeamId,
            Title = project.Title,
            Description = project.Description,
            Status = project.Status,
            RejectionReason = project.RejectionReason,
            CreatedAt = project.CreatedAt,
            SubmittedAt = project.SubmittedAt
        };
}
