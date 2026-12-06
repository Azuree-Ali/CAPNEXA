namespace CAPNEXAAPI.DTOs.Request;

public sealed class UpdateStaffRoleDto
{
    public string? Role { get; set; }

    public CreateSupervisorProfileDto? SupervisorProfile { get; set; }
}
