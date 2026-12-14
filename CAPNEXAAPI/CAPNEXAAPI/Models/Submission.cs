namespace CAPNEXAAPI.Models;

public class Submission
{
    public int Id { get; set; }
    public int MilestoneId { get; set; }
    public string Status { get; set; } = "Submitted";
    public string? StorageKey { get; set; }
    public string? FileName { get; set; }
    public string? ContentType { get; set; }
    public long? FileSizeBytes { get; set; }
    public string? Sha256 { get; set; }
    public string? UploadedByUserId { get; set; }
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    public int Version { get; set; } = 1;

    public Milestone Milestone { get; set; } = null!;
    public ApplicationUser? UploadedByUser { get; set; }
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
}
