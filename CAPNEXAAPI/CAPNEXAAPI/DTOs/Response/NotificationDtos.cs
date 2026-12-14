namespace CAPNEXAAPI.DTOs.Response;

public sealed class NotificationDto
{
    public int Id { get; init; }
    public string Type { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string? Message { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public bool IsRead { get; init; }
    public string? ResourceType { get; init; }
    public int? ResourceId { get; init; }
}

public sealed class NotificationPageDto
{
    public IReadOnlyList<NotificationDto> Items { get; init; } = [];
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
}

public sealed class NotificationUnreadCountDto
{
    public int UnreadCount { get; init; }
}

public sealed class NotificationReadAllDto
{
    public int UpdatedCount { get; init; }
}
