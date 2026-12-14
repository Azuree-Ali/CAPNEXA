namespace CAPNEXAAPI.DTOs.Response;

public sealed class StudentSubmissionDto
{
    public int SubmissionId { get; init; }
    public int MilestoneId { get; init; }
    public int Version { get; init; }
    public string FileName { get; init; } = string.Empty;
    public string ContentType { get; init; } = string.Empty;
    public long FileSizeBytes { get; init; }
    public string Sha256 { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTime SubmittedAt { get; init; }
    public bool IsLatest { get; init; }
}

public sealed class StudentSubmissionDownloadDto
{
    public Stream Content { get; init; } = Stream.Null;
    public string FileName { get; init; } = string.Empty;
    public string ContentType { get; init; } = "application/octet-stream";
}
