namespace CAPNEXAAPI.DTOs.Response;

public sealed class AdminProfileDto
{
    public string FullName { get; init; } = string.Empty;
    public string? Email { get; init; }
    public DateTime CreatedAt { get; init; }
}
