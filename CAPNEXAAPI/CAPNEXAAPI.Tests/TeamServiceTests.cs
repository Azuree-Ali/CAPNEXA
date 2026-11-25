using CAPNEXAAPI.DataAccess;
using CAPNEXAAPI.Models;
using CAPNEXAAPI.Repositories;
using CAPNEXAAPI.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CAPNEXAAPI.Tests;

public sealed class TeamServiceTests
{
    private const string ClientIp = "10.0.0.8";

    [Fact]
    public async Task Create_AddsCreatorAsLeaderAndSetsFiveMemberLimit()
    {
        await using var fixture = await Fixture.CreateAsync();
        var userId = await fixture.CreateStudentAsync("1");

        var result = await fixture.Service.CreateAsync(userId, "Team One", ClientIp);

        Assert.True(result.Succeeded);
        Assert.Equal(5, result.Value!.MaxMembers);
        Assert.Equal(1, result.Value.MemberCount);
        Assert.True(result.Value.Members.Single().IsLeader);
    }

    [Fact]
    public async Task Join_RejectsSixthMemberAndSecondTeamMembership()
    {
        await using var fixture = await Fixture.CreateAsync();
        var owner = await fixture.CreateStudentAsync("1");
        var team = await fixture.Service.CreateAsync(owner, "Team One", ClientIp);

        for (var i = 2; i <= 5; i++)
        {
            var userId = await fixture.CreateStudentAsync(i.ToString());
            var joined = await fixture.Service.JoinAsync(userId, team.Value!.TeamCode, ClientIp);
            Assert.True(joined.Succeeded);
        }

        var sixth = await fixture.CreateStudentAsync("6");
        var fullResult = await fixture.Service.JoinAsync(sixth, team.Value!.TeamCode, ClientIp);
        var alreadyMemberResult = await fixture.Service.JoinAsync(owner, team.Value.TeamCode, ClientIp);

        Assert.Equal(TeamError.TeamFull, fullResult.Error);
        Assert.Equal(TeamError.StudentAlreadyInTeam, alreadyMemberResult.Error);
        Assert.Equal(4, (await fixture.Db.AuditLogs.AsNoTracking().ToListAsync())
            .Count(audit => audit.Action == "TeamJoined"));
    }

    [Fact]
    public async Task Create_WritesAuditWithGeneratedTeamIdAndLeader()
    {
        await using var fixture = await Fixture.CreateAsync();
        var userId = await fixture.CreateStudentAsync(
            "audit-leader", firstName: "Qamar", lastName: "Zavad");

        var result = await fixture.Service.CreateAsync(
            userId, "SecretTeamNameXYZ", ClientIp);

        Assert.True(result.Succeeded);
        var teamId = result.Value!.TeamId;
        Assert.True(teamId > 0);
        Assert.True(await fixture.Db.Teams.AsNoTracking().AnyAsync(team => team.Id == teamId));
        var profileId = await fixture.Db.StudentProfiles.AsNoTracking()
            .Where(profile => profile.UserId == userId)
            .Select(profile => profile.Id)
            .SingleAsync();
        Assert.True(await fixture.Db.TeamMembers.AsNoTracking().AnyAsync(member =>
            member.TeamId == teamId && member.StudentId == profileId && member.IsLeader));

        var audit = Assert.Single(await fixture.Db.AuditLogs.AsNoTracking().ToListAsync());
        Assert.Equal("TeamCreated", audit.Action);
        Assert.Equal("Team", audit.EntityName);
        Assert.Equal(teamId.ToString(), audit.EntityId);
        Assert.Equal(userId, audit.UserId);
        Assert.Equal(ClientIp, audit.IpAddress);
        Assert.Equal("Team created.", audit.Description);
        Assert.InRange(audit.CreatedAt, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(1));
        AssertNoSensitiveValue(
            audit, "SecretTeamNameXYZ", result.Value.TeamCode, "Qamar", "Zavad",
            $"studentaudit-leader@example.com");
    }

    [Fact]
    public async Task Join_WritesAuditWithTeamIdAndExcludesTeamSecrets()
    {
        await using var fixture = await Fixture.CreateAsync();
        var leader = await fixture.CreateStudentAsync("join-leader");
        var team = await fixture.Service.CreateAsync(leader, "PrivateTeamNameABC", ClientIp);
        var joiner = await fixture.CreateStudentAsync("joiner", firstName: "Nadir", lastName: "Qureshi");

        var result = await fixture.Service.JoinAsync(joiner, team.Value!.TeamCode, ClientIp);

        Assert.True(result.Succeeded);
        var audit = Assert.Single(await fixture.Db.AuditLogs.AsNoTracking()
            .Where(item => item.Action == "TeamJoined")
            .ToListAsync());
        Assert.Equal("TeamJoined", audit.Action);
        Assert.Equal("Team", audit.EntityName);
        Assert.Equal(team.Value.TeamId.ToString(), audit.EntityId);
        Assert.Equal(joiner, audit.UserId);
        Assert.Equal(ClientIp, audit.IpAddress);
        Assert.Equal("Team joined.", audit.Description);
        Assert.InRange(audit.CreatedAt, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(1));
        AssertNoSensitiveValue(
            audit, "PrivateTeamNameABC", team.Value.TeamCode, "Nadir", "Qureshi",
            "studentjoiner@example.com");
    }

