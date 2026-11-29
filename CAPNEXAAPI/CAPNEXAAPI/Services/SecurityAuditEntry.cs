namespace CAPNEXAAPI.Services;

public sealed class SecurityAuditEntry
{
    public required string EventType { get; init; }
    public required string Outcome { get; init; }
    public string? ReasonCode { get; init; }
    public string? ActorUserId { get; init; }
    public string? TargetUserId { get; init; }
    public string? Provider { get; init; }
    public string? MaskedIdentifier { get; init; }
    public string? ResourceType { get; init; }
    public string? ResourceId { get; init; }
}
