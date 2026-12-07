using CAPNEXAAPI.DataAccess;
using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.Models;
using CAPNEXAAPI.Repositories;
using CAPNEXAAPI.Services;
using CAPNEXAAPI.Utils;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CAPNEXAAPI.Tests;

public sealed class AdminStaffRoleServiceTests
{
    [Fact]
    public async Task UpdateRole_SupervisorToAdmin_SwapsRolesRevokesTokensAndWritesAudit()
    {
        await using var fixture = await Fixture.CreateAsync();
        var admin = await fixture.CreateAdminAsync("seed-admin@example.com", "Seed", "Admin", isSeed: true);
        var supervisor = await fixture.CreateSupervisorUserAsync("supervisor@example.com", "Sam", "Supervisor", maxProjects: 3);
        var token = fixture.AddRefreshToken(supervisor.Id);

        var result = await fixture.Service.UpdateRoleAsync(admin.Id, supervisor.Id, new UpdateStaffRoleDto { Role = CD.ADMIN_ROLE });

        Assert.True(result.Succeeded);
        Assert.Equal(CD.ADMIN_ROLE, result.Value!.Role);
        Assert.Null(result.Value.Supervisor);
        Assert.NotNull(result.Value.SupervisorId);
        Assert.True(await fixture.Users.IsInRoleAsync(supervisor, CD.ADMIN_ROLE));
        Assert.False(await fixture.Users.IsInRoleAsync(supervisor, CD.SUPERVISOR_ROLE));
        Assert.NotNull((await fixture.Db.RefreshTokens.SingleAsync(t => t.Id == token.Id)).RevokedAtUtc);
        var audit = await fixture.Db.AuditLogs.SingleAsync();
        Assert.Equal(admin.Id, audit.UserId);
        Assert.Equal(AdminAuditLogActions.UserPromotedToAdmin, audit.Action);
        Assert.Equal("ApplicationUser", audit.EntityName);
        Assert.Equal(supervisor.Id, audit.EntityId);
        Assert.Equal("Role changed from Supervisor to Admin.", audit.Description);
    }

    [Fact]
    public async Task UpdateRole_AdminToSupervisor_ExistingProfile_ReusesProfileAndWritesAudit()
    {
        await using var fixture = await Fixture.CreateAsync();
        var admin = await fixture.CreateAdminAsync("seed-admin@example.com", "Seed", "Admin", isSeed: true);
        var target = await fixture.CreateAdminAsync("target-admin@example.com", "Tara", "Target");
        fixture.Db.SupervisorProfiles.Add(new SupervisorProfile { UserId = target.Id, Department = "Old", Specialization = "OldS", ResearchInterests = "OldR", MaxProjects = 2 });
        await fixture.Db.SaveChangesAsync();
        var profileId = (await fixture.Db.SupervisorProfiles.SingleAsync()).Id;
        var token = fixture.AddRefreshToken(target.Id);

        var result = await fixture.Service.UpdateRoleAsync(admin.Id, target.Id, new UpdateStaffRoleDto { Role = CD.SUPERVISOR_ROLE });

        Assert.True(result.Succeeded);
        Assert.Equal(CD.SUPERVISOR_ROLE, result.Value!.Role);
        Assert.Equal(profileId, result.Value.SupervisorId);
        Assert.NotNull(result.Value.Supervisor);
        Assert.Equal("Old", result.Value.Supervisor!.Department);
        Assert.Equal("OldS", result.Value.Supervisor.Specialization);
        Assert.Equal("OldR", result.Value.Supervisor.ResearchInterests);
        Assert.Equal(2, result.Value.Supervisor.MaxProjects);
        Assert.Equal(0, result.Value.Supervisor.AssignedProjectsCount);
        Assert.Equal(2, result.Value.Supervisor.AvailableCapacity);

        var profile = await fixture.Db.SupervisorProfiles.SingleAsync();
        Assert.Equal(profileId, profile.Id);
        Assert.Equal("Old", profile.Department);
        Assert.Equal("OldS", profile.Specialization);
        Assert.Equal("OldR", profile.ResearchInterests);
        Assert.Equal(2, profile.MaxProjects);
        Assert.Single(await fixture.Db.SupervisorProfiles.Where(p => p.UserId == target.Id).ToListAsync());

        Assert.True(await fixture.Users.IsInRoleAsync(target, CD.SUPERVISOR_ROLE));
        Assert.False(await fixture.Users.IsInRoleAsync(target, CD.ADMIN_ROLE));
        Assert.NotNull((await fixture.Db.RefreshTokens.SingleAsync(t => t.Id == token.Id)).RevokedAtUtc);

        var audit = await fixture.Db.AuditLogs.SingleAsync();
        Assert.Equal(AdminAuditLogActions.AdminDemotedToSupervisor, audit.Action);
        Assert.Equal(admin.Id, audit.UserId);
        Assert.Equal("ApplicationUser", audit.EntityName);
        Assert.Equal(target.Id, audit.EntityId);
        Assert.Equal("Role changed from Admin to Supervisor.", audit.Description);
    }

