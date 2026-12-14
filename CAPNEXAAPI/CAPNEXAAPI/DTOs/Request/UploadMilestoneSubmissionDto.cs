using Microsoft.AspNetCore.Http;

namespace CAPNEXAAPI.DTOs.Request;

public sealed class UploadMilestoneSubmissionDto
{
    public IFormFile? File { get; set; }
}
