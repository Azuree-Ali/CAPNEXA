namespace CAPNEXAAPI.DTOs.Response;

public sealed class SecurityAuditLogListDto
{
    public IReadOnlyList<SecurityAuditLogListItemDto> Items { get; init; } = [];
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public int TotalPages { get; init; }
}