    [Fact]
    public async Task UpdateRole_AdminToSupervisor_NoProfile_ReturnsConflictNoChanges()
    {
        await using var fixture = await Fixture.CreateAsync();
        var admin = await fixture.CreateAdminAsync("seed-admin@example.com", "Seed", "Admin", isSeed: true);
        var target = await fixture.CreateAdminAsync("target-admin@example.com", "Tara", "Target");
        var token = fixture.AddRefreshToken(target.Id);

        var result = await fixture.Service.UpdateRoleAsync(admin.Id, target.Id, new UpdateStaffRoleDto { Role = CD.SUPERVISOR_ROLE });

        Assert.False(result.Succeeded);
        Assert.Equal(AdminStaffRoleError.Conflict, result.Error);
        Assert.Equal("supervisor_profile_required", result.ErrorCode);
        Assert.True(await fixture.Users.IsInRoleAsync(target, CD.ADMIN_ROLE));
        Assert.False(await fixture.Users.IsInRoleAsync(target, CD.SUPERVISOR_ROLE));
        Assert.Empty(await fixture.Db.SupervisorProfiles.ToListAsync());
        Assert.Null((await fixture.Db.RefreshTokens.SingleAsync(t => t.Id == token.Id)).RevokedAtUtc);
        Assert.Empty(await fixture.Db.AuditLogs.ToListAsync());
    }

