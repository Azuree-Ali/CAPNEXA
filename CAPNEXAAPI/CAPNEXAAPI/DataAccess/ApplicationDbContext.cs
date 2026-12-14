using CAPNEXAAPI.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CAPNEXAAPI.DataAccess;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();
    public DbSet<SupervisorProfile> SupervisorProfiles => Set<SupervisorProfile>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Milestone> Milestones => Set<Milestone>();
    public DbSet<MilestoneRequirement> MilestoneRequirements => Set<MilestoneRequirement>();
    public DbSet<Submission> Submissions => Set<Submission>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        });

        builder.Entity<StudentProfile>(entity =>
        {
            entity.HasIndex(x => x.UserId).IsUnique();
            entity.HasIndex(x => x.StudentNumber).IsUnique();
            entity.Property(x => x.StudentNumber).HasMaxLength(50).IsRequired();
            entity.HasOne(x => x.User).WithOne(x => x.StudentProfile).HasForeignKey<StudentProfile>(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<SupervisorProfile>(entity =>
        {
            entity.HasIndex(x => x.UserId).IsUnique();
            entity.HasOne(x => x.User).WithOne(x => x.SupervisorProfile).HasForeignKey<SupervisorProfile>(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<Team>(entity =>
        {
            entity.HasIndex(x => x.TeamCode).IsUnique();
            entity.Property(x => x.TeamCode).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(150).IsRequired();
            entity.HasOne(x => x.CreatedByStudent).WithMany(x => x.CreatedTeams).HasForeignKey(x => x.CreatedByStudentId).OnDelete(DeleteBehavior.SetNull);
        });
        builder.Entity<TeamMember>(entity =>
        {
            entity.HasIndex(x => x.StudentId).IsUnique();
            entity.HasIndex(x => new { x.TeamId, x.StudentId }).IsUnique();
            entity.HasOne(x => x.Team).WithMany(x => x.Members).HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Student).WithMany(x => x.TeamMemberships).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<Project>(entity =>
        {
            entity.Property(x => x.Title).HasMaxLength(250).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(50).IsRequired();
            entity.Property(x => x.RejectionReason).HasMaxLength(2000);
            entity.Property(x => x.ReviewReason).HasMaxLength(2000);
            entity.HasIndex(x => x.TeamId)
                .IsUnique()
                .HasFilter("[Status] <> 'Rejected'");
            entity.HasIndex(x => new { x.Status, x.SubmittedAt });
            entity.HasOne(x => x.Team).WithMany(x => x.Projects).HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Supervisor).WithMany(x => x.Projects).HasForeignKey(x => x.SupervisorId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(x => x.ReviewedByUser).WithMany().HasForeignKey(x => x.ReviewedByUserId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<Milestone>(entity =>
        {
            entity.Property(x => x.Title).HasMaxLength(250).IsRequired();
            entity.Property(x => x.ProgressPercentage).HasDefaultValue(0);
            entity.Property(x => x.SupervisorInstructions).HasMaxLength(4000);
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_Milestones_ProgressPercentage_Range", "[ProgressPercentage] >= 0 AND [ProgressPercentage] <= 100"));
            entity.HasOne(x => x.Project).WithMany(x => x.Milestones).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<MilestoneRequirement>(entity =>
        {
            entity.Property(x => x.Text).HasMaxLength(500).IsRequired();
            entity.HasIndex(x => new { x.MilestoneId, x.Order }).IsUnique();
            entity.HasOne(x => x.Milestone).WithMany(x => x.Requirements).HasForeignKey(x => x.MilestoneId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<Submission>(entity =>
        {
            entity.Property(x => x.StorageKey).HasMaxLength(1024);
            entity.Property(x => x.FileName).HasMaxLength(255);
            entity.Property(x => x.ContentType).HasMaxLength(150);
            entity.Property(x => x.Sha256).HasMaxLength(64);
            entity.HasIndex(x => new { x.MilestoneId, x.Version }).IsUnique();
            entity.HasOne(x => x.Milestone).WithMany(x => x.Submissions).HasForeignKey(x => x.MilestoneId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.UploadedByUser).WithMany().HasForeignKey(x => x.UploadedByUserId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<Review>(entity =>
        {
            entity.Property(x => x.Grade).HasPrecision(5, 2);
            entity.HasOne(x => x.Submission).WithMany(x => x.Reviews).HasForeignKey(x => x.SubmissionId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Supervisor).WithMany(x => x.Reviews).HasForeignKey(x => x.SupervisorId).OnDelete(DeleteBehavior.SetNull);
        });
        builder.Entity<Notification>(entity =>
        {
            entity.Property(x => x.Title).HasMaxLength(200).IsRequired();
            entity.Property(x => x.ResourceType).HasMaxLength(100);
            entity.HasIndex(x => new { x.UserId, x.CreatedAt });
            entity.HasOne(x => x.User).WithMany(x => x.Notifications).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<AuditLog>(entity =>
        {
            entity.HasOne(x => x.User).WithMany(x => x.AuditLogs).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.SetNull);
        });
        builder.Entity<RefreshToken>(entity =>
        {
            entity.HasIndex(x => x.TokenHash).IsUnique();
            entity.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
