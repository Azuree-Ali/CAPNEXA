namespace CAPNEXAAPI.DTOs.Response;

public sealed class SecurityAuditLogListItemDto
{
    public long Id { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public string EventType { get; init; } = string.Empty;
    public string Outcome { get; init; } = string.Empty;
    public string? ReasonCode { get; init; }
    public string? Provider { get; init; }
    public string? ActorUserId { get; init; }
    public string? TargetUserId { get; init; }
    public string? MaskedIdentifier { get; init; }
    public string? IpAddress { get; init; }
    public string? ResourceType { get; init; }
    public string? ResourceId { get; init; }
    public string? CorrelationId { get; init; }
}
