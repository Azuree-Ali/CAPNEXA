using System.Security.Claims;
using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.Services;
using CAPNEXAAPI.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CAPNEXAAPI.Areas.Student.Controllers;

[Area(CD.STUDENT_AREA)]
[ApiController]
[Authorize(Roles = CD.STUDENT_ROLE)]
[Route("api/[area]/[controller]")]
public sealed class MilestonesController : ControllerBase
{
    private readonly IStudentMilestonesService _milestones;

    public MilestonesController(IStudentMilestonesService milestones)
    {
        _milestones = milestones;
    }

    [HttpGet]
    public async Task<IActionResult> GetMine()
        => ToResponse(await _milestones.GetMineAsync(GetUserId()));

    [HttpGet("{milestoneId:int}")]
    public async Task<IActionResult> GetById(int milestoneId)
        => ToResponse(await _milestones.GetByIdAsync(GetUserId(), milestoneId));

    [HttpPost("{milestoneId:int}/submissions")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(26 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 26 * 1024 * 1024)]
    public async Task<IActionResult> UploadSubmission(
        int milestoneId,
        [FromForm] UploadMilestoneSubmissionDto request,
        CancellationToken cancellationToken)
    {
        var result = await _milestones.UploadSubmissionAsync(GetUserId(), milestoneId, request.File, cancellationToken);
        if (!result.Succeeded)
            return ToSubmissionError(result.Error);

        return CreatedAtAction(nameof(GetSubmissions), new { milestoneId }, result.Value);
    }

    [HttpGet("{milestoneId:int}/submissions")]
    public async Task<IActionResult> GetSubmissions(int milestoneId, CancellationToken cancellationToken)
    {
        var result = await _milestones.GetSubmissionsAsync(GetUserId(), milestoneId, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : ToSubmissionError(result.Error);
    }

    [HttpGet("{milestoneId:int}/submissions/{submissionId:int}/download")]
    public async Task<IActionResult> GetSubmissionDownload(
        int milestoneId,
        int submissionId,
        CancellationToken cancellationToken)
    {
        var result = await _milestones.GetSubmissionDownloadAsync(GetUserId(), milestoneId, submissionId, cancellationToken);
        if (!result.Succeeded)
            return ToSubmissionError(result.Error);

        return File(result.Value!.Content, result.Value.ContentType, result.Value.FileName, enableRangeProcessing: true);
    }

    private string GetUserId()
        => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? string.Empty;

    private IActionResult ToResponse<T>(StudentMilestonesResult<T> result)
    {
        if (result.Succeeded)
            return Ok(result.Value);

        var (status, code, message) = result.Error switch
        {
            StudentMilestonesError.ProfileRequired => (403, "profile_completion_required", "Complete your academic profile before viewing milestones."),
            StudentMilestonesError.AccountDisabled => (403, "account_disabled", "This account has been disabled."),
            StudentMilestonesError.MilestoneNotFound => (404, "milestone_not_found", "The milestone was not found for your approved project."),
            _ => (400, "milestone_operation_failed", "The milestone operation could not be completed.")
        };

        return StatusCode(status, new { code, message });
    }

    private IActionResult ToSubmissionError(StudentSubmissionError error)
    {
        var (status, code, message) = error switch
        {
            StudentSubmissionError.ProfileRequired => (403, "profile_completion_required", "Complete your academic profile before submitting milestone work."),
            StudentSubmissionError.AccountDisabled => (403, "account_disabled", "This account has been disabled."),
            StudentSubmissionError.MilestoneNotFound or StudentSubmissionError.SubmissionNotFound => (404, "submission_resource_not_found", "The milestone or submission was not found for your approved project."),
            StudentSubmissionError.MilestoneCompleted => (409, "milestone_completed", "A completed milestone no longer accepts submissions."),
            StudentSubmissionError.FileRequired => (400, "file_required", "Attach one file to submit."),
            StudentSubmissionError.EmptyFile => (400, "file_empty", "The uploaded file is empty."),
            StudentSubmissionError.FileTooLarge => (413, "file_too_large", "The uploaded file exceeds the maximum allowed size."),
            StudentSubmissionError.InvalidFileType => (415, "unsupported_file_type", "The file type is not supported or its contents do not match its extension."),
            StudentSubmissionError.StorageUnavailable => (503, "submission_storage_unavailable", "Submission storage is temporarily unavailable."),
            _ => (500, "submission_operation_failed", "The submission operation could not be completed.")
        };

        return StatusCode(status, new { code, message });
    }
}