    [Fact]
    public async Task UpdateRole_ErrorCodes_NoOp_Inactive()
    {
        await using var fixture = await Fixture.CreateAsync();
        var admin = await fixture.CreateAdminAsync("seed-admin@example.com", "Seed", "Admin", isSeed: true);
        var supervisor = await fixture.CreateSupervisorUserAsync("supervisor@example.com", "Sam", "Supervisor", maxProjects: 1);
        var student = await fixture.CreateStudentUserAsync("student@example.com");

        Assert.Equal("invalid_role_payload", (await fixture.Service.UpdateRoleAsync(admin.Id, supervisor.Id, null)).ErrorCode);
        Assert.Equal("invalid_role", (await fixture.Service.UpdateRoleAsync(admin.Id, supervisor.Id, new UpdateStaffRoleDto { Role = "Owner" })).ErrorCode);
        Assert.Equal("user_not_found", (await fixture.Service.UpdateRoleAsync(admin.Id, "missing", new UpdateStaffRoleDto { Role = CD.ADMIN_ROLE })).ErrorCode);
        Assert.Equal("cannot_change_own_role", (await fixture.Service.UpdateRoleAsync(admin.Id, admin.Id, new UpdateStaffRoleDto { Role = CD.SUPERVISOR_ROLE })).ErrorCode);
        Assert.Equal("user_not_staff", (await fixture.Service.UpdateRoleAsync(admin.Id, student.Id, new UpdateStaffRoleDto { Role = CD.ADMIN_ROLE })).ErrorCode);

        // no-op (active) does not revoke/write audit
        var token = fixture.AddRefreshToken(supervisor.Id);
        var noop = await fixture.Service.UpdateRoleAsync(admin.Id, supervisor.Id, new UpdateStaffRoleDto { Role = CD.SUPERVISOR_ROLE });
        Assert.True(noop.Succeeded);
        Assert.Null((await fixture.Db.RefreshTokens.SingleAsync(t => t.Id == token.Id)).RevokedAtUtc);
        Assert.Empty(await fixture.Db.AuditLogs.ToListAsync());

        // no-op for Admin without profile requesting Admin is still 200
        var adminNoProfile = await fixture.CreateAdminAsync("noprof@example.com", "No", "Profile");
        var token2 = fixture.AddRefreshToken(adminNoProfile.Id);
        var noopAdmin = await fixture.Service.UpdateRoleAsync(admin.Id, adminNoProfile.Id, new UpdateStaffRoleDto { Role = CD.ADMIN_ROLE });
        Assert.True(noopAdmin.Succeeded);
        Assert.Equal(CD.ADMIN_ROLE, noopAdmin.Value!.Role);
        Assert.Null((await fixture.Db.RefreshTokens.SingleAsync(t => t.Id == token2.Id)).RevokedAtUtc);
        Assert.Empty(await fixture.Db.AuditLogs.ToListAsync());

        // inactive target
        supervisor.IsActive = false;
        await fixture.Db.SaveChangesAsync();
        var inactive = await fixture.Service.UpdateRoleAsync(admin.Id, supervisor.Id, new UpdateStaffRoleDto { Role = CD.ADMIN_ROLE });
        Assert.Equal("user_inactive", inactive.ErrorCode);
        Assert.False(supervisor.IsActive);

        // no-op on inactive target still returns 200
        var inactiveNoop = await fixture.Service.UpdateRoleAsync(admin.Id, supervisor.Id, new UpdateStaffRoleDto { Role = CD.SUPERVISOR_ROLE });
        Assert.True(inactiveNoop.Succeeded);
    }

    [Fact]
    public async Task UpdateRole_ProtectedAdmin_LastAdmin_SupervisorHasProjects()
    {
        await using var fixture = await Fixture.CreateAsync(seedAdminEmail: "seed-admin@example.com");
        var seed = await fixture.CreateAdminAsync("seed-admin@example.com", "Seed", "Admin");
        var other = await fixture.CreateAdminAsync("other@example.com", "Other", "Admin");

        var protectedResult = await fixture.Service.UpdateRoleAsync(other.Id, seed.Id, new UpdateStaffRoleDto { Role = CD.SUPERVISOR_ROLE });
        Assert.Equal("protected_admin", protectedResult.ErrorCode);

        await using var fixture2 = await Fixture.CreateAsync(seedAdminEmail: "not-the-target@example.com");
        var actorAdmin = await fixture2.CreateAdminAsync("actor-admin@example.com", "Actor", "Admin");
        var soleActiveAdmin = await fixture2.CreateAdminAsync("sole-admin@example.com", "Sole", "Admin");
        fixture2.Db.SupervisorProfiles.Add(new SupervisorProfile { UserId = soleActiveAdmin.Id, Department = "CS", MaxProjects = 1 });
        await fixture2.Db.SaveChangesAsync();
        actorAdmin.IsActive = false;
        await fixture2.Db.SaveChangesAsync();
        var lastAdmin = await fixture2.Service.UpdateRoleAsync(actorAdmin.Id, soleActiveAdmin.Id, new UpdateStaffRoleDto { Role = CD.SUPERVISOR_ROLE });
        Assert.Equal("last_admin_cannot_be_demoted", lastAdmin.ErrorCode);
        Assert.True(await fixture2.Users.IsInRoleAsync(soleActiveAdmin, CD.ADMIN_ROLE));

        var supervisor = await fixture.CreateSupervisorUserAsync("supervisor@example.com", "Sam", "Supervisor", maxProjects: 1);
        var team = new Team { Name = "T", TeamCode = "CODE1", CreatedByStudentId = null };
        fixture.Db.Teams.Add(team);
        await fixture.Db.SaveChangesAsync();
        fixture.Db.Projects.Add(new Project { TeamId = team.Id, Title = "P", Description = "D", Status = ProjectStatuses.Approved, SupervisorId = (await fixture.Db.SupervisorProfiles.SingleAsync(p => p.UserId == supervisor.Id)).Id });
        await fixture.Db.SaveChangesAsync();
        var hasProjects = await fixture.Service.UpdateRoleAsync(seed.Id, supervisor.Id, new UpdateStaffRoleDto { Role = CD.ADMIN_ROLE });
        Assert.Equal("supervisor_has_assigned_projects", hasProjects.ErrorCode);
    }

