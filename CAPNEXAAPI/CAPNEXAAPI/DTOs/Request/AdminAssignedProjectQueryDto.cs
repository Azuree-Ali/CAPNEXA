namespace CAPNEXAAPI.DTOs.Request;

public sealed class AdminAssignedProjectQueryDto
{
    public string? Title { get; set; }
    public string? TeamCode { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
