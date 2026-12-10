using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.DTOs.Response;
using CAPNEXAAPI.Models;
using CAPNEXAAPI.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CAPNEXAAPI.Services;

public sealed class AdminAssignedProjectService : IAdminAssignedProjectService
{
    public const int MaximumPageSize = 100;
    public const string TeamLeadLabel = "Team lead";
    public const string MemberLabel = "Member";

    private const string LikeEscapeCharacter = "\\";

    private readonly IRepository<Project> _projects;
    private readonly IRepository<TeamMember> _members;
    private readonly IRepository<SupervisorProfile> _supervisors;

    public AdminAssignedProjectService(
        IRepository<Project> projects,
        IRepository<TeamMember> members,
        IRepository<SupervisorProfile> supervisors)
    {
        _projects = projects;
        _members = members;
        _supervisors = supervisors;
    }

    public async Task<AdminAssignedProjectResult<AdminAssignedProjectListDto>> GetAssignedProjectsAsync(
        AdminAssignedProjectQueryDto query)
    {
        if (query.Page < 1 || query.PageSize < 1 || query.PageSize > MaximumPageSize)
            return Failure<AdminAssignedProjectListDto>(
                AdminAssignedProjectError.InvalidRequest,
                "invalid_pagination");

        var projects = _projects.GetQueryable()
            .Where(project =>
                project.Status == ProjectStatuses.Approved &&
                project.SupervisorId != null);

        var title = TrimToNull(query.Title);
        if (title is not null)
        {
            var titlePattern = ContainsPattern(title);
            projects = projects.Where(project =>
                EF.Functions.Like(project.Title, titlePattern, LikeEscapeCharacter));
        }

        var teamCode = TrimToNull(query.TeamCode);
        if (teamCode is not null)
        {
            var teamCodePattern = ContainsPattern(teamCode);
            projects = projects.Where(project =>
                EF.Functions.Like(project.Team.TeamCode, teamCodePattern, LikeEscapeCharacter));
        }

        var totalCount = await projects.CountAsync();

        var rows = await projects
            .OrderByDescending(project => project.ReviewedAt)
            .ThenBy(project => project.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(project => new
            {
                ProjectId = project.Id,
                project.Title,
                project.Description,
                project.ReviewedAt,
                SupervisorId = project.SupervisorId!.Value,
                TeamId = project.Team.Id,
                TeamName = project.Team.Name,
                TeamCode = project.Team.TeamCode,
                MaxMembers = project.Team.MaxMembers,
                MemberCount = project.Team.Members.Count
            })
            .ToListAsync();

        var teamIds = rows.Select(row => row.TeamId).Distinct().ToArray();
        var supervisorIds = rows.Select(row => row.SupervisorId).Distinct().ToArray();

        var membersByTeamId = teamIds.Length == 0
            ? new Dictionary<int, List<AdminAssignedProjectMemberDto>>()
            : (await _members.GetQueryable()
                .Where(member => teamIds.Contains(member.TeamId))
                .OrderBy(member => member.TeamId)
                .ThenByDescending(member => member.IsLeader)
                .ThenBy(member => member.JoinedAt)
                .ThenBy(member => member.Student.UserId)
                .Select(member => new
                {
                    member.TeamId,
                    member.Student.UserId,
                    FirstName = member.Student.User.FirstName,
                    LastName = member.Student.User.LastName,
                    member.IsLeader
                })
                .ToListAsync())
                .GroupBy(member => member.TeamId)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(member => new AdminAssignedProjectMemberDto
                    {
                        UserId = member.UserId,
                        FirstName = member.FirstName,
                        LastName = member.LastName,
                        FullName = BuildFullName(member.FirstName, member.LastName),
                        IsLeader = member.IsLeader,
                        RoleLabel = member.IsLeader ? TeamLeadLabel : MemberLabel
                    }).ToList());

        var supervisorsById = supervisorIds.Length == 0
            ? new Dictionary<int, AdminProjectSupervisorDto>()
            : await LoadSupervisorsAsync(supervisorIds);

        return Success(new AdminAssignedProjectListDto
        {
            Items = rows.Select(row => new AdminAssignedProjectListItemDto
            {
                ProjectId = row.ProjectId,
                Title = row.Title,
                Description = row.Description,
                ReviewedAt = row.ReviewedAt,
                Team = new AdminAssignedProjectTeamDto
                {
                    TeamId = row.TeamId,
                    Name = row.TeamName,
                    TeamCode = row.TeamCode,
                    MaxMembers = row.MaxMembers,
                    MemberCount = row.MemberCount,
                    Members = membersByTeamId.TryGetValue(row.TeamId, out var members)
                        ? members
                        : []
                },
                Supervisor = supervisorsById.TryGetValue(row.SupervisorId, out var supervisor)
                    ? supervisor
                    : new AdminProjectSupervisorDto { SupervisorId = row.SupervisorId }
            }).ToArray(),
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize)
        });
    }

    private async Task<Dictionary<int, AdminProjectSupervisorDto>> LoadSupervisorsAsync(int[] supervisorIds)
    {
        var supervisors = await _supervisors.GetQueryable()
            .Where(supervisor => supervisorIds.Contains(supervisor.Id))
            .Select(supervisor => new
            {
                SupervisorId = supervisor.Id,
                supervisor.UserId,
                FirstName = supervisor.User.FirstName,
                LastName = supervisor.User.LastName,
                Email = supervisor.User.Email,
                supervisor.MaxProjects
            })
            .ToListAsync();

        var assignedCounts = await _projects.GetQueryable()
            .Where(project => project.SupervisorId != null && supervisorIds.Contains(project.SupervisorId.Value))
            .GroupBy(project => project.SupervisorId!.Value)
            .Select(group => new
            {
                SupervisorId = group.Key,
                AssignedProjectsCount = group.Count()
            })
            .ToListAsync();

        var countsBySupervisorId = assignedCounts.ToDictionary(
            item => item.SupervisorId,
            item => item.AssignedProjectsCount);

        return supervisors.ToDictionary(
            supervisor => supervisor.SupervisorId,
            supervisor =>
            {
                var assignedProjectsCount = countsBySupervisorId.TryGetValue(supervisor.SupervisorId, out var count)
                    ? count
                    : 0;
                return new AdminProjectSupervisorDto
                {
                    SupervisorId = supervisor.SupervisorId,
                    UserId = supervisor.UserId,
                    FirstName = supervisor.FirstName,
                    LastName = supervisor.LastName,
                    Email = supervisor.Email,
                    MaxProjects = supervisor.MaxProjects,
                    AssignedProjectsCount = assignedProjectsCount,
                    AvailableCapacity = Math.Max(0, supervisor.MaxProjects - assignedProjectsCount)
                };
            });
    }

    private static string BuildFullName(string? firstName, string? lastName)
    {
        var first = firstName?.Trim();
        var last = lastName?.Trim();
        return string.Join(" ", new[] { first, last }.Where(part => !string.IsNullOrWhiteSpace(part)));
    }

    private static string ContainsPattern(string value)
    {
        var escaped = value.Trim()
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");
        return $"%{escaped}%";
    }

    private static string? TrimToNull(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var trimmed = value.Trim();
        return trimmed.Length == 0 ? null : trimmed;
    }

    private static AdminAssignedProjectResult<T> Success<T>(T value)
        => new(value);

    private static AdminAssignedProjectResult<T> Failure<T>(
        AdminAssignedProjectError error,
        string code)
        => new(default, error, code);
}
