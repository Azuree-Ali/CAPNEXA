using CAPNEXAAPI.DTOs.Response;
using CAPNEXAAPI.DataAccess;
using CAPNEXAAPI.Models;
using CAPNEXAAPI.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Data;
using System.IO.Compression;
using System.Security.Cryptography;

namespace CAPNEXAAPI.Services;

public sealed class StudentMilestonesService : IStudentMilestonesService
{
    private readonly IRepository<StudentProfile> _students;
    private readonly IRepository<TeamMember> _teamMembers;
    private readonly IRepository<Project> _projects;
    private readonly ApplicationDbContext _db;
    private readonly ISubmissionFileStorage _fileStorage;
    private readonly SubmissionUploadOptions _uploadOptions;
    private readonly ILogger<StudentMilestonesService> _logger;

    public StudentMilestonesService(
        IRepository<StudentProfile> students,
        IRepository<TeamMember> teamMembers,
        IRepository<Project> projects,
        ApplicationDbContext db,
        ISubmissionFileStorage fileStorage,
        IOptions<SubmissionUploadOptions> uploadOptions,
        ILogger<StudentMilestonesService> logger)
    {
        _students = students;
        _teamMembers = teamMembers;
        _projects = projects;
        _db = db;
        _fileStorage = fileStorage;
        _uploadOptions = uploadOptions.Value;
        _logger = logger;
    }

    public async Task<StudentSubmissionResult<StudentSubmissionDto>> UploadSubmissionAsync(
        string userId,
        int milestoneId,
        IFormFile? file,
        CancellationToken cancellationToken = default)
    {
        if (file is null)
            return SubmissionFailure<StudentSubmissionDto>(StudentSubmissionError.FileRequired);
        if (file.Length == 0)
            return SubmissionFailure<StudentSubmissionDto>(StudentSubmissionError.EmptyFile);
        if (file.Length > _uploadOptions.MaximumFileSizeBytes)
            return SubmissionFailure<StudentSubmissionDto>(StudentSubmissionError.FileTooLarge);

        var access = await GetAccessAsync(userId);
        if (access.Error != StudentMilestonesError.None)
        {
            var error = access.Error == StudentMilestonesError.ProfileRequired
                ? StudentSubmissionError.ProfileRequired
                : StudentSubmissionError.AccountDisabled;
            return SubmissionFailure<StudentSubmissionDto>(error);
        }

        var milestone = await GetOwnedMilestoneAsync(userId, milestoneId, cancellationToken);
        if (milestone is null)
            return SubmissionFailure<StudentSubmissionDto>(StudentSubmissionError.MilestoneNotFound);
        if (milestone.Status == MilestoneStatuses.Completed)
            return SubmissionFailure<StudentSubmissionDto>(StudentSubmissionError.MilestoneCompleted);

        var fileName = NormalizeFileName(file.FileName);
        var fileType = await DetectFileTypeAsync(file, fileName, cancellationToken);
        if (fileType is null)
            return SubmissionFailure<StudentSubmissionDto>(StudentSubmissionError.InvalidFileType);

        string sha256;
        await using (var hashStream = file.OpenReadStream())
            sha256 = Convert.ToHexString(await SHA256.HashDataAsync(hashStream, cancellationToken)).ToLowerInvariant();

        var storageKey = $"submissions/{milestone.ProjectId}/{milestoneId}/{Guid.NewGuid():N}";
        try
        {
            await using var uploadStream = file.OpenReadStream();
            await _fileStorage.UploadAsync(storageKey, uploadStream, file.Length, fileType.Value.ContentType, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Could not save a milestone submission file. MilestoneId: {MilestoneId}", milestoneId);
            return SubmissionFailure<StudentSubmissionDto>(StudentSubmissionError.StorageUnavailable);
        }

        try
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var latestVersion = await _db.Submissions
                .Where(submission => submission.MilestoneId == milestoneId)
                .MaxAsync(submission => (int?)submission.Version, cancellationToken) ?? 0;

            var submission = new Submission
            {
                MilestoneId = milestoneId,
                Version = latestVersion + 1,
                Status = "Submitted",
                StorageKey = storageKey,
                FileName = fileName,
                ContentType = fileType.Value.ContentType,
                FileSizeBytes = file.Length,
                Sha256 = sha256,
                UploadedByUserId = userId,
                SubmittedAt = DateTime.UtcNow
            };
            _db.Submissions.Add(submission);
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return SubmissionSuccess(ToSubmissionDto(submission, isLatest: true));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            await DeleteUnreferencedObjectAsync(storageKey, cancellationToken);
            _logger.LogError(exception, "Could not record the uploaded milestone submission. MilestoneId: {MilestoneId}", milestoneId);
            return SubmissionFailure<StudentSubmissionDto>(StudentSubmissionError.OperationFailed);
        }
    }

