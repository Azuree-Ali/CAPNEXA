using CAPNEXAAPI.DataAccess;
using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.Models;
using CAPNEXAAPI.Repositories;
using CAPNEXAAPI.Services;
using CAPNEXAAPI.Utils;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.AspNetCore.DataProtection;
using System.Net;
using System.Net.Mail;
using Xunit;

namespace CAPNEXAAPI.Tests;

public sealed class AdminProfileServiceTests
{
    [Fact]
    public async Task GetProfile_ReturnsBasicProfileOnly()
    {
        await using var f = await Fixture.CreateAsync();
        var admin = await f.CreateAdminAsync("admin@example.com", "Super", "Admin");

        var result = await f.Service.GetProfileAsync(admin.Id);

        Assert.True(result.Succeeded);
        Assert.Equal("Super Admin", result.Value!.FullName);
        Assert.Equal("admin@example.com", result.Value.Email);
        Assert.Equal(admin.CreatedAt, result.Value.CreatedAt);
        var props = typeof(CAPNEXAAPI.DTOs.Response.AdminProfileDto).GetProperties().Select(p => p.Name).OrderBy(n => n).ToArray();
        Assert.Equal(new[] { "CreatedAt", "Email", "FullName" }, props);
    }

    [Fact]
    public async Task GetProfile_UnknownStudentInactive_ReturnExpectedErrors()
    {
        await using var f = await Fixture.CreateAsync();
        var student = await f.CreateStudentAsync("student@example.com");
        var inactive = await f.CreateAdminAsync("inactive@example.com", "Ina", "Ctive", isActive: false);

        var missing = await f.Service.GetProfileAsync("missing");
        var notAdmin = await f.Service.GetProfileAsync(student.Id);
        var disabled = await f.Service.GetProfileAsync(inactive.Id);

        Assert.Equal(AdminProfileError.NotFound, missing.Error);
        Assert.Equal("admin_not_found", missing.ErrorCode);
        Assert.Equal("admin_not_found", notAdmin.ErrorCode);
        Assert.Equal(AdminProfileError.Forbidden, disabled.Error);
        Assert.Equal("account_disabled", disabled.ErrorCode);
    }

    [Fact]
    public async Task UpdateProfile_UpdatesName_Trims_AndWritesAudit()
    {
        await using var f = await Fixture.CreateAsync();
        var admin = await f.CreateAdminAsync("admin@example.com", "Old", "Name");

        var result = await f.Service.UpdateProfileAsync(admin.Id,
            new UpdateAdminProfileDto { FirstName = "  New  ", LastName = "  Admin  " }, "127.0.0.1");

        Assert.True(result.Succeeded);
        Assert.Equal("New Admin", result.Value!.FullName);
        Assert.Equal("admin@example.com", result.Value.Email);
        Assert.Equal(admin.CreatedAt, result.Value.CreatedAt);

        var stored = await f.Db.Users.AsNoTracking().SingleAsync(u => u.Id == admin.Id);
        Assert.Equal("New", stored.FirstName);
        Assert.Equal("Admin", stored.LastName);
        Assert.Equal("admin@example.com", stored.Email);
        Assert.Equal("admin@example.com", stored.UserName);
        Assert.True(stored.IsActive);

        var audit = Assert.Single(await f.Db.AuditLogs.AsNoTracking().ToListAsync());
        Assert.Equal("AdminProfileUpdated", audit.Action);
        Assert.Equal("ApplicationUser", audit.EntityName);
        Assert.Equal(admin.Id, audit.EntityId);
        Assert.Equal(admin.Id, audit.UserId);
        Assert.Equal("Admin profile updated.", audit.Description);
        Assert.DoesNotContain("Old", audit.Description!);
        Assert.DoesNotContain("New", audit.Description!);
    }

