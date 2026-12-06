namespace CAPNEXAAPI.DTOs.Request;

public sealed class CreateSupervisorProfileDto
{
    public string? Department { get; set; }

    public string? Specialization { get; set; }

    public string? ResearchInterests { get; set; }

    public int? MaxProjects { get; set; }
}