    public async Task<StudentSubmissionResult<IReadOnlyList<StudentSubmissionDto>>> GetSubmissionsAsync(
        string userId,
        int milestoneId,
        CancellationToken cancellationToken = default)
    {
        var access = await GetAccessAsync(userId);
        if (access.Error != StudentMilestonesError.None)
        {
            var error = access.Error == StudentMilestonesError.ProfileRequired
                ? StudentSubmissionError.ProfileRequired
                : StudentSubmissionError.AccountDisabled;
            return SubmissionFailure<IReadOnlyList<StudentSubmissionDto>>(error);
        }

        var milestone = await GetOwnedMilestoneAsync(userId, milestoneId, cancellationToken);
        if (milestone is null)
            return SubmissionFailure<IReadOnlyList<StudentSubmissionDto>>(StudentSubmissionError.MilestoneNotFound);

        var submissions = await _db.Submissions.AsNoTracking()
            .Where(submission => submission.MilestoneId == milestoneId)
            .OrderByDescending(submission => submission.Version)
            .ToArrayAsync(cancellationToken);
        var latestVersion = submissions.FirstOrDefault()?.Version;
        return SubmissionSuccess<IReadOnlyList<StudentSubmissionDto>>(
            submissions.Select(submission => ToSubmissionDto(submission, submission.Version == latestVersion)).ToArray());
    }

