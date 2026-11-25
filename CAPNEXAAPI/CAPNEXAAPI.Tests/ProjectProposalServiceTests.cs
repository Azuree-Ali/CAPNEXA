using CAPNEXAAPI.DataAccess;
using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.Models;
using CAPNEXAAPI.Repositories;
using CAPNEXAAPI.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CAPNEXAAPI.Tests;

public sealed class ProjectProposalServiceTests
{
    private const string ClientIp = "10.0.0.9";

    [Fact]
    public async Task Create_WritesAuditWithGeneratedProjectId()
    {
        await using var fixture = await Fixture.CreateAsync();
        var userId = await fixture.CreateStudentAsync("creator@example.test");
        const string title = "SensitiveTitleXYZ";
        const string description = "Sensitive description that must not be stored in audit logs.";

        var result = await fixture.Service.CreateAsync(
            userId,
            new CreateProjectProposalDto { Title = title, Description = description },
            ClientIp);

        Assert.True(result.Succeeded);
        var projectId = result.Value!.ProjectId;
        Assert.True(projectId > 0);
        Assert.True(await fixture.Db.Projects.AsNoTracking()
            .AnyAsync(project => project.Id == projectId && project.Status == ProjectStatuses.Draft));
        var audit = Assert.Single(await AuditsAsync(fixture.Db, "ProjectProposalCreated"));
        Assert.Equal("ProjectProposalCreated", audit.Action);
        Assert.Equal("Project", audit.EntityName);
        Assert.Equal(projectId.ToString(), audit.EntityId);
        Assert.Equal(userId, audit.UserId);
        Assert.Equal(ClientIp, audit.IpAddress);
        Assert.Equal("Project proposal draft created.", audit.Description);
        Assert.InRange(audit.CreatedAt, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(1));
        AssertNoSensitiveValue(audit, title, description, "creator@example.test");
    }

    [Fact]
    public async Task Create_DuplicateActiveProposalWritesNoAdditionalAudit()
    {
        await using var fixture = await Fixture.CreateAsync();
        var leader = await fixture.CreateStudentAsync("duplicate@example.test");
        await fixture.Service.CreateAsync(
            leader,
            new CreateProjectProposalDto { Title = "First Draft", Description = "First draft description." },
            ClientIp);

        var duplicate = await fixture.Service.CreateAsync(
            leader,
            new CreateProjectProposalDto { Title = "Second Draft", Description = "Second draft description." },
            ClientIp);

        Assert.Equal(ProjectProposalError.ActiveProposalExists, duplicate.Error);
        Assert.Single(await AuditsAsync(fixture.Db, "ProjectProposalCreated"));
    }

