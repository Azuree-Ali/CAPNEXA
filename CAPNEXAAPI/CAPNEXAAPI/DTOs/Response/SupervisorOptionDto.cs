namespace CAPNEXAAPI.DTOs.Response;

public sealed class SupervisorOptionDto
{
    public int SupervisorId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Department { get; init; }
    public string? Specialization { get; init; }
}