    public async Task<StudentSubmissionResult<StudentSubmissionDownloadDto>> GetSubmissionDownloadAsync(
        string userId,
        int milestoneId,
        int submissionId,
        CancellationToken cancellationToken = default)
    {
        var access = await GetAccessAsync(userId);
        if (access.Error != StudentMilestonesError.None)
        {
            var error = access.Error == StudentMilestonesError.ProfileRequired
                ? StudentSubmissionError.ProfileRequired
                : StudentSubmissionError.AccountDisabled;
            return SubmissionFailure<StudentSubmissionDownloadDto>(error);
        }

        var submission = await _db.Submissions.AsNoTracking()
            .Where(item => item.Id == submissionId && item.MilestoneId == milestoneId &&
                item.Milestone.Project.Status == ProjectStatuses.Approved &&
                item.Milestone.Project.Team.Members.Any(member => member.Student.UserId == userId))
            .Select(item => new
            {
                item.StorageKey,
                item.FileName,
                item.ContentType
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (submission is null || string.IsNullOrWhiteSpace(submission.StorageKey))
            return SubmissionFailure<StudentSubmissionDownloadDto>(StudentSubmissionError.SubmissionNotFound);

        try
        {
            var content = await _fileStorage.OpenReadAsync(submission.StorageKey, cancellationToken);
            return SubmissionSuccess(new StudentSubmissionDownloadDto
            {
                Content = content,
                FileName = submission.FileName ?? "submission",
                ContentType = submission.ContentType ?? "application/octet-stream"
            });
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Could not read the stored file for submission {SubmissionId}", submissionId);
            return SubmissionFailure<StudentSubmissionDownloadDto>(StudentSubmissionError.StorageUnavailable);
        }
    }

    private Task<Milestone?> GetOwnedMilestoneAsync(string userId, int milestoneId, CancellationToken cancellationToken)
        => _db.Milestones.AsNoTracking()
            .Where(milestone => milestone.Id == milestoneId &&
                milestone.Project.Status == ProjectStatuses.Approved &&
                milestone.Project.Team.Members.Any(member => member.Student.UserId == userId))
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<(string ContentType, string Extension)?> DetectFileTypeAsync(
        IFormFile file,
        string fileName,
        CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!_uploadOptions.AllowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
            return null;

        await using var stream = file.OpenReadStream();
        var signature = new byte[Math.Min(8, checked((int)Math.Min(file.Length, 8)))];
        var read = await stream.ReadAsync(signature, cancellationToken);
        stream.Position = 0;

        if (extension == ".pdf")
            return read >= 5 && signature.AsSpan(0, 5).SequenceEqual("%PDF-"u8)
                ? ("application/pdf", extension)
                : null;

        if (extension is not (".docx" or ".pptx" or ".xlsx" or ".zip") ||
            read < 4 || signature[0] != 0x50 || signature[1] != 0x4b ||
            (signature[2] != 0x03 && signature[2] != 0x05 && signature[2] != 0x07))
            return null;

        try
        {
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
            var entries = archive.Entries.Select(entry => entry.FullName).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var isExpectedOfficeFile = extension switch
            {
                ".docx" => entries.Contains("[Content_Types].xml") && entries.Contains("word/document.xml"),
                ".pptx" => entries.Contains("[Content_Types].xml") && entries.Contains("ppt/presentation.xml"),
                ".xlsx" => entries.Contains("[Content_Types].xml") && entries.Contains("xl/workbook.xml"),
                ".zip" => archive.Entries.Count > 0,
                _ => false
            };
            if (!isExpectedOfficeFile)
                return null;
        }
        catch (InvalidDataException)
        {
            return null;
        }

        var contentType = extension switch
        {
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            _ => "application/zip"
        };
        return (contentType, extension);
    }

    private static string NormalizeFileName(string fileName)
    {
        var leafName = Path.GetFileName((fileName ?? string.Empty).Replace('\\', '/'));
        var safeName = string.Concat(leafName.Where(character => !char.IsControl(character)));
        return safeName.Length <= 255 ? safeName : safeName[^255..];
    }

    private static StudentSubmissionDto ToSubmissionDto(Submission submission, bool isLatest)
        => new()
        {
            SubmissionId = submission.Id,
            MilestoneId = submission.MilestoneId,
            Version = submission.Version,
            FileName = submission.FileName ?? string.Empty,
            ContentType = submission.ContentType ?? "application/octet-stream",
            FileSizeBytes = submission.FileSizeBytes ?? 0,
            Sha256 = submission.Sha256 ?? string.Empty,
            Status = submission.Status,
            SubmittedAt = submission.SubmittedAt,
            IsLatest = isLatest
        };

    private async Task DeleteUnreferencedObjectAsync(string storageKey, CancellationToken cancellationToken)
    {
        try
        {
            await _fileStorage.DeleteAsync(storageKey, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogWarning(exception, "Could not clean up an unreferenced submission object with key {StorageKey}", storageKey);
        }
    }

    private static StudentSubmissionResult<T> SubmissionSuccess<T>(T value) => new(value);
    private static StudentSubmissionResult<T> SubmissionFailure<T>(StudentSubmissionError error) => new(default, error);

    public async Task<StudentMilestonesResult<StudentMilestoneListDto>> GetMineAsync(string userId)
    {
        var access = await GetAccessAsync(userId);
        if (access.Error != StudentMilestonesError.None)
            return new(null, access.Error);

        var membership = await _teamMembers.GetOneAsync(
            member => member.StudentId == access.Student!.Id,
            IsTracking: false);

        if (membership is null)
            return new(new StudentMilestoneListDto());

        var project = await GetApprovedProjectAsync(membership.TeamId);
        if (project is null)
            return new(new StudentMilestoneListDto());

        var milestones = project.Milestones.OrderBy(milestone => milestone.Order).ToArray();
        var completedCount = milestones.Count(milestone => milestone.Status == MilestoneStatuses.Completed);
        var inProgressCount = milestones.Count(milestone => milestone.Status == MilestoneStatuses.InProgress);
        var finalSubmissionDate = milestones
            .Where(milestone => milestone.DueDate.HasValue)
            .MaxBy(milestone => milestone.DueDate)
            ?.DueDate;

        return new(new StudentMilestoneListDto
        {
            ProjectId = project.Id,
            ProjectTitle = project.Title,
            OverallProgressPercentage = CalculateOverallProgress(milestones),
            FinalSubmissionDate = finalSubmissionDate,
            CompletedCount = completedCount,
            InProgressCount = inProgressCount,
            Milestones = milestones.Select(ToSummary).ToArray()
        });
    }

    public async Task<StudentMilestonesResult<StudentMilestoneDetailDto>> GetByIdAsync(string userId, int milestoneId)
    {
        var access = await GetAccessAsync(userId);
        if (access.Error != StudentMilestonesError.None)
            return new(null, access.Error);

        var membership = await _teamMembers.GetOneAsync(
            member => member.StudentId == access.Student!.Id,
            IsTracking: false);

        if (membership is null)
            return new(null, StudentMilestonesError.MilestoneNotFound);

        var project = await GetApprovedProjectAsync(membership.TeamId);
        if (project is null)
            return new(null, StudentMilestonesError.MilestoneNotFound);

        var orderedMilestones = project.Milestones.OrderBy(milestone => milestone.Order).ToArray();
        var milestone = orderedMilestones.FirstOrDefault(item => item.Id == milestoneId);
        if (milestone is null)
            return new(null, StudentMilestonesError.MilestoneNotFound);

        return new(new StudentMilestoneDetailDto
        {
            MilestoneId = milestone.Id,
            ProjectId = project.Id,
            Order = milestone.Order,
            TotalMilestones = orderedMilestones.Length,
            Title = milestone.Title,
            Description = milestone.Description,
            StartDate = milestone.StartDate,
            DueDate = milestone.DueDate,
            Status = milestone.Status,
            ProgressPercentage = milestone.ProgressPercentage,
            DaysRemaining = GetDaysRemaining(milestone.DueDate, milestone.Status),
            IsOverdue = IsOverdue(milestone.DueDate, milestone.Status),
            Requirements = milestone.Requirements
                .OrderBy(requirement => requirement.Order)
                .Select(requirement => requirement.Text)
                .ToArray(),
            SupervisorInstructions = milestone.SupervisorInstructions
        });
    }

    private async Task<(StudentProfile? Student, StudentMilestonesError Error)> GetAccessAsync(string userId)
    {
        var student = await _students.GetOneAsync(
            profile => profile.UserId == userId,
            [profile => profile.User],
            IsTracking: false);

        if (student is null ||
            string.IsNullOrWhiteSpace(student.StudentNumber) ||
            string.IsNullOrWhiteSpace(student.Department) ||
            string.IsNullOrWhiteSpace(student.AcademicYear))
            return (null, StudentMilestonesError.ProfileRequired);

        if (!student.User.IsActive)
            return (null, StudentMilestonesError.AccountDisabled);

        return (student, StudentMilestonesError.None);
    }

    private async Task<Project?> GetApprovedProjectAsync(int teamId)
        => await _projects.GetQueryable(IsTracking: false)
            .Where(project => project.TeamId == teamId && project.Status == ProjectStatuses.Approved)
            .Include(project => project.Milestones)
                .ThenInclude(milestone => milestone.Requirements)
            .OrderByDescending(project => project.CreatedAt)
            .FirstOrDefaultAsync();

    private static StudentMilestoneSummaryDto ToSummary(Milestone milestone)
        => new()
        {
            MilestoneId = milestone.Id,
            Order = milestone.Order,
            Title = milestone.Title,
            StartDate = milestone.StartDate,
            DueDate = milestone.DueDate,
            Status = milestone.Status,
            ProgressPercentage = milestone.ProgressPercentage,
            DaysRemaining = GetDaysRemaining(milestone.DueDate, milestone.Status),
            IsOverdue = IsOverdue(milestone.DueDate, milestone.Status)
        };

    private static int CalculateOverallProgress(IReadOnlyCollection<Milestone> milestones)
        => milestones.Count == 0
            ? 0
            : (int)Math.Round(milestones.Average(milestone => milestone.ProgressPercentage), MidpointRounding.AwayFromZero);

    private static int? GetDaysRemaining(DateTime? dueDate, string status)
        => dueDate is null || status == MilestoneStatuses.Completed
            ? null
            : Math.Max(0, (dueDate.Value.Date - DateTime.UtcNow.Date).Days);

    private static bool IsOverdue(DateTime? dueDate, string status)
        => dueDate.HasValue && status != MilestoneStatuses.Completed && dueDate.Value.Date < DateTime.UtcNow.Date;
}
