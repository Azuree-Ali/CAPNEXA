namespace CAPNEXAAPI.Models;

public class SecurityAuditLog
{
    public long Id { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Outcome { get; set; } = string.Empty;
    public string? ReasonCode { get; set; }
    public string? ActorUserId { get; set; }
    public string? TargetUserId { get; set; }
    public string? Provider { get; set; }
    public string? MaskedIdentifier { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? CorrelationId { get; set; }
    public string? ResourceType { get; set; }
    public string? ResourceId { get; set; }
}
