using System.Net.Mail;
using System.Net;
using System.Text.RegularExpressions;
using CAPNEXAAPI.DataAccess;
using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.Models;
using CAPNEXAAPI.Repositories;
using CAPNEXAAPI.Services;
using CAPNEXAAPI.Utils;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace CAPNEXAAPI.Tests;

public sealed class StudentProfileServiceTests
{
    private const string ClientIp = "10.1.2.3";

    [Fact]
    public async Task GetOwnProfile_MapsUserAndAcademicInformation()
    {
        await using var fixture = await Fixture.CreateAsync();
        var user = await fixture.CreateStudentAsync();
        fixture.Db.StudentProfiles.Add(new StudentProfile { UserId = user.Id, StudentNumber = "S42", Department = "CS", AcademicYear = "2026", Level = "3" });
        await fixture.Db.SaveChangesAsync();

        var result = await fixture.Service.GetOwnProfileAsync(user.Id);

        Assert.True(result.Succeeded);
        Assert.Equal("S42", result.Value!.StudentNumber);
        Assert.Equal("CS", result.Value.Department);
        Assert.True(result.Value.AcademicProfileComplete);
    }

    [Fact]
    public async Task GetOwnProfile_RejectsInactiveUser()
    {
        await using var fixture = await Fixture.CreateAsync();
        var user = await fixture.CreateStudentAsync(active: false);

        var result = await fixture.Service.GetOwnProfileAsync(user.Id);

        Assert.Equal(ProfileOperationError.Forbidden, result.Error);
        Assert.Equal("account_disabled", result.ErrorCode);
    }

    [Fact]
    public async Task GetOwnProfile_ExternalAccountWithoutAcademicProfileIsIncomplete()
    {
        await using var fixture = await Fixture.CreateAsync();
        var user = await fixture.CreateStudentAsync(withPassword: false, confirmed: true);

        var result = await fixture.Service.GetOwnProfileAsync(user.Id);

        Assert.True(result.Succeeded);
        Assert.False(result.Value!.AcademicProfileComplete);
        Assert.Null(result.Value.StudentNumber);
        Assert.Null(result.Value.Department);
        Assert.Null(result.Value.AcademicYear);
    }

    [Fact]
    public async Task UpdateOwnProfile_ChangesNamesAndLeavesIdentityPhoneUnchanged()
    {
        await using var fixture = await Fixture.CreateAsync();
        var user = await fixture.CreateStudentAsync();
        user.PhoneNumber = "+201111111111";
        user.PhoneNumberConfirmed = true;
        await fixture.Users.UpdateAsync(user);
        fixture.Db.StudentProfiles.Add(new StudentProfile { UserId = user.Id, StudentNumber = "LOCKED", Department = "CS", AcademicYear = "2026" });
        await fixture.Db.SaveChangesAsync();

        var result = await fixture.Service.UpdateOwnProfileAsync(user.Id,
            new UpdateStudentProfileDto { FirstName = " New ", LastName = " Name " }, ClientIp);

        var saved = await fixture.Users.FindByIdAsync(user.Id);
        var academic = await fixture.Db.StudentProfiles.SingleAsync(item => item.UserId == user.Id);
        Assert.True(result.Succeeded);
        Assert.Equal("New", saved!.FirstName);
        Assert.Equal("+201111111111", saved.PhoneNumber);
        Assert.True(saved.PhoneNumberConfirmed);
        Assert.Equal("LOCKED", academic.StudentNumber);
        Assert.Equal("CS", academic.Department);

        var audit = await SingleAuditAsync(fixture.Db);
        Assert.Equal("StudentProfileUpdated", audit.Action);
        Assert.Equal("ApplicationUser", audit.EntityName);
        Assert.Equal(user.Id, audit.EntityId);
        Assert.Equal(user.Id, audit.UserId);
        Assert.Equal(ClientIp, audit.IpAddress);
        Assert.Equal("Student profile updated.", audit.Description);
        AssertNoSensitiveValue(audit, "New", "Name", "Test");
    }