    [Fact]
    public async Task Leave_WritesAuditWithTeamIdAndDeletesMembership()
    {
        await using var fixture = await Fixture.CreateAsync();
        var leader = await fixture.CreateStudentAsync("leave-leader");
        var team = await fixture.Service.CreateAsync(leader, "Leave Team", ClientIp);
        var member = await fixture.CreateStudentAsync("leave-member");
        await fixture.Service.JoinAsync(member, team.Value!.TeamCode, ClientIp);
        var profileId = await fixture.Db.StudentProfiles.AsNoTracking()
            .Where(profile => profile.UserId == member)
            .Select(profile => profile.Id)
            .SingleAsync();

        var result = await fixture.Service.LeaveAsync(member, ClientIp);

        Assert.True(result.Succeeded);
        Assert.False(await fixture.Db.TeamMembers.AsNoTracking()
            .AnyAsync(item => item.TeamId == team.Value.TeamId && item.StudentId == profileId));
        var audit = Assert.Single(await fixture.Db.AuditLogs.AsNoTracking()
            .Where(item => item.Action == "TeamLeft")
            .ToListAsync());
        Assert.Equal("TeamLeft", audit.Action);
        Assert.Equal("Team", audit.EntityName);
        Assert.Equal(team.Value.TeamId.ToString(), audit.EntityId);
        Assert.Equal(member, audit.UserId);
        Assert.Equal(ClientIp, audit.IpAddress);
        Assert.Equal("Team left.", audit.Description);
        Assert.InRange(audit.CreatedAt, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(1));
    }

    [Fact]
    public async Task CreateAndJoin_RejectDisabledStudentWithoutAudit()
    {
        await using var fixture = await Fixture.CreateAsync();
        var leader = await fixture.CreateStudentAsync("enabled-leader");
        var team = await fixture.Service.CreateAsync(leader, "Enabled Team", ClientIp);
        var disabled = await fixture.CreateStudentAsync("disabled", active: false);

        var created = await fixture.Service.CreateAsync(disabled, "Disabled Team", ClientIp);
        var joined = await fixture.Service.JoinAsync(disabled, team.Value!.TeamCode, ClientIp);

        Assert.Equal(TeamError.AccountDisabled, created.Error);
        Assert.Equal(TeamError.AccountDisabled, joined.Error);
        Assert.Empty(await fixture.Db.AuditLogs.AsNoTracking()
            .Where(audit => audit.UserId == disabled)
            .ToListAsync());
    }

    [Fact]
    public async Task Leave_RejectsLeaderAndNonMembersWithoutAudit()
    {
        await using var fixture = await Fixture.CreateAsync();
        var leader = await fixture.CreateStudentAsync("leave-leader-fail");
        await fixture.Service.CreateAsync(leader, "Leader Team", ClientIp);
        var nonMember = await fixture.CreateStudentAsync("non-member");

        var leaderLeave = await fixture.Service.LeaveAsync(leader, ClientIp);
        var nonMemberLeave = await fixture.Service.LeaveAsync(nonMember, ClientIp);

        Assert.Equal(TeamError.NotTeamLeader, leaderLeave.Error);
        Assert.Equal(TeamError.TeamNotFound, nonMemberLeave.Error);
        Assert.Empty(await fixture.Db.AuditLogs.AsNoTracking()
            .Where(audit => audit.Action == "TeamLeft")
            .ToListAsync());
    }

    [Fact]
    public async Task Create_FailedAuditSave_RollsBackTeamLeaderAndAudit()
    {
        await using var fixture = await Fixture.CreateAsync();
        var userId = await fixture.CreateStudentAsync("atomic-team");

        await fixture.Db.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER FailAuditInsert BEFORE INSERT ON \"AuditLogs\" " +
            "WHEN NEW.\"Action\" = 'TeamCreated' " +
            "BEGIN SELECT RAISE(ABORT, 'audit insert failed'); END;");

        await Assert.ThrowsAsync<DbUpdateException>(() => fixture.Service.CreateAsync(
            userId, "Atomic Team", ClientIp));

        fixture.Db.ChangeTracker.Clear();
        Assert.Empty(await fixture.Db.Teams.AsNoTracking().ToListAsync());
        Assert.Empty(await fixture.Db.TeamMembers.AsNoTracking().ToListAsync());
        Assert.Empty(await fixture.Db.AuditLogs.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task Create_RequiresCompletedAcademicProfile()
    {
        await using var fixture = await Fixture.CreateAsync();
        var userId = await fixture.CreateStudentAsync("1", completeProfile: false);

        var result = await fixture.Service.CreateAsync(userId, "Team One", ClientIp);

        Assert.Equal(TeamError.ProfileRequired, result.Error);
        Assert.Empty(await fixture.Db.AuditLogs.AsNoTracking().ToListAsync());
    }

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
        public TeamService Service { get; }

        private Fixture(SqliteConnection connection, ServiceProvider provider, ApplicationDbContext db)
        {
            _connection = connection;
            _provider = provider;
            Db = db;
            Service = new TeamService(
                new Repository<Team>(db),
                new Repository<TeamMember>(db),
                new Repository<StudentProfile>(db),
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
            string suffix,
            bool completeProfile = true,
            bool active = true,
            string? firstName = null,
            string? lastName = null)
        {
            var user = new ApplicationUser
            {
                UserName = $"student{suffix}@example.com",
                Email = $"student{suffix}@example.com",
                EmailConfirmed = true,
                FirstName = firstName ?? "Test",
                LastName = lastName ?? $"Student{suffix}",
                IsActive = active
            };
            var users = _provider.GetRequiredService<UserManager<ApplicationUser>>();
            Assert.True((await users.CreateAsync(user)).Succeeded);

            if (completeProfile)
            {
                Db.StudentProfiles.Add(new StudentProfile
                {
                    UserId = user.Id,
                    StudentNumber = $"S{suffix}",
                    Department = "Computer Science",
                    AcademicYear = "Year 3"
                });
                await Db.SaveChangesAsync();
            }

            return user.Id;
        }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await _provider.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }
}
