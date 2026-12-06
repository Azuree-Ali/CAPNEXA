namespace CAPNEXAAPI.DTOs.Response;

public sealed class AdminStaffAdminListDto
{
    public IReadOnlyList<AdminStaffAdminListItemDto> Items { get; init; } = [];
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public int TotalPages { get; init; }
}

public sealed class AdminStaffAdminListItemDto
{
    public string UserId { get; init; } = string.Empty;
    public string? Email { get; init; }
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
    public bool IsSeedAdmin { get; init; }
    public bool IsCurrentUser { get; init; }
    public bool HasSupervisorProfile { get; init; }
}