    [Fact]
    public async Task UpdateProfile_SameValues_NoOpNoAudit()
    {
        await using var f = await Fixture.CreateAsync();
        var admin = await f.CreateAdminAsync("admin@example.com", "Super", "Admin");

        var result = await f.Service.UpdateProfileAsync(admin.Id,
            new UpdateAdminProfileDto { FirstName = "Super", LastName = "Admin" }, "127.0.0.1");

        Assert.True(result.Succeeded);
        Assert.Equal("Super Admin", result.Value!.FullName);
        Assert.Empty(await f.Db.AuditLogs.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task UpdateProfile_InvalidOrForbidden()
    {
        await using var f = await Fixture.CreateAsync();
        var admin = await f.CreateAdminAsync("admin@example.com", "Super", "Admin");
        var student = await f.CreateStudentAsync("student@example.com");
        var inactive = await f.CreateAdminAsync("inactive@example.com", "Ina", "Ctive", isActive: false);

        var shortName = await f.Service.UpdateProfileAsync(admin.Id, new UpdateAdminProfileDto { FirstName = " A ", LastName = "Admin" }, null);
        var missing = await f.Service.UpdateProfileAsync("missing", new UpdateAdminProfileDto { FirstName = "AA", LastName = "BB" }, null);
        var notAdmin = await f.Service.UpdateProfileAsync(student.Id, new UpdateAdminProfileDto { FirstName = "AA", LastName = "BB" }, null);
        var disabled = await f.Service.UpdateProfileAsync(inactive.Id, new UpdateAdminProfileDto { FirstName = "AA", LastName = "BB" }, null);

        Assert.Equal("invalid_profile_payload", shortName.ErrorCode);
        Assert.Equal("admin_not_found", missing.ErrorCode);
        Assert.Equal("admin_not_found", notAdmin.ErrorCode);
        Assert.Equal("account_disabled", disabled.ErrorCode);
        var stored = await f.Db.Users.AsNoTracking().SingleAsync(u => u.Id == admin.Id);
        Assert.Equal("Super", stored.FirstName);
    }

    [Fact]
    public async Task ChangePassword_Success_RevokesTokens_WritesAudit()
    {
        await using var f = await Fixture.CreateAsync();
        var admin = await f.CreateAdminAsync("admin@example.com", "Super", "Admin", password: "OldPass123!");
        var token = f.AddRefreshToken(admin.Id);
        var other = await f.CreateAdminAsync("other@example.com", "Other", "Admin", password: "OtherPass123!");
        var otherToken = f.AddRefreshToken(other.Id);

        var result = await f.Service.ChangePasswordAsync(admin.Id,
            new ChangeAdminPasswordDto { CurrentPassword = "OldPass123!", NewPassword = "NewPass123!", ConfirmPassword = "NewPass123!" }, "127.0.0.1");

        Assert.True(result.Succeeded);
        var updated = await f.Users.FindByIdAsync(admin.Id);
        Assert.False(await f.Users.CheckPasswordAsync(updated!, "OldPass123!"));
        Assert.True(await f.Users.CheckPasswordAsync(updated!, "NewPass123!"));
        Assert.NotNull((await f.Db.RefreshTokens.AsNoTracking().SingleAsync(t => t.Id == token.Id)).RevokedAtUtc);
        Assert.Null((await f.Db.RefreshTokens.AsNoTracking().SingleAsync(t => t.Id == otherToken.Id)).RevokedAtUtc);
        var audit = Assert.Single(await f.Db.AuditLogs.AsNoTracking().ToListAsync());
        Assert.Equal("AdminPasswordChanged", audit.Action);
        Assert.Equal("ApplicationUser", audit.EntityName);
        Assert.Equal(admin.Id, audit.EntityId);
        Assert.DoesNotContain("Pass", audit.Description!);
    }

    [Fact]
    public async Task ChangePassword_Failures()
    {
        await using var f = await Fixture.CreateAsync();
        var admin = await f.CreateAdminAsync("admin@example.com", "Super", "Admin", password: "OldPass123!");
        var student = await f.CreateStudentAsync("student@example.com");
        var inactive = await f.CreateAdminAsync("inactive@example.com", "Ina", "Ctive", password: "OldPass123!", isActive: false);

        var wrong = await f.Service.ChangePasswordAsync(admin.Id, new ChangeAdminPasswordDto { CurrentPassword = "wrong", NewPassword = "NewPass123!", ConfirmPassword = "NewPass123!" }, null);
        var weak = await f.Service.ChangePasswordAsync(admin.Id, new ChangeAdminPasswordDto { CurrentPassword = "OldPass123!", NewPassword = "short", ConfirmPassword = "short" }, null);
        var same = await f.Service.ChangePasswordAsync(admin.Id, new ChangeAdminPasswordDto { CurrentPassword = "OldPass123!", NewPassword = "OldPass123!", ConfirmPassword = "OldPass123!" }, null);
        var notAdmin = await f.Service.ChangePasswordAsync(student.Id, new ChangeAdminPasswordDto { CurrentPassword = "OldPass123!", NewPassword = "NewPass123!", ConfirmPassword = "NewPass123!" }, null);
        var disabled = await f.Service.ChangePasswordAsync(inactive.Id, new ChangeAdminPasswordDto { CurrentPassword = "OldPass123!", NewPassword = "NewPass123!", ConfirmPassword = "NewPass123!" }, null);

        Assert.Equal("current_password_incorrect", wrong.ErrorCode);
        Assert.Equal("password_policy_failed", weak.ErrorCode);
        Assert.Equal("password_unchanged", same.ErrorCode);
        Assert.Equal("admin_not_found", notAdmin.ErrorCode);
        Assert.Equal("account_disabled", disabled.ErrorCode);
        Assert.Empty(await f.Db.AuditLogs.AsNoTracking().ToListAsync());
        var updated = await f.Users.FindByIdAsync(admin.Id);
        Assert.True(await f.Users.CheckPasswordAsync(updated!, "OldPass123!"));
    }

    [Fact]
    public async Task RequestEmailChange_WrongPassword_SameEmail_Duplicate_SmtpFailure()
    {
        await using var f = await Fixture.CreateAsync();
        var admin = await f.CreateAdminAsync("admin@example.com", "Super", "Admin", password: "OldPass123!");
        var other = await f.CreateAdminAsync("other@example.com", "Other", "Admin", password: "OldPass123!");

        var wrong = await f.Service.RequestEmailChangeAsync(admin.Id, new ChangeAdminEmailDto { NewEmail = "new@example.com", CurrentPassword = "bad" }, "https://api.example.com");
        Assert.Equal("current_password_incorrect", wrong.ErrorCode);
        Assert.Empty(f.Email.Sent);

        var same = await f.Service.RequestEmailChangeAsync(admin.Id, new ChangeAdminEmailDto { NewEmail = "ADMIN@example.com", CurrentPassword = "OldPass123!" }, "https://api.example.com");
        Assert.True(same.Succeeded);
        Assert.False(same.Value);
        Assert.Empty(f.Email.Sent);

        var duplicate = await f.Service.RequestEmailChangeAsync(admin.Id, new ChangeAdminEmailDto { NewEmail = "other@example.com", CurrentPassword = "OldPass123!" }, "https://api.example.com");
        Assert.Equal("email_already_in_use", duplicate.ErrorCode);
        Assert.Empty(f.Email.Sent);

        f.Email.ThrowOnSend = true;
        var unavailable = await f.Service.RequestEmailChangeAsync(admin.Id, new ChangeAdminEmailDto { NewEmail = "new@example.com", CurrentPassword = "OldPass123!" }, "https://api.example.com");
        Assert.Equal("email_service_unavailable", unavailable.ErrorCode);
        Assert.Equal(AdminProfileError.ServiceUnavailable, unavailable.Error);

        Assert.Equal("admin@example.com", (await f.Users.FindByIdAsync(admin.Id))!.Email);
        Assert.Empty(await f.Db.AuditLogs.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task RequestEmailChange_SendsToNewEmail_DoesNotChangeEmail()
    {
        await using var f = await Fixture.CreateAsync();
        var admin = await f.CreateAdminAsync("admin@example.com", "Super", "Admin", password: "OldPass123!");

        var result = await f.Service.RequestEmailChangeAsync(admin.Id, new ChangeAdminEmailDto { NewEmail = "new@example.com", CurrentPassword = "OldPass123!" }, "https://api.example.com");

        Assert.True(result.Succeeded);
        Assert.True(result.Value);
        var msg = Assert.Single(f.Email.Sent);
        Assert.Equal("new@example.com", msg.To);
        Assert.Contains("/api/Admin/Profile/confirm-email-change", msg.Html);
        Assert.Contains("userId=", msg.Html);
        Assert.Contains("newEmail=new@example.com", msg.Html);
        Assert.Contains("token=", msg.Html);
        var stored = await f.Users.FindByIdAsync(admin.Id);
        Assert.Equal("admin@example.com", stored!.Email);
        Assert.Empty(await f.Db.AuditLogs.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task ConfirmEmailChange_Success_RevokesTokens_WritesAudit_NoEmailInDescription()
    {
        await using var f = await Fixture.CreateAsync();
        var admin = await f.CreateAdminAsync("admin@example.com", "Super", "Admin", password: "OldPass123!");
        var token = f.AddRefreshToken(admin.Id);
        var request = await f.RequestEmailChangeAsync(admin, "new@example.com", "OldPass123!");

        var result = await f.Service.ConfirmEmailChangeAsync(request, "127.0.0.1");

        Assert.True(result.Succeeded);
        var stored = await f.Users.FindByIdAsync(admin.Id);
        Assert.Equal("new@example.com", stored!.Email);
        Assert.Equal("new@example.com", stored.UserName); // was same as old email
        Assert.NotNull((await f.Db.RefreshTokens.AsNoTracking().SingleAsync(t => t.Id == token.Id)).RevokedAtUtc);
        var audit = Assert.Single(await f.Db.AuditLogs.AsNoTracking().Where(a => a.Action == "AdminEmailChanged").ToListAsync());
        Assert.Equal(admin.Id, audit.UserId);
        Assert.Equal("ApplicationUser", audit.EntityName);
        Assert.Equal(admin.Id, audit.EntityId);
        Assert.DoesNotContain("new@example.com", audit.Description!);
        Assert.DoesNotContain("admin@example.com", audit.Description!);
    }

    [Fact]
    public async Task ConfirmEmailChange_InvalidOrForeignOrInactive_AndLoginUsesNewEmail()
    {
        await using var f = await Fixture.CreateAsync();
        var admin = await f.CreateAdminAsync("admin@example.com", "Super", "Admin", password: "OldPass123!");
        var student = await f.CreateStudentAsync("student@example.com", "StuPass123!");
        var inactive = await f.CreateAdminAsync("inactive@example.com", "Ina", "Ctive", password: "OldPass123!", isActive: false);

        var bad = await f.Service.ConfirmEmailChangeAsync(new ConfirmAdminEmailChangeDto { UserId = admin.Id, NewEmail = "new@example.com", Token = "bad" }, null);
        Assert.Equal("email_change_token_invalid_or_expired", bad.ErrorCode);

        // token for student but used on admin confirm route => generic 400
        var studentToken = await f.Users.GenerateChangeEmailTokenAsync(student, "student-new@example.com");
        var foreign = await f.Service.ConfirmEmailChangeAsync(new ConfirmAdminEmailChangeDto { UserId = student.Id, NewEmail = "student-new@example.com", Token = studentToken }, null);
        Assert.Equal(AdminProfileError.InvalidRequest, foreign.Error);
        Assert.Equal("email_change_token_invalid_or_expired", foreign.ErrorCode);
        Assert.Equal("student@example.com", (await f.Users.FindByIdAsync(student.Id))!.Email);

        var unknown = await f.Service.ConfirmEmailChangeAsync(new ConfirmAdminEmailChangeDto { UserId = "missing", NewEmail = "x@example.com", Token = "t" }, null);
        Assert.Equal("email_change_token_invalid_or_expired", unknown.ErrorCode);

        var inactiveToken = await f.Users.GenerateChangeEmailTokenAsync(inactive, "inactive-new@example.com");
        var inactiveResult = await f.Service.ConfirmEmailChangeAsync(new ConfirmAdminEmailChangeDto { UserId = inactive.Id, NewEmail = "inactive-new@example.com", Token = inactiveToken }, null);
        Assert.Equal(AdminProfileError.Forbidden, inactiveResult.Error);
        Assert.Equal("account_disabled", inactiveResult.ErrorCode);

        // success path + login works with new email, fails with old
        var request = await f.RequestEmailChangeAsync(admin, "new@example.com", "OldPass123!");
        var ok = await f.Service.ConfirmEmailChangeAsync(request, null);
        Assert.True(ok.Succeeded);
        var oldLogin = await f.Users.FindByEmailAsync("admin@example.com");
        // email changed, so FindByEmailAsync old returns null
        Assert.Null(oldLogin);
        var byNew = await f.Users.FindByEmailAsync("new@example.com");
        Assert.NotNull(byNew);
        Assert.True(await f.Users.CheckPasswordAsync(byNew!, "OldPass123!"));
    }

    [Fact]
    public async Task ConfirmEmailChange_SeededAdminWithDifferentUserName_PreservesUserName()
    {
        await using var f = await Fixture.CreateAsync();
        // seeded admin: UserName "admin" differs from email
        var admin = await f.CreateAdminAsync("seed@example.com", "Seed", "Admin", password: "OldPass123!", userName: "admin");
        var request = await f.RequestEmailChangeAsync(admin, "seed-new@example.com", "OldPass123!");

        var result = await f.Service.ConfirmEmailChangeAsync(request, null);

        Assert.True(result.Succeeded);
        var stored = await f.Users.FindByIdAsync(admin.Id);
        Assert.Equal("seed-new@example.com", stored!.Email);
        Assert.Equal("admin", stored.UserName); // preserved
        Assert.True(await f.Users.CheckPasswordAsync(stored, "OldPass123!"));
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly ServiceProvider _provider;
        public ApplicationDbContext Db { get; }
        public UserManager<ApplicationUser> Users { get; }
        public RoleManager<IdentityRole> Roles { get; }
        public AdminProfileService Service { get; }
        public FakeEmailSender Email { get; }

        private Fixture(SqliteConnection connection, ServiceProvider provider, ApplicationDbContext db, FakeEmailSender email)
        {
            _connection = connection;
            _provider = provider;
            Db = db;
            Email = email;
            Users = provider.GetRequiredService<UserManager<ApplicationUser>>();
            Roles = provider.GetRequiredService<RoleManager<IdentityRole>>();
            Service = new AdminProfileService(
                Users,
                email,
                new RefreshTokenService(new Repository<RefreshToken>(db), new FakeTokenService(), Microsoft.Extensions.Options.Options.Create(new JwtSettings { RefreshTokenExpiresInDays = 7, Key = "01234567890123456789012345678901", Issuer = "i", Audience = "a" })),
                new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["AppUrls:ApiBaseUrl"] = "https://api.example.com" }).Build(),
                db,
                new Repository<AuditLog>(db),
                NullLogger<AdminProfileService>.Instance);
        }

        public static async Task<Fixture> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddDataProtection();
            services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
            services.AddIdentityCore<ApplicationUser>(o => { o.User.RequireUniqueEmail = true; o.Password.RequiredLength = 8; })
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultTokenProviders();
            var provider = services.BuildServiceProvider();
            var db = provider.GetRequiredService<ApplicationDbContext>();
            await db.Database.EnsureCreatedAsync();
            var fixture = new Fixture(connection, provider, db, new FakeEmailSender());
            await fixture.EnsureRoleAsync(CD.ADMIN_ROLE);
            await fixture.EnsureRoleAsync(CD.STUDENT_ROLE);
            return fixture;
        }

        public async Task<ApplicationUser> CreateAdminAsync(string email, string first, string last, string password = "OldPass123!", bool isActive = true, string? userName = null)
        {
            var user = new ApplicationUser { UserName = userName ?? email, Email = email, EmailConfirmed = true, FirstName = first, LastName = last, IsActive = isActive };
            Assert.True((await Users.CreateAsync(user, password)).Succeeded);
            Assert.True((await Users.AddToRoleAsync(user, CD.ADMIN_ROLE)).Succeeded);
            return user;
        }

        public async Task<ApplicationUser> CreateStudentAsync(string email, string password = "OldPass123!")
        {
            var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FirstName = "Stu", LastName = "Dent", IsActive = true };
            Assert.True((await Users.CreateAsync(user, password)).Succeeded);
            Assert.True((await Users.AddToRoleAsync(user, CD.STUDENT_ROLE)).Succeeded);
            Db.StudentProfiles.Add(new StudentProfile { UserId = user.Id, StudentNumber = "S" + Guid.NewGuid().ToString("N")[..8], Department = "CS", AcademicYear = "2026" });
            await Db.SaveChangesAsync();
            return user;
        }

        public RefreshToken AddRefreshToken(string userId)
        {
            var token = new RefreshToken { UserId = userId, TokenHash = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"), ExpiresAtUtc = DateTime.UtcNow.AddDays(7) };
            Db.RefreshTokens.Add(token);
            Db.SaveChanges();
            return token;
        }

        public async Task<ConfirmAdminEmailChangeDto> RequestEmailChangeAsync(ApplicationUser admin, string newEmail, string password)
        {
            var result = await Service.RequestEmailChangeAsync(admin.Id, new ChangeAdminEmailDto { NewEmail = newEmail, CurrentPassword = password }, "https://api.example.com");
            Assert.True(result.Succeeded);
            var msg = Email.Sent.Last();
            var uri = new Uri(ExtractHref(msg.Html));
            var query = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(uri.Query);
            return new ConfirmAdminEmailChangeDto { UserId = query["userId"]!, NewEmail = query["newEmail"]!, Token = query["token"]! };
        }

        private static string ExtractHref(string html)
        {
            var marker = "href=\"";
            var start = html.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
            var end = html.IndexOf('"', start);
            return WebUtility.HtmlDecode(html[start..end]);
        }

        private async Task EnsureRoleAsync(string roleName)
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

    private sealed class FakeEmailSender : IEmailSender
    {
        public List<(string To, string Subject, string Html)> Sent { get; } = new();
        public bool ThrowOnSend { get; set; }
        public Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            if (ThrowOnSend) throw new SmtpException("boom");
            Sent.Add((email, subject, htmlMessage));
            return Task.CompletedTask;
        }
    }

    private sealed class FakeTokenService : ITokenService
    {
        public Task<(string AccessToken, int ExpiresInSeconds, string JwtId)> CreateAccessTokenAsync(ApplicationUser user)
            => Task.FromResult(("access", 3600, Guid.NewGuid().ToString()));
    }
}