    [Fact]
    public async Task UpdateOwnProfile_UnchangedNamesDoesNotAudit()
    {
        await using var fixture = await Fixture.CreateAsync();
        var user = await fixture.CreateStudentAsync();

        var result = await fixture.Service.UpdateOwnProfileAsync(user.Id,
            new UpdateStudentProfileDto { FirstName = " Test ", LastName = " Student " }, ClientIp);

        Assert.True(result.Succeeded);
        Assert.Empty(await fixture.Db.AuditLogs.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task UpdateOwnProfile_FailedAuditSave_RollsBackNameChange()
    {
        await using var fixture = await Fixture.CreateAsync();
        var user = await fixture.CreateStudentAsync();
        await FailAuditInsertAsync(fixture.Db, "StudentProfileUpdated");

        await Assert.ThrowsAsync<DbUpdateException>(() => fixture.Service.UpdateOwnProfileAsync(
            user.Id,
            new UpdateStudentProfileDto { FirstName = "Atomic", LastName = "Change" },
            ClientIp));

        fixture.Db.ChangeTracker.Clear();
        var stored = await fixture.Users.FindByIdAsync(user.Id);
        Assert.Equal("Test", stored!.FirstName);
        Assert.Equal("Student", stored.LastName);
        Assert.Empty(await fixture.Db.AuditLogs.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task CompleteOwnProfile_RejectsMissingRequiredAcademicFields()
    {
        await using var fixture = await Fixture.CreateAsync();
        var user = await fixture.CreateStudentAsync();

        var result = await fixture.Service.CompleteOwnProfileAsync(user.Id,
            new CompleteStudentProfileDto { StudentNumber = " ", Department = "CS", AcademicYear = "2026" }, ClientIp);

        Assert.Equal(ProfileOperationError.InvalidRequest, result.Error);
        Assert.Equal("required_academic_fields_missing", result.ErrorCode);
        Assert.Empty(await fixture.Db.StudentProfiles.AsNoTracking().ToListAsync());
        Assert.Empty(await fixture.Db.AuditLogs.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task CompleteOwnProfile_AllowsOneCompletionAndRejectsDuplicateStudentNumber()
    {
        await using var fixture = await Fixture.CreateAsync();
        var first = await fixture.CreateStudentAsync();
        var second = await fixture.CreateStudentAsync("second@example.com");
        var request = new CompleteStudentProfileDto { StudentNumber = " S100 ", Department = " CS ", AcademicYear = " 2026/27 ", Level = " L3 " };

        var completed = await fixture.Service.CompleteOwnProfileAsync(first.Id, request, ClientIp);
        var repeated = await fixture.Service.CompleteOwnProfileAsync(first.Id, request, ClientIp);
        var duplicate = await fixture.Service.CompleteOwnProfileAsync(second.Id,
            new CompleteStudentProfileDto { StudentNumber = "S100", Department = "Math", AcademicYear = "2026" }, ClientIp);

        Assert.True(completed.Succeeded);
        Assert.Equal("S100", completed.Value!.StudentNumber);
        Assert.Equal(ProfileOperationError.Conflict, repeated.Error);
        Assert.Equal("academic_profile_already_completed", repeated.ErrorCode);
        Assert.Equal(ProfileOperationError.Conflict, duplicate.Error);
        Assert.Equal("student_number_already_in_use", duplicate.ErrorCode);

        var profile = await fixture.Db.StudentProfiles.AsNoTracking()
            .SingleAsync(item => item.UserId == first.Id);
        Assert.Empty(await fixture.Db.StudentProfiles.AsNoTracking()
            .Where(item => item.UserId == second.Id).ToListAsync());

        var audit = await SingleAuditAsync(fixture.Db);
        Assert.Equal("AcademicProfileCompleted", audit.Action);
        Assert.Equal("StudentProfile", audit.EntityName);
        Assert.Equal(profile.Id.ToString(), audit.EntityId);
        Assert.Equal(first.Id, audit.UserId);
        Assert.Equal(ClientIp, audit.IpAddress);
        Assert.Equal("Academic profile completed.", audit.Description);
        AssertNoSensitiveValue(audit, "S100", "CS", "2026/27", "L3");
    }

    [Fact]
    public async Task CompleteOwnProfile_FailedAuditSave_RollsBackProfileCreation()
    {
        await using var fixture = await Fixture.CreateAsync();
        var user = await fixture.CreateStudentAsync();
        await FailAuditInsertAsync(fixture.Db, "AcademicProfileCompleted");

        await Assert.ThrowsAsync<DbUpdateException>(() => fixture.Service.CompleteOwnProfileAsync(
            user.Id,
            new CompleteStudentProfileDto
            {
                StudentNumber = "S99", Department = "CS", AcademicYear = "2026"
            },
            ClientIp));

        Assert.Empty(await fixture.Db.StudentProfiles.AsNoTracking().ToListAsync());
        Assert.Empty(await fixture.Db.AuditLogs.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task ChangePassword_ChangesLocalPasswordAndRevokesRefreshTokens()
    {
        await using var fixture = await Fixture.CreateAsync();
        var user = await fixture.CreateStudentAsync();

        var result = await fixture.Service.ChangeOwnPasswordAsync(user.Id,
            new ChangeStudentPasswordDto { CurrentPassword = "CurrentPass1!", NewPassword = "NewPass2!", ConfirmPassword = "NewPass2!" }, ClientIp);

        Assert.True(result.Succeeded);
        Assert.True((await fixture.Users.CheckPasswordAsync(user, "NewPass2!")));
        Assert.Equal(user.Id, fixture.RefreshTokens.RevokedUserId);

        var audit = await SingleAuditAsync(fixture.Db);
        Assert.Equal("PasswordChanged", audit.Action);
        Assert.Equal("ApplicationUser", audit.EntityName);
        Assert.Equal(user.Id, audit.EntityId);
        Assert.Equal(user.Id, audit.UserId);
        Assert.Equal(ClientIp, audit.IpAddress);
        Assert.Equal("Password changed successfully.", audit.Description);
        AssertNoSensitiveValue(audit, "CurrentPass1!", "NewPass2!");
    }

    [Fact]
    public async Task ChangePassword_RejectsWrongCurrentPasswordWithoutRevokingTokens()
    {
        await using var fixture = await Fixture.CreateAsync();
        var user = await fixture.CreateStudentAsync();

        var result = await fixture.Service.ChangeOwnPasswordAsync(user.Id,
            new ChangeStudentPasswordDto { CurrentPassword = "WrongPass1!", NewPassword = "NewPass2!", ConfirmPassword = "NewPass2!" }, ClientIp);

        Assert.Equal(ProfileOperationError.InvalidRequest, result.Error);
        Assert.Equal("current_password_incorrect", result.ErrorCode);
        Assert.Null(fixture.RefreshTokens.RevokedUserId);
        Assert.True(await fixture.Users.CheckPasswordAsync(user, "CurrentPass1!"));
        Assert.Empty(await fixture.Db.AuditLogs.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task ChangePassword_RejectsMissingCurrentPasswordWithoutAudit()
    {
        await using var fixture = await Fixture.CreateAsync();
        var user = await fixture.CreateStudentAsync();

        var result = await fixture.Service.ChangeOwnPasswordAsync(user.Id,
            new ChangeStudentPasswordDto { CurrentPassword = " ", NewPassword = "NewPass2!", ConfirmPassword = "NewPass2!" }, ClientIp);

        Assert.Equal(ProfileOperationError.InvalidRequest, result.Error);
        Assert.Equal("current_password_required", result.ErrorCode);
        Assert.True(await fixture.Users.CheckPasswordAsync(user, "CurrentPass1!"));
        Assert.Null(fixture.RefreshTokens.RevokedUserId);
        Assert.Empty(await fixture.Db.AuditLogs.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task ChangePassword_RejectsPolicyFailureWithoutAudit()
    {
        await using var fixture = await Fixture.CreateAsync();
        var user = await fixture.CreateStudentAsync();

        var result = await fixture.Service.ChangeOwnPasswordAsync(user.Id,
            new ChangeStudentPasswordDto { CurrentPassword = "CurrentPass1!", NewPassword = "weak", ConfirmPassword = "weak" }, ClientIp);

        Assert.Equal(ProfileOperationError.InvalidRequest, result.Error);
        Assert.Equal("password_policy_failed", result.ErrorCode);
        Assert.True(await fixture.Users.CheckPasswordAsync(user, "CurrentPass1!"));
        Assert.Null(fixture.RefreshTokens.RevokedUserId);
        Assert.Empty(await fixture.Db.AuditLogs.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task ChangePassword_FailedAuditSave_RollsBackPasswordChangeAndTokenRevocation()
    {
        await using var fixture = await Fixture.CreateAsync();
        var user = await fixture.CreateStudentAsync();
        await fixture.RefreshTokens.IssueAsync(user.Id);
        await FailAuditInsertAsync(fixture.Db, "PasswordChanged");

        await Assert.ThrowsAsync<DbUpdateException>(() => fixture.Service.ChangeOwnPasswordAsync(
            user.Id,
            new ChangeStudentPasswordDto
            {
                CurrentPassword = "CurrentPass1!", NewPassword = "NewPass2!", ConfirmPassword = "NewPass2!"
            },
            ClientIp));

        fixture.Db.ChangeTracker.Clear();
        var stored = await fixture.Users.FindByIdAsync(user.Id);
        Assert.True(await fixture.Users.CheckPasswordAsync(stored!, "CurrentPass1!"));
        Assert.False(await fixture.Users.CheckPasswordAsync(stored!, "NewPass2!"));
        var token = await fixture.Db.RefreshTokens.AsNoTracking().SingleAsync(item => item.UserId == user.Id);
        Assert.Null(token.RevokedAtUtc);
        Assert.Empty(await fixture.Db.AuditLogs.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task ChangePassword_AllowsConfirmedExternalAccountToAddLocalPassword()
    {
        await using var fixture = await Fixture.CreateAsync();
        var user = await fixture.CreateStudentAsync(withPassword: false, confirmed: true);

        var result = await fixture.Service.ChangeOwnPasswordAsync(user.Id,
            new ChangeStudentPasswordDto { NewPassword = "NewPass2!", ConfirmPassword = "NewPass2!" }, ClientIp);

        Assert.True(result.Succeeded);
        Assert.True(await fixture.Users.CheckPasswordAsync(user, "NewPass2!"));
        Assert.Equal(user.Id, fixture.RefreshTokens.RevokedUserId);
    }

    [Fact]
    public async Task ChangePassword_RequiresConfirmedEmailForExternalAccount()
    {
        await using var fixture = await Fixture.CreateAsync();
        var user = await fixture.CreateStudentAsync(withPassword: false, confirmed: false);

        var result = await fixture.Service.ChangeOwnPasswordAsync(user.Id,
            new ChangeStudentPasswordDto { NewPassword = "NewPass2!", ConfirmPassword = "NewPass2!" }, ClientIp);

        Assert.Equal(ProfileOperationError.Forbidden, result.Error);
        Assert.Equal("email_not_confirmed", result.ErrorCode);
        Assert.Null(fixture.RefreshTokens.RevokedUserId);
    }

    [Fact]
    public async Task EmailChange_SendsConfirmationAndChangesAddressOnlyAfterTokenConfirmation()
    {
        await using var fixture = await Fixture.CreateAsync();
        var user = await fixture.CreateStudentAsync();

        var requested = await fixture.Service.RequestEmailChangeAsync(user.Id, "new@example.com", ClientIp);
        Assert.True(requested.Succeeded);
        Assert.Equal("student@example.com", (await fixture.Users.FindByIdAsync(user.Id))!.Email);
        Assert.Equal("new@example.com", fixture.Email.LastRecipient);

        var url = WebUtility.HtmlDecode(Regex.Match(fixture.Email.LastBody!, "href=\"([^\"]+)\"").Groups[1].Value);
        var query = QueryHelpers.ParseQuery(new Uri(url).Query);
        var token = query["token"].ToString();
        var confirmed = await fixture.Service.ConfirmEmailChangeAsync(
            query["userId"]!, query["newEmail"]!, token, ClientIp);

        Assert.True(confirmed.Succeeded);
        var updated = await fixture.Users.FindByIdAsync(user.Id);
        Assert.Equal("new@example.com", updated!.Email);
        Assert.Equal("new@example.com", updated.UserName);
        Assert.True(updated.EmailConfirmed);

        var audits = await fixture.Db.AuditLogs.AsNoTracking().ToListAsync();
        Assert.Equal(2, audits.Count);
        Assert.All(audits, audit =>
        {
            Assert.Equal(user.Id, audit.UserId);
            Assert.Equal("ApplicationUser", audit.EntityName);
            Assert.Equal(user.Id, audit.EntityId);
            Assert.Equal(ClientIp, audit.IpAddress);
            Assert.InRange(audit.CreatedAt, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(1));
            AssertNoSensitiveValue(audit, "new@example.com", token, "Test", "Student");
        });

        var requestAudit = Assert.Single(audits, audit => audit.Action == "EmailChangeRequested");
        Assert.Equal("Email change confirmation requested.", requestAudit.Description);
        var confirmAudit = Assert.Single(audits, audit => audit.Action == "EmailChanged");
        Assert.Equal("Email address changed successfully.", confirmAudit.Description);
    }

    [Fact]
    public async Task EmailChange_RejectsDuplicateAddressAndMapsMailFailure()
    {
        await using var fixture = await Fixture.CreateAsync();
        var first = await fixture.CreateStudentAsync();
        await fixture.CreateStudentAsync("taken@example.com");

        var duplicate = await fixture.Service.RequestEmailChangeAsync(first.Id, "taken@example.com", ClientIp);
        Assert.Equal(ProfileOperationError.Conflict, duplicate.Error);

        fixture.Email.ThrowSmtpException = true;
        var mailFailure = await fixture.Service.RequestEmailChangeAsync(first.Id, "another@example.com", ClientIp);
        Assert.Equal(ProfileOperationError.ServiceUnavailable, mailFailure.Error);
        Assert.Equal("email_service_unavailable", mailFailure.ErrorCode);

        Assert.Empty(await fixture.Db.AuditLogs.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task EmailChange_UnchangedAddressDoesNotAuditOrSendMail()
    {
        await using var fixture = await Fixture.CreateAsync();
        var user = await fixture.CreateStudentAsync();

        var result = await fixture.Service.RequestEmailChangeAsync(user.Id, " STUDENT@EXAMPLE.COM ", ClientIp);

        Assert.True(result.Succeeded);
        Assert.False(result.Value);
        Assert.Null(fixture.Email.LastRecipient);
        Assert.Empty(await fixture.Db.AuditLogs.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task EmailChange_FailedAuditSaveDoesNotFailSentRequest()
    {
        await using var fixture = await Fixture.CreateAsync();
        var user = await fixture.CreateStudentAsync();
        await FailAuditInsertAsync(fixture.Db, "EmailChangeRequested");

        var result = await fixture.Service.RequestEmailChangeAsync(user.Id, "new@example.com", ClientIp);

        Assert.True(result.Succeeded);
        Assert.Equal("new@example.com", fixture.Email.LastRecipient);
        Assert.Empty(await fixture.Db.AuditLogs.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task ConfirmEmailChange_RejectsInvalidTokenWithoutAudit()
    {
        await using var fixture = await Fixture.CreateAsync();
        var user = await fixture.CreateStudentAsync();

        var result = await fixture.Service.ConfirmEmailChangeAsync(
            user.Id, "new@example.com", "invalid-token", ClientIp);

        Assert.Equal(ProfileOperationError.InvalidRequest, result.Error);
        Assert.Equal("email_change_token_invalid_or_expired", result.ErrorCode);
        Assert.Equal("student@example.com", (await fixture.Users.FindByIdAsync(user.Id))!.Email);
        Assert.Empty(await fixture.Db.AuditLogs.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task ConfirmEmailChange_RejectsEmailAlreadyInUseWithoutAudit()
    {
        await using var fixture = await Fixture.CreateAsync();
        var user = await fixture.CreateStudentAsync();
        await fixture.CreateStudentAsync("taken@example.com");
        var token = await fixture.Users.GenerateChangeEmailTokenAsync(user, "taken@example.com");

        var result = await fixture.Service.ConfirmEmailChangeAsync(
            user.Id, "taken@example.com", token, ClientIp);

        Assert.Equal(ProfileOperationError.Conflict, result.Error);
        Assert.Equal("email_already_in_use", result.ErrorCode);
        Assert.Equal("student@example.com", (await fixture.Users.FindByIdAsync(user.Id))!.Email);
        Assert.Empty(await fixture.Db.AuditLogs.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task ConfirmEmailChange_ForgedUserIdWithInvalidTokenDoesNotAudit()
    {
        await using var fixture = await Fixture.CreateAsync();
        var target = await fixture.CreateStudentAsync();
        var forged = await fixture.CreateStudentAsync("forged@example.com");

        var result = await fixture.Service.ConfirmEmailChangeAsync(
            forged.Id, "new@example.com", "invalid-token", ClientIp);

        Assert.Equal(ProfileOperationError.InvalidRequest, result.Error);
        Assert.Equal("forged@example.com", (await fixture.Users.FindByIdAsync(forged.Id))!.Email);
        Assert.Equal("student@example.com", (await fixture.Users.FindByIdAsync(target.Id))!.Email);
        Assert.Empty(await fixture.Db.AuditLogs.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task ConfirmEmailChange_FailedAuditSave_RollsBackEmailAndUserName()
    {
        await using var fixture = await Fixture.CreateAsync();
        var user = await fixture.CreateStudentAsync();
        await fixture.Service.RequestEmailChangeAsync(user.Id, "new@example.com", ClientIp);

        var url = WebUtility.HtmlDecode(Regex.Match(fixture.Email.LastBody!, "href=\"([^\"]+)\"").Groups[1].Value);
        var token = QueryHelpers.ParseQuery(new Uri(url).Query)["token"].ToString();
        await FailAuditInsertAsync(fixture.Db, "EmailChanged");

        await Assert.ThrowsAsync<DbUpdateException>(() => fixture.Service.ConfirmEmailChangeAsync(
            user.Id, "new@example.com", token, ClientIp));

        fixture.Db.ChangeTracker.Clear();
        var stored = await fixture.Users.FindByIdAsync(user.Id);
        Assert.Equal("student@example.com", stored!.Email);
        Assert.Equal("student@example.com", stored.UserName);
        var audits = await fixture.Db.AuditLogs.AsNoTracking().ToListAsync();
        Assert.Single(audits);
        Assert.Equal("EmailChangeRequested", audits[0].Action);
    }

    private static async Task<AuditLog> SingleAuditAsync(ApplicationDbContext db)
    {
        var audit = Assert.Single(await db.AuditLogs.AsNoTracking().ToListAsync());
        Assert.InRange(audit.CreatedAt, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(1));
        return audit;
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

    private static Task FailAuditInsertAsync(ApplicationDbContext db, string action) => action switch
    {
        "StudentProfileUpdated" => db.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER FailAuditInsert BEFORE INSERT ON \"AuditLogs\" " +
            "WHEN NEW.\"Action\" = 'StudentProfileUpdated' " +
            "BEGIN SELECT RAISE(ABORT, 'audit insert failed'); END;"),
        "AcademicProfileCompleted" => db.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER FailAuditInsert BEFORE INSERT ON \"AuditLogs\" " +
            "WHEN NEW.\"Action\" = 'AcademicProfileCompleted' " +
            "BEGIN SELECT RAISE(ABORT, 'audit insert failed'); END;"),
        "PasswordChanged" => db.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER FailAuditInsert BEFORE INSERT ON \"AuditLogs\" " +
            "WHEN NEW.\"Action\" = 'PasswordChanged' " +
            "BEGIN SELECT RAISE(ABORT, 'audit insert failed'); END;"),
        "EmailChangeRequested" => db.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER FailAuditInsert BEFORE INSERT ON \"AuditLogs\" " +
            "WHEN NEW.\"Action\" = 'EmailChangeRequested' " +
            "BEGIN SELECT RAISE(ABORT, 'audit insert failed'); END;"),
        "EmailChanged" => db.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER FailAuditInsert BEFORE INSERT ON \"AuditLogs\" " +
            "WHEN NEW.\"Action\" = 'EmailChanged' " +
            "BEGIN SELECT RAISE(ABORT, 'audit insert failed'); END;"),
        _ => throw new ArgumentOutOfRangeException(nameof(action))
    };

    private sealed class Fixture : IAsyncDisposable
    {
        private static readonly JwtSettings JwtSettings = new()
        {
            Issuer = "CAPNEXAAPI.Tests",
            Audience = "CAPNEXA.Tests",
            Key = "test-signing-key-that-is-long-enough-for-hmac-sha256-0123456789",
            AccessTokenExpiresInMinutes = 15,
            RefreshTokenExpiresInDays = 7
        };

        private readonly SqliteConnection _connection;
        private readonly ServiceProvider _provider;

        public ApplicationDbContext Db { get; }
        public UserManager<ApplicationUser> Users { get; }
        public StudentProfileService Service { get; }
        public TestEmailSender Email { get; } = new();
        public RecordingRefreshTokenService RefreshTokens { get; }

        private Fixture(SqliteConnection connection, ServiceProvider provider, ApplicationDbContext db)
        {
            _connection = connection;
            _provider = provider;
            Db = db;
            Users = provider.GetRequiredService<UserManager<ApplicationUser>>();
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AppUrls:ApiBaseUrl"] = "https://localhost:7072"
            }).Build();
            var tokenService = new TokenService(Users, Options.Create(JwtSettings));
            var realRefreshTokens = new RefreshTokenService(
                new Repository<RefreshToken>(db), tokenService, Options.Create(JwtSettings));
            RefreshTokens = new RecordingRefreshTokenService(realRefreshTokens);
            Service = new StudentProfileService(
                Users,
                new Repository<StudentProfile>(Db),
                new Repository<Team>(Db),
                new Repository<TeamMember>(Db),
                new Repository<Project>(Db),
                Email,
                RefreshTokens,
                configuration,
                db,
                new Repository<AuditLog>(db),
                provider.GetRequiredService<ILogger<StudentProfileService>>());
        }

        public static async Task<Fixture> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddDataProtection();
            services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
            services.AddIdentityCore<ApplicationUser>()
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultTokenProviders();
            var provider = services.BuildServiceProvider();
            var db = provider.GetRequiredService<ApplicationDbContext>();
            await db.Database.EnsureCreatedAsync();
            return new Fixture(connection, provider, db);
        }

        public async Task<ApplicationUser> CreateStudentAsync(
            string email = "student@example.com", bool withPassword = true, bool confirmed = true, bool active = true)
        {
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = confirmed,
                FirstName = "Test",
                LastName = "Student",
                IsActive = active
            };
            var result = withPassword
                ? await Users.CreateAsync(user, "CurrentPass1!")
                : await Users.CreateAsync(user);
            Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(error => error.Description)));
            var roles = _provider.GetRequiredService<RoleManager<IdentityRole>>();
            if (!await roles.RoleExistsAsync("Student"))
                Assert.True((await roles.CreateAsync(new IdentityRole("Student"))).Succeeded);
            Assert.True((await Users.AddToRoleAsync(user, "Student")).Succeeded);
            return user;
        }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await _provider.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }

    private sealed class TestEmailSender : IEmailSender
    {
        public string? LastRecipient { get; private set; }
        public string? LastBody { get; private set; }
        public bool ThrowSmtpException { get; set; }

        public Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            if (ThrowSmtpException)
                throw new SmtpException("Test SMTP failure");
            LastRecipient = email;
            LastBody = htmlMessage;
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingRefreshTokenService : IRefreshTokenService
    {
        private readonly IRefreshTokenService _inner;

        public RecordingRefreshTokenService(IRefreshTokenService inner)
        {
            _inner = inner;
        }

        public string? RevokedUserId { get; private set; }

        public Task<string> IssueAsync(string userId, string? jwtId = null)
            => _inner.IssueAsync(userId, jwtId);

        public Task<(ApplicationUser User, string AccessToken, int ExpiresInSeconds, string RefreshToken)?> RefreshAsync(string rawToken)
            => _inner.RefreshAsync(rawToken);

        public async Task RevokeAllAsync(string userId)
        {
            RevokedUserId = userId;
            await _inner.RevokeAllAsync(userId);
        }
    }
}
