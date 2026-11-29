namespace CAPNEXAAPI.DTOs.Response;

public sealed class AdminAuditLogListDto
{
    public IReadOnlyList<AdminAuditLogItemDto> Items { get; init; } = [];
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public int TotalPages { get; init; }
}

public sealed class AdminAuditLogItemDto
{
    public int Id { get; init; }
    public string Action { get; init; } = string.Empty;
    public string? EntityType { get; init; }
    public string? EntityId { get; init; }
    public string? UserId { get; init; }
    public string? ActorName { get; init; }
    public string? Description { get; init; }
    public DateTime CreatedAt { get; init; }
}

public sealed class AdminAuditLogActionsDto
{
    public IReadOnlyList<AdminAuditLogActionDto> Actions { get; init; } = [];
}

public sealed class AdminAuditLogActionDto
{
    public string Action { get; init; } = string.Empty;
    public string Group { get; init; } = string.Empty;
}
