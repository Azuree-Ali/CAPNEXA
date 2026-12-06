namespace CAPNEXAAPI.DTOs.Response;

public sealed class AdminStaffRoleDto
{
    public string UserId { get; init; } = string.Empty;
    public string? Email { get; init; }
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public string Role { get; init; } = string.Empty;
    public int? SupervisorId { get; init; }
    public AdminSupervisorDetailDto? Supervisor { get; init; }
}
