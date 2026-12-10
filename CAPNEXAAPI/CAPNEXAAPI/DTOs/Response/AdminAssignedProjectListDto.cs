namespace CAPNEXAAPI.DTOs.Response;

public sealed class AdminAssignedProjectListDto
{
    public IReadOnlyList<AdminAssignedProjectListItemDto> Items { get; init; } = [];
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public int TotalPages { get; init; }
}

public sealed class AdminAssignedProjectListItemDto
{
    public int ProjectId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public DateTime? ReviewedAt { get; init; }
    public AdminAssignedProjectTeamDto Team { get; init; } = new();
    public AdminProjectSupervisorDto Supervisor { get; init; } = new();
}

public sealed class AdminAssignedProjectTeamDto
{
    public int TeamId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string TeamCode { get; init; } = string.Empty;
    public int MaxMembers { get; init; }
    public int MemberCount { get; init; }
    public IReadOnlyList<AdminAssignedProjectMemberDto> Members { get; init; } = [];
}

public sealed class AdminAssignedProjectMemberDto
{
    public string UserId { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public bool IsLeader { get; init; }
    public string RoleLabel { get; init; } = string.Empty;
}
