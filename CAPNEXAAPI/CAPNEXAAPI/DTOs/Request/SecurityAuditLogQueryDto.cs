namespace CAPNEXAAPI.DTOs.Request;

public sealed class SecurityAuditLogQueryDto
{
    public string? EventType { get; set; }
    public string? Outcome { get; set; }
    public string? UserId { get; set; }
    public string? Provider { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