    [Fact]
    public async Task UpdateRole_CommitFailure_RollsBackChanges()
    {
        await using var fixture = await Fixture.CreateAsync();
        var admin = await fixture.CreateAdminAsync("seed-admin@example.com", "Seed", "Admin", isSeed: true);
        var target = await fixture.CreateAdminAsync("target-admin@example.com", "Tara", "Target");
        fixture.Db.SupervisorProfiles.Add(new SupervisorProfile { UserId = target.Id, Department = "CS", Specialization = "Spec", ResearchInterests = "RI", MaxProjects = 2 });
        await fixture.Db.SaveChangesAsync();
        var token = fixture.AddRefreshToken(target.Id);

        await fixture.Db.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER FailStaffRoleAuditInsert BEFORE INSERT ON \"AuditLogs\" " +
            "WHEN NEW.\"Action\" = 'AdminDemotedToSupervisor' " +
            "BEGIN SELECT RAISE(ABORT, 'audit insert failed'); END;");

        var result = await fixture.Service.UpdateRoleAsync(admin.Id, target.Id, new UpdateStaffRoleDto { Role = CD.SUPERVISOR_ROLE });

        Assert.False(result.Succeeded);
        Assert.Equal(AdminStaffRoleError.OperationFailed, result.Error);
        Assert.Equal("staff_role_update_failed", result.ErrorCode);