    [Fact]
    public async Task Create_WithoutTeamWritesNoAudit()
    {
        await using var fixture = await Fixture.CreateAsync();
        var userId = await fixture.CreateStudentAsync("no-team@example.test", withTeam: false);

        var result = await fixture.Service.CreateAsync(
            userId,
            new CreateProjectProposalDto { Title = "No Team", Description = "No team proposal description." },
            ClientIp);

        Assert.Equal(ProjectProposalError.TeamRequired, result.Error);
        Assert.Empty(await fixture.Db.AuditLogs.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task Create_WithIncompleteProfileOrDisabledAccountWritesNoAudit()
    {
        await using var fixture = await Fixture.CreateAsync();
        var incomplete = await fixture.CreateStudentAsync(
            "incomplete@example.test", completeProfile: false);
        var disabled = await fixture.CreateStudentAsync("disabled@example.test", active: false);

        var incompleteResult = await fixture.Service.CreateAsync(
            incomplete,
            new CreateProjectProposalDto { Title = "Incomplete", Description = "Incomplete profile description." },
            ClientIp);
        var disabledResult = await fixture.Service.CreateAsync(
            disabled,
            new CreateProjectProposalDto { Title = "Disabled", Description = "Disabled account description." },
            ClientIp);

        Assert.Equal(ProjectProposalError.ProfileRequired, incompleteResult.Error);
        Assert.Equal(ProjectProposalError.AccountDisabled, disabledResult.Error);
        Assert.Empty(await fixture.Db.AuditLogs.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task Update_ChangedValuesWriteAuditWithProjectId()
    {
        await using var fixture = await Fixture.CreateAsync();
        var leader = await fixture.CreateStudentAsync("update@example.test");
        const string title = "Secret Updated Title";
        const string description = "Secret updated description that must stay out of audit fields.";
        var created = await fixture.Service.CreateAsync(
            leader,
            new CreateProjectProposalDto { Title = "Original Title", Description = "Original description text." },
            ClientIp);

        var updated = await fixture.Service.UpdateAsync(
            leader,
            created.Value!.ProjectId,
            new CreateProjectProposalDto { Title = $"  {title}  ", Description = $" {description} " },
            ClientIp);

        Assert.True(updated.Succeeded);
        var audit = Assert.Single(await AuditsAsync(fixture.Db, "ProjectProposalUpdated"));
        Assert.Equal("ProjectProposalUpdated", audit.Action);
        Assert.Equal("Project", audit.EntityName);
        Assert.Equal(created.Value.ProjectId.ToString(), audit.EntityId);
        Assert.Equal(leader, audit.UserId);
        Assert.Equal(ClientIp, audit.IpAddress);
        Assert.Equal("Project proposal draft updated.", audit.Description);
        Assert.InRange(audit.CreatedAt, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(1));
        AssertNoSensitiveValue(audit, title, description, "update@example.test");
    }

    [Fact]
    public async Task Update_UnchangedTrimmedValuesWriteNoAudit()
    {
        await using var fixture = await Fixture.CreateAsync();
        var leader = await fixture.CreateStudentAsync("no-op@example.test");
        var created = await fixture.Service.CreateAsync(
            leader,
            new CreateProjectProposalDto { Title = "Same Title", Description = "Same description text." },
            ClientIp);

        var result = await fixture.Service.UpdateAsync(
            leader,
            created.Value!.ProjectId,
            new CreateProjectProposalDto { Title = "  Same Title  ", Description = " Same description text. " },
            ClientIp);

        Assert.True(result.Succeeded);
        Assert.Equal("Same Title", result.Value!.Title);
        Assert.Empty(await AuditsAsync(fixture.Db, "ProjectProposalUpdated"));
        Assert.Single(await AuditsAsync(fixture.Db, "ProjectProposalCreated"));
    }

    [Fact]
    public async Task Update_NotFoundOrNotEditableWritesNoAudit()
    {
        await using var fixture = await Fixture.CreateAsync();
        var leader = await fixture.CreateStudentAsync("update-fail@example.test");
        var created = await fixture.Service.CreateAsync(
            leader,
            new CreateProjectProposalDto { Title = "Draft Title", Description = "Draft description text." },
            ClientIp);
        var projectId = created.Value!.ProjectId;
        var project = await fixture.Db.Projects.SingleAsync(item => item.Id == projectId);
        project.Status = ProjectStatuses.PendingReview;
        await fixture.Db.SaveChangesAsync();

        var missing = await fixture.Service.UpdateAsync(
            leader,
            999999,
            new CreateProjectProposalDto { Title = "Missing", Description = "Missing proposal description." },
            ClientIp);
        var notEditable = await fixture.Service.UpdateAsync(
            leader,
            projectId,
            new CreateProjectProposalDto { Title = "Changed", Description = "Changed proposal description." },
            ClientIp);

        Assert.Equal(ProjectProposalError.ProposalNotFound, missing.Error);
        Assert.Equal(ProjectProposalError.ProposalNotEditable, notEditable.Error);
        Assert.Empty(await AuditsAsync(fixture.Db, "ProjectProposalUpdated"));
    }

    [Fact]
    public async Task Submit_WritesAuditAfterPersistingStatusAndSubmittedAt()
    {
        await using var fixture = await Fixture.CreateAsync();
        var leader = await fixture.CreateStudentAsync("submit@example.test");
        const string title = "Secret Submit Title";
        const string description = "Secret submit description that must stay out of audit fields.";
        var created = await fixture.Service.CreateAsync(
            leader,
            new CreateProjectProposalDto { Title = title, Description = description },
            ClientIp);

        var submitted = await fixture.Service.SubmitAsync(leader, created.Value!.ProjectId, ClientIp);

        Assert.True(submitted.Succeeded);
        var stored = await fixture.Db.Projects.AsNoTracking()
            .SingleAsync(project => project.Id == created.Value.ProjectId);
        Assert.Equal(ProjectStatuses.PendingReview, stored.Status);
        Assert.NotNull(stored.SubmittedAt);
        var audit = Assert.Single(await AuditsAsync(fixture.Db, "ProjectProposalSubmitted"));
        Assert.Equal("ProjectProposalSubmitted", audit.Action);
        Assert.Equal("Project", audit.EntityName);
        Assert.Equal(created.Value.ProjectId.ToString(), audit.EntityId);
        Assert.Equal(leader, audit.UserId);
        Assert.Equal(ClientIp, audit.IpAddress);
        Assert.Equal("Project proposal submitted for review.", audit.Description);
        Assert.InRange(audit.CreatedAt, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(1));
        AssertNoSensitiveValue(audit, title, description, "submit@example.test");
    }

    [Fact]
    public async Task Submit_InvalidLeaderOrDraftWritesNoAudit()
    {
        await using var fixture = await Fixture.CreateAsync();
        var leader = await fixture.CreateStudentAsync("submit-fail@example.test");
        var created = await fixture.Service.CreateAsync(
            leader,
            new CreateProjectProposalDto { Title = "Draft", Description = "Draft description text." },
            ClientIp);
        var projectId = created.Value!.ProjectId;
        var leaderProfileId = await fixture.Db.StudentProfiles.AsNoTracking()
            .Where(profile => profile.UserId == leader)
            .Select(profile => profile.Id)
            .SingleAsync();
        var teamId = await fixture.Db.TeamMembers.AsNoTracking()
            .Where(member => member.StudentId == leaderProfileId)
            .Select(member => member.TeamId)
            .SingleAsync();
        var member = await fixture.AddTeamMemberAsync("member@example.test", teamId);
        var notReady = await fixture.Db.Projects.SingleAsync(project => project.Id == projectId);
        notReady.Title = string.Empty;
        notReady.Description = string.Empty;
        await fixture.Db.SaveChangesAsync();

        var notLeader = await fixture.Service.SubmitAsync(member, projectId, ClientIp);
        var missing = await fixture.Service.SubmitAsync(leader, 999999, ClientIp);
        var notEditable = await fixture.Service.SubmitAsync(leader, projectId, ClientIp);

        Assert.Equal(ProjectProposalError.NotTeamLeader, notLeader.Error);
        Assert.Equal(ProjectProposalError.ProposalNotFound, missing.Error);
        Assert.Equal(ProjectProposalError.ProposalNotReady, notEditable.Error);
        Assert.Empty(await AuditsAsync(fixture.Db, "ProjectProposalSubmitted"));
    }

    [Fact]
    public async Task Create_FailedAuditSave_RollsBackProjectAndAudit()
    {
        await using var fixture = await Fixture.CreateAsync();
        var leader = await fixture.CreateStudentAsync("atomic@example.test");

        await fixture.Db.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER FailAuditInsert BEFORE INSERT ON \"AuditLogs\" " +
            "WHEN NEW.\"Action\" = 'ProjectProposalCreated' " +
            "BEGIN SELECT RAISE(ABORT, 'audit insert failed'); END;");

        await Assert.ThrowsAsync<DbUpdateException>(() => fixture.Service.CreateAsync(
            leader,
            new CreateProjectProposalDto { Title = "Atomic Draft", Description = "Atomic draft description." },
            ClientIp));

        fixture.Db.ChangeTracker.Clear();
        Assert.Empty(await fixture.Db.Projects.AsNoTracking().ToListAsync());
        Assert.Empty(await fixture.Db.AuditLogs.AsNoTracking().ToListAsync());
    }

    private static Task<List<AuditLog>> AuditsAsync(ApplicationDbContext db, string action)
        => db.AuditLogs.AsNoTracking()
            .Where(audit => audit.Action == action)
            .ToListAsync();

    private static void AssertNoSensitiveValue(AuditLog audit, params string?[] values)
    {
        var fields = new[]
        {
            audit.UserId, audit.IpAddress, audit.Action,
            audit.Description, audit.EntityName, audit.EntityId
        };

        foreach (var value in values.Where(value => !string.IsNullOrEmpty(value)))
        {
            Assert.All(fields, field => Assert.False(
                (field ?? string.Empty).Contains(value!, StringComparison.OrdinalIgnoreCase),
                "An audit field contains a sensitive value."));
        }
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly ServiceProvider _provider;

        public ApplicationDbContext Db { get; }
        public UserManager<ApplicationUser> Users { get; }
        public ProjectProposalService Service { get; }

        private Fixture(SqliteConnection connection, ServiceProvider provider, ApplicationDbContext db)
        {
            _connection = connection;
            _provider = provider;
            Db = db;
            Users = provider.GetRequiredService<UserManager<ApplicationUser>>();
            Service = new ProjectProposalService(
                new Repository<Project>(db),
                new Repository<StudentProfile>(db),
                new Repository<TeamMember>(db),
                db,
                new Repository<AuditLog>(db));
        }

        public static async Task<Fixture> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
            services.AddIdentityCore<ApplicationUser>()
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();
            var provider = services.BuildServiceProvider();
            var db = provider.GetRequiredService<ApplicationDbContext>();
            await db.Database.EnsureCreatedAsync();
            return new Fixture(connection, provider, db);
        }

        public async Task<string> CreateStudentAsync(
            string email,
            bool completeProfile = true,
            bool active = true,
            bool withTeam = true,
            bool isLeader = true)
        {
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = "Test",
                LastName = "User",
                IsActive = active
            };
            Assert.True((await Users.CreateAsync(user)).Succeeded);
            if (!completeProfile)
                return user.Id;

            var profile = new StudentProfile
            {
                UserId = user.Id,
                StudentNumber = $"S-{email}",
                Department = "Computer Science",
                AcademicYear = "2026"
            };
            Db.StudentProfiles.Add(profile);
            await Db.SaveChangesAsync();

            if (withTeam)
                await AddMembershipAsync(profile.Id, isLeader);

            return user.Id;
        }

        public async Task<string> AddTeamMemberAsync(string email, int teamId)
        {
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = "Test",
                LastName = "User",
                IsActive = true
            };
            Assert.True((await Users.CreateAsync(user)).Succeeded);
            var profile = new StudentProfile
            {
                UserId = user.Id,
                StudentNumber = $"S-{email}",
                Department = "Computer Science",
                AcademicYear = "2026"
            };
            Db.StudentProfiles.Add(profile);
            await Db.SaveChangesAsync();
            Db.TeamMembers.Add(new TeamMember { TeamId = teamId, StudentId = profile.Id });
            await Db.SaveChangesAsync();
            return user.Id;
        }

        private async Task AddMembershipAsync(int studentProfileId, bool isLeader)
        {
            var team = new Team
            {
                Name = $"Team {studentProfileId}",
                TeamCode = Guid.NewGuid().ToString("N").Substring(0, 10).ToUpperInvariant(),
                MaxMembers = 5
            };
            Db.Teams.Add(team);
            await Db.SaveChangesAsync();
            Db.TeamMembers.Add(new TeamMember
            {
                TeamId = team.Id,
                StudentId = studentProfileId,
                IsLeader = isLeader
            });
            await Db.SaveChangesAsync();
        }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await _provider.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }
}