        fixture.Db.ChangeTracker.Clear();
        Assert.True(await fixture.Db.UserRoles.AsNoTracking()
            .Join(fixture.Db.Roles.AsNoTracking(), ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, r.Name })
            .AnyAsync(x => x.UserId == target.Id && x.Name == CD.ADMIN_ROLE));
        Assert.False(await fixture.Db.UserRoles.AsNoTracking()
            .Join(fixture.Db.Roles.AsNoTracking(), ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, r.Name })
            .AnyAsync(x => x.UserId == target.Id && x.Name == CD.SUPERVISOR_ROLE));
        var profile = await fixture.Db.SupervisorProfiles.AsNoTracking().SingleAsync(p => p.UserId == target.Id);
        Assert.Equal("CS", profile.Department);
        Assert.Equal(2, profile.MaxProjects);
        var storedToken = await fixture.Db.RefreshTokens.AsNoTracking().SingleAsync(t => t.Id == token.Id);
        Assert.Null(storedToken.RevokedAtUtc);
        Assert.Empty(await fixture.Db.AuditLogs.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task GetAdmins_InvalidPagination_ReturnsInvalidPagination()
    {
        await using var fixture = await Fixture.CreateAsync();
        var admin = await fixture.CreateAdminAsync("seed-admin@example.com", "Seed", "Admin", isSeed: true);

        var result = await fixture.Service.GetAdminsAsync(admin.Id, new AdminStaffAdminsQueryDto { Page = 0, PageSize = 20 });

        Assert.False(result.Succeeded);
        Assert.Equal(AdminStaffRoleError.InvalidRequest, result.Error);
        Assert.Equal("invalid_pagination", result.ErrorCode);
    }

    [Fact]
    public async Task GetAdmins_And_CrossListConsistency()
    {
        await using var fixture = await Fixture.CreateAsync();
        var admin = await fixture.CreateAdminAsync("seed-admin@example.com", "Seed", "Admin", isSeed: true);
        var target = await fixture.CreateAdminAsync("target-admin@example.com", "Tara", "Target");
        fixture.Db.SupervisorProfiles.Add(new SupervisorProfile { UserId = target.Id, Department = "CS", MaxProjects = 2 });
        await fixture.Db.SaveChangesAsync();

        var adminsBefore = await fixture.Service.GetAdminsAsync(admin.Id, new AdminStaffAdminsQueryDto { Search = "target" });
        var beforeItem = Assert.Single(adminsBefore.Value!.Items);
        Assert.Equal(target.Id, beforeItem.UserId);
        Assert.False(beforeItem.IsSeedAdmin);
        Assert.False(beforeItem.IsCurrentUser);
        Assert.True(beforeItem.HasSupervisorProfile);
        Assert.Equal(1, adminsBefore.Value.Page);
        Assert.Equal(20, adminsBefore.Value.PageSize);
        Assert.Equal(1, adminsBefore.Value.TotalCount);

        var selfList = await fixture.Service.GetAdminsAsync(admin.Id, new AdminStaffAdminsQueryDto { Search = "seed-admin" });
        var self = Assert.Single(selfList.Value!.Items);
        Assert.True(self.IsSeedAdmin);
        Assert.True(self.IsCurrentUser);

        var demote = await fixture.Service.UpdateRoleAsync(admin.Id, target.Id, new UpdateStaffRoleDto { Role = CD.SUPERVISOR_ROLE });
        Assert.True(demote.Succeeded);

        var adminsAfter = await fixture.Service.GetAdminsAsync(admin.Id, new AdminStaffAdminsQueryDto { Search = "target" });
        Assert.Empty(adminsAfter.Value!.Items);
        var supervisors = await fixture.SupervisorService.GetSupervisorsAsync(new AdminSupervisorQueryDto { Search = "target" });
        Assert.Single(supervisors.Value!.Items);

        var promote = await fixture.Service.UpdateRoleAsync(admin.Id, target.Id, new UpdateStaffRoleDto { Role = CD.ADMIN_ROLE });
        Assert.True(promote.Succeeded);
        var adminsAfterPromote = await fixture.Service.GetAdminsAsync(admin.Id, new AdminStaffAdminsQueryDto { Search = "target" });
        Assert.Single(adminsAfterPromote.Value!.Items);
        var supervisorsAfterPromote = await fixture.SupervisorService.GetSupervisorsAsync(new AdminSupervisorQueryDto { Search = "target" });
        Assert.Empty(supervisorsAfterPromote.Value!.Items);
    }

    [Fact]
    public async Task NewActions_AreFilterableInAuditLogService()
    {
        await using var fixture = await Fixture.CreateAsync();
        var admin = await fixture.CreateAdminAsync("seed-admin@example.com", "Seed", "Admin", isSeed: true);
        var supervisor = await fixture.CreateSupervisorUserAsync("supervisor@example.com", "Sam", "Supervisor", maxProjects: 3);
        var result = await fixture.Service.UpdateRoleAsync(admin.Id, supervisor.Id, new UpdateStaffRoleDto { Role = CD.ADMIN_ROLE });
        Assert.True(result.Succeeded);

        var logs = await fixture.AuditLogService.GetLogsAsync(new AdminAuditLogQueryDto { Action = AdminAuditLogActions.UserPromotedToAdmin });
        Assert.True(logs.Succeeded);
        var item = Assert.Single(logs.Value!.Items);
        Assert.Equal(admin.Id, item.UserId);
        Assert.Equal("ApplicationUser", item.EntityType);
        Assert.Equal(supervisor.Id, item.EntityId);
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly ServiceProvider _provider;
        public ApplicationDbContext Db { get; }
        public UserManager<ApplicationUser> Users { get; }
        public RoleManager<IdentityRole> Roles { get; }
        public AdminStaffRoleService Service { get; }
        public AdminSupervisorService SupervisorService { get; }
        public AdminAuditLogService AuditLogService { get; }

        private Fixture(SqliteConnection connection, ServiceProvider provider, ApplicationDbContext db, IConfiguration config)
        {
            _connection = connection;
            _provider = provider;
            Db = db;
            Users = provider.GetRequiredService<UserManager<ApplicationUser>>();
            Roles = provider.GetRequiredService<RoleManager<IdentityRole>>();
            Service = new AdminStaffRoleService(
                Users,
                new Repository<ApplicationUser>(db),
                new Repository<IdentityUserRole<string>>(db),
                new Repository<IdentityRole>(db),
                new Repository<SupervisorProfile>(db),
                new Repository<Project>(db),
                new Repository<RefreshToken>(db),
                new Repository<AuditLog>(db),
                db,
                config);
            SupervisorService = new AdminSupervisorService(
                new Repository<SupervisorProfile>(db),
                new Repository<Project>(db),
                new Repository<AuditLog>(db),
                new Repository<IdentityUserRole<string>>(db),
                new Repository<IdentityRole>(db));
            AuditLogService = new AdminAuditLogService(new Repository<AuditLog>(db), new Repository<ApplicationUser>(db));
        }

        public static async Task<Fixture> CreateAsync(string seedAdminEmail = "seed-admin@example.com")
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
            services.AddIdentityCore<ApplicationUser>(o => o.User.RequireUniqueEmail = true)
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();
            var provider = services.BuildServiceProvider();
            var db = provider.GetRequiredService<ApplicationDbContext>();
            await db.Database.EnsureCreatedAsync();
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["SeedAdmin:Email"] = seedAdminEmail }).Build();
            var fixture = new Fixture(connection, provider, db, config);
            await fixture.EnsureRoleAsync(CD.ADMIN_ROLE);
            await fixture.EnsureRoleAsync(CD.SUPERVISOR_ROLE);
            await fixture.EnsureRoleAsync(CD.STUDENT_ROLE);
            return fixture;
        }

        public async Task<ApplicationUser> CreateAdminAsync(string email, string firstName, string lastName, bool isSeed = false)
        {
            await EnsureRoleAsync(CD.ADMIN_ROLE);
            var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FirstName = firstName, LastName = lastName, IsActive = true };
            Assert.True((await Users.CreateAsync(user)).Succeeded);
            Assert.True((await Users.AddToRoleAsync(user, CD.ADMIN_ROLE)).Succeeded);
            return user;
        }

        public async Task<ApplicationUser> CreateSupervisorUserAsync(string email, string firstName, string lastName, int maxProjects, bool isActive = true)
        {
            await EnsureRoleAsync(CD.SUPERVISOR_ROLE);
            var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FirstName = firstName, LastName = lastName, IsActive = isActive };
            Assert.True((await Users.CreateAsync(user)).Succeeded);
            Assert.True((await Users.AddToRoleAsync(user, CD.SUPERVISOR_ROLE)).Succeeded);
            Db.SupervisorProfiles.Add(new SupervisorProfile { UserId = user.Id, Department = "CS", Specialization = "Spec", ResearchInterests = "RI", MaxProjects = maxProjects });
            await Db.SaveChangesAsync();
            return user;
        }

        public async Task<ApplicationUser> CreateStudentUserAsync(string email)
        {
            await EnsureRoleAsync(CD.STUDENT_ROLE);
            var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FirstName = "Stu", LastName = "Dent", IsActive = true };
            Assert.True((await Users.CreateAsync(user)).Succeeded);
            Assert.True((await Users.AddToRoleAsync(user, CD.STUDENT_ROLE)).Succeeded);
            return user;
        }

        public RefreshToken AddRefreshToken(string userId)
        {
            var token = new RefreshToken { UserId = userId, TokenHash = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"), ExpiresAtUtc = DateTime.UtcNow.AddDays(7) };
            Db.RefreshTokens.Add(token);
            Db.SaveChanges();
            return token;
        }

        public async Task EnsureRoleAsync(string roleName)
        {
            if (!await Roles.RoleExistsAsync(roleName))
                Assert.True((await Roles.CreateAsync(new IdentityRole(roleName))).Succeeded);
        }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await _provider.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }
}
