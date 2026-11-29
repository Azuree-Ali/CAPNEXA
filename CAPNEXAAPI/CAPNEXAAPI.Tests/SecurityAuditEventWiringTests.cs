using CAPNEXAAPI.Areas.Student.Controllers;
using CAPNEXAAPI.DataAccess;
using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.DTOs.Response;
using CAPNEXAAPI.Models;
using CAPNEXAAPI.Repositories;
using CAPNEXAAPI.Services;
using CAPNEXAAPI.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace CAPNEXAAPI.Tests;

public sealed class SecurityAuditEventWiringTests
{
    private const string ApiBaseUrl = "https://localhost:7072";

    [Fact]
    public async Task RegistrationConfirmationAndLogin_RecordSuccessEventsWithoutSensitiveValues()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.EnsureRoleAsync(CD.STUDENT_ROLE);

        const string password = "ExamplePass123!";
        const string rawEmail = "alice@example.edu";
        var registration = await fixture.Auth.RegisterAsync(new RegisterDto
        {
            FirstName = "Alice",
            LastName = "Smith",
            Email = rawEmail,
            StudentNumber = "S-AUDIT-1",
            Department = "Computer Science",
            AcademicYear = "2026",
            Password = password,
            ConfirmPassword = password
        }, ApiBaseUrl);
        Assert.True(registration.Succeeded, registration.Error);

        var user = await fixture.Users.FindByEmailAsync(rawEmail);
        Assert.NotNull(user);
        var confirmationToken = await fixture.Users.GenerateEmailConfirmationTokenAsync(user);

        var confirmation = await fixture.Auth.ConfirmEmailAsync(user.Id, confirmationToken);
        Assert.True(confirmation.Succeeded);

        var login = await fixture.Auth.LoginAsync(new LoginDto { Email = rawEmail, Password = password });
        Assert.True(login.Succeeded, login.Error);

        Assert.Single(fixture.Audit.Entries, entry =>
            entry.EventType == SecurityAuditEvents.AccountRegistered &&
            entry.Outcome == SecurityAuditOutcomes.Success &&
            entry.TargetUserId == user.Id &&
            entry.MaskedIdentifier == "a***@example.edu" &&
            entry.Provider == SecurityAuditProviders.Password);
        Assert.Single(fixture.Audit.Entries, entry =>
            entry.EventType == SecurityAuditEvents.EmailConfirmationSucceeded &&
            entry.TargetUserId == user.Id);
        Assert.Single(fixture.Audit.Entries, entry =>
            entry.EventType == SecurityAuditEvents.LoginSucceeded &&
            entry.TargetUserId == user.Id &&
            entry.Provider == SecurityAuditProviders.Password);

        AssertNoSensitive(fixture.Audit.Entries, password, confirmationToken, rawEmail);
    }

    [Fact]
    public async Task FailedAndDisabledPasswordLogins_RecordExpectedFailureEvents()
    {
        await using var fixture = await Fixture.CreateAsync();
        var active = await fixture.CreateUserAsync("valid@example.edu", withPassword: true);
        var unconfirmed = await fixture.CreateUserAsync(
            "unconfirmed@example.edu", withPassword: true, confirmed: false);
        active.IsActive = false;
        await fixture.Users.UpdateAsync(active);

        await fixture.Auth.LoginAsync(new LoginDto { Email = active.Email!, Password = "WrongPass1!" });
        await fixture.Auth.LoginAsync(new LoginDto { Email = unconfirmed.Email!, Password = "CurrentPass1!" });
        await fixture.Auth.LoginAsync(new LoginDto { Email = active.Email!, Password = "CurrentPass1!" });

        Assert.Single(fixture.Audit.Entries, entry =>
            entry.EventType == SecurityAuditEvents.LoginFailed &&
            entry.ReasonCode == SecurityAuditReasons.InvalidCredentials &&
            entry.TargetUserId is null);
        Assert.Single(fixture.Audit.Entries, entry =>
            entry.EventType == SecurityAuditEvents.LoginFailed &&
            entry.ReasonCode == SecurityAuditReasons.EmailUnconfirmed &&
            entry.TargetUserId == unconfirmed.Id);
        Assert.Single(fixture.Audit.Entries, entry =>
            entry.EventType == SecurityAuditEvents.DisabledAccountLoginAttempt &&
            entry.ReasonCode == SecurityAuditReasons.AccountDisabled &&
            entry.TargetUserId == active.Id);
    }

    [Fact]
    public async Task EmailConfirmationFailures_RecordStableReasonCodes()
    {
        await using var fixture = await Fixture.CreateAsync();
        var user = await fixture.CreateUserAsync("pending@example.edu", confirmed: false);

        await fixture.Auth.RecordEmailConfirmationMissingParamsAsync();
        var missingUser = await fixture.Auth.ConfirmEmailAsync("missing-user", "token");
        var invalidToken = await fixture.Auth.ConfirmEmailAsync(user.Id, "bad-token");

        Assert.False(missingUser.Succeeded);
        Assert.Equal(SecurityAuditReasons.UserNotFound, missingUser.FailureReason);
        Assert.False(invalidToken.Succeeded);
        Assert.Equal(SecurityAuditReasons.InvalidToken, invalidToken.FailureReason);

        Assert.Single(fixture.Audit.Entries, entry =>
            entry.EventType == SecurityAuditEvents.EmailConfirmationFailed &&
            entry.ReasonCode == SecurityAuditReasons.MissingParams);
        Assert.Single(fixture.Audit.Entries, entry =>
            entry.EventType == SecurityAuditEvents.EmailConfirmationFailed &&
            entry.ReasonCode == SecurityAuditReasons.UserNotFound);
        Assert.Single(fixture.Audit.Entries, entry =>
            entry.EventType == SecurityAuditEvents.EmailConfirmationFailed &&
            entry.ReasonCode == SecurityAuditReasons.InvalidToken &&
            entry.TargetUserId == user.Id);
    }

    [Fact]
    public async Task OAuthFlows_RecordRegistrationOnlyForNewAccountsAndProviderOutcomeSeparately()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.EnsureRoleAsync(CD.STUDENT_ROLE);

        var first = await fixture.Auth.ExternalLoginAsync(
            SecurityAuditProviders.Google, "google-key-1", "new@example.edu", true, "New", "User", "New User");
        var returning = await fixture.Auth.ExternalLoginAsync(
            SecurityAuditProviders.Google, "google-key-1", "new@example.edu", true, "New", "User", "New User");
        var github = await fixture.Auth.ExternalLoginAsync(
            SecurityAuditProviders.GitHub, "github-key-1", "git@example.edu", true, "Git", "Hub", "Git Hub");

        Assert.True(first.Succeeded, first.Error);
        Assert.True(returning.Succeeded, returning.Error);
        Assert.True(github.Succeeded, github.Error);

        var registrations = fixture.Audit.Entries
            .Where(entry => entry.EventType == SecurityAuditEvents.AccountRegistered).ToArray();
        Assert.Equal(2, registrations.Length);
        Assert.Equal(2, registrations.Count(entry => entry.Provider != SecurityAuditProviders.Password));
        Assert.Equal(2, fixture.Audit.Entries.Count(entry =>
            entry.EventType == SecurityAuditEvents.GoogleLoginSucceeded &&
            entry.Outcome == SecurityAuditOutcomes.Success));
        Assert.Single(fixture.Audit.Entries, entry =>
            entry.EventType == SecurityAuditEvents.GitHubLoginSucceeded &&
            entry.Outcome == SecurityAuditOutcomes.Success);

        AssertNoSensitive(fixture.Audit.Entries, "new@example.edu", "git@example.edu");
    }

    [Fact]
    public async Task OAuthFailures_RecordProviderFailureAndDisabledAttempts()
    {
        await using var fixture = await Fixture.CreateAsync();
        var disabled = await fixture.CreateUserAsync("oauth-disabled@example.edu");
        Assert.True((await fixture.Users.AddLoginAsync(
            disabled, new UserLoginInfo("Google", "disabled-google-key", "Google"))).Succeeded);
        Assert.True((await fixture.Users.AddLoginAsync(
            disabled, new UserLoginInfo("GitHub", "disabled-github-key", "GitHub"))).Succeeded);
        disabled.IsActive = false;
        await fixture.Users.UpdateAsync(disabled);

        await fixture.Auth.ExternalLoginAsync(
            SecurityAuditProviders.Google, "unused-key", "unverified@example.edu", false, null, null, null);
        await fixture.Auth.ExternalLoginAsync(
            SecurityAuditProviders.GitHub, "disabled-github-key", disabled.Email, true, null, null, null);
        await fixture.Auth.ExternalLoginAsync(
            SecurityAuditProviders.Google, "disabled-google-key", disabled.Email, true, null, null, null);

        Assert.Single(fixture.Audit.Entries, entry =>
            entry.EventType == SecurityAuditEvents.GoogleLoginFailed &&
            entry.ReasonCode == SecurityAuditReasons.EmailUnverified);
        Assert.Single(fixture.Audit.Entries, entry =>
            entry.EventType == SecurityAuditEvents.GitHubLoginFailed &&
            entry.ReasonCode == SecurityAuditReasons.AccountDisabled);
        Assert.Single(fixture.Audit.Entries, entry =>
            entry.EventType == SecurityAuditEvents.DisabledAccountLoginAttempt &&
            entry.Provider == SecurityAuditProviders.Google &&
            entry.TargetUserId == disabled.Id);
    }

    [Fact]
    public async Task RefreshRejections_RecordEveryFailureReasonWithoutStoringTokens()
    {
        await using var fixture = await Fixture.CreateAsync();
        var notFoundToken = "not-a-real-token";
        var expiredUser = await fixture.CreateUserAsync("expired@example.edu");
        var revokedUser = await fixture.CreateUserAsync("revoked@example.edu");
        var reusedUser = await fixture.CreateUserAsync("reused@example.edu");
        var inactiveUser = await fixture.CreateUserAsync("inactive@example.edu");
        var unconfirmedUser = await fixture.CreateUserAsync("refresh-unconfirmed@example.edu", confirmed: false);

        var expiredToken = await fixture.RefreshTokens.IssueAsync(expiredUser.Id);
        await fixture.ExpireRefreshTokenAsync(expiredToken);

        var revokedToken = await fixture.RefreshTokens.IssueAsync(revokedUser.Id);
        await fixture.RevokeRefreshTokenAsync(revokedToken);

        var reusedToken = await fixture.RefreshTokens.IssueAsync(reusedUser.Id);
        Assert.True((await fixture.Auth.RefreshAsync(new RefreshTokenDto { RefreshToken = reusedToken })).Succeeded);

        var inactiveToken = await fixture.RefreshTokens.IssueAsync(inactiveUser.Id);
        inactiveUser.IsActive = false;
        await fixture.Users.UpdateAsync(inactiveUser);

        var unconfirmedToken = await fixture.RefreshTokens.IssueAsync(unconfirmedUser.Id);

        await fixture.Auth.RefreshAsync(new RefreshTokenDto { RefreshToken = notFoundToken });
        await fixture.Auth.RefreshAsync(new RefreshTokenDto { RefreshToken = expiredToken });
        await fixture.Auth.RefreshAsync(new RefreshTokenDto { RefreshToken = revokedToken });
        await fixture.Auth.RefreshAsync(new RefreshTokenDto { RefreshToken = reusedToken });
        await fixture.Auth.RefreshAsync(new RefreshTokenDto { RefreshToken = inactiveToken });
        await fixture.Auth.RefreshAsync(new RefreshTokenDto { RefreshToken = unconfirmedToken });

        var failures = fixture.Audit.Entries
            .Where(entry => entry.EventType == SecurityAuditEvents.TokenRefreshFailed)
            .Select(entry => entry.ReasonCode)
            .ToArray();
        Assert.Equal(
            new[]
            {
                SecurityAuditReasons.TokenNotFound,
                SecurityAuditReasons.TokenExpired,
                SecurityAuditReasons.TokenRevoked,
                SecurityAuditReasons.TokenReused,
                SecurityAuditReasons.UserInactive,
                SecurityAuditReasons.EmailUnconfirmed
            },
            failures);

        AssertNoSensitive(
            fixture.Audit.Entries,
            notFoundToken,
            expiredToken,
            revokedToken,
            reusedToken,
            inactiveToken,
            unconfirmedToken);
    }

    [Fact]
    public async Task PasswordChangeFailures_RecordEachValidationReason()
    {
        await using var fixture = await Fixture.CreateAsync();
        var passwordUser = await fixture.CreateUserAsync("password@example.edu", withPassword: true);
        var externalUser = await fixture.CreateUserAsync("external@example.edu", confirmed: false);

        await fixture.Profiles.ChangeOwnPasswordAsync(passwordUser.Id, new ChangeStudentPasswordDto
        {
            CurrentPassword = string.Empty,
            NewPassword = "NewPassword1!",
            ConfirmPassword = "NewPassword1!"
        }, null);
        await fixture.Profiles.ChangeOwnPasswordAsync(passwordUser.Id, new ChangeStudentPasswordDto
        {
            CurrentPassword = "WrongPass1!",
            NewPassword = "NewPassword1!",
            ConfirmPassword = "NewPassword1!"
        }, null);
        await fixture.Profiles.ChangeOwnPasswordAsync(passwordUser.Id, new ChangeStudentPasswordDto
        {
            CurrentPassword = "CurrentPass1!",
            NewPassword = "short",
            ConfirmPassword = "short"
        }, null);
        await fixture.Profiles.ChangeOwnPasswordAsync(externalUser.Id, new ChangeStudentPasswordDto
        {
            CurrentPassword = string.Empty,
            NewPassword = "NewPassword1!",
            ConfirmPassword = "NewPassword1!"
        }, null);

        var reasons = fixture.Audit.Entries
            .Where(entry => entry.EventType == SecurityAuditEvents.PasswordChangeFailed)
            .Select(entry => entry.ReasonCode)
            .ToArray();
        Assert.Equal(
            new[]
            {
                SecurityAuditReasons.CurrentPasswordRequired,
                SecurityAuditReasons.CurrentPasswordIncorrect,
                SecurityAuditReasons.PasswordPolicyFailed,
                SecurityAuditReasons.EmailUnconfirmed
            },
            reasons);
        AssertNoSensitive(fixture.Audit.Entries, "CurrentPass1!", "WrongPass1!", "NewPassword1!", "short");
    }

    [Fact]
    public async Task EmailChangeConfirmationFailures_RecordMaskedIdentifierOnly()
    {
        await using var fixture = await Fixture.CreateAsync();
        var user = await fixture.CreateUserAsync("owner@example.edu");
        var other = await fixture.CreateUserAsync("taken@example.edu");

        await fixture.Profiles.ConfirmEmailChangeAsync("missing-user", "new@example.edu", "token", null);
        await fixture.Profiles.ConfirmEmailChangeAsync(user.Id, other.Email!, "token", null);
        await fixture.Profiles.ConfirmEmailChangeAsync(user.Id, "new@example.edu", "bad-token", null);

        var controller = new ProfileController(null!, fixture.Audit);
        var missingParams = await controller.ShowEmailChangeConfirmation(string.Empty, "new@example.edu", string.Empty);
        Assert.IsType<BadRequestObjectResult>(missingParams);

        var failures = fixture.Audit.Entries
            .Where(entry => entry.EventType == SecurityAuditEvents.EmailChangeConfirmationFailed)
            .ToArray();
        Assert.Equal(
            new[]
            {
                SecurityAuditReasons.UserNotFound,
                SecurityAuditReasons.EmailInUse,
                SecurityAuditReasons.EmailChangeTokenInvalid,
                SecurityAuditReasons.MissingParams
            },
            failures.Select(entry => entry.ReasonCode));
        Assert.All(failures, entry =>
        {
            Assert.Null(entry.TargetUserId == "missing-user" ? entry.TargetUserId : null);
            Assert.DoesNotContain("new@example.edu", entry.MaskedIdentifier ?? string.Empty, StringComparison.Ordinal);
        });
        AssertNoSensitive(fixture.Audit.Entries, "new@example.edu", "bad-token");
    }

    [Fact]
    public async Task UnauthorizedServiceDenials_RecordTeamLeaderAndDisabledAccess()
    {
        await using var fixture = await Fixture.CreateAsync();
        var leader = await fixture.CreateUserAsync("leader@example.edu", withProfile: true);
        var member = await fixture.CreateUserAsync("member@example.edu", withProfile: true);
        var disabled = await fixture.CreateUserAsync("disabled-access@example.edu", active: false, withProfile: true);

        var team = new Team
        {
            Name = "Audit Team",
            TeamCode = "AUDIT00001",
            CreatedByStudentId = leader.StudentProfile!.Id,
            AcademicYear = "2026",
            MaxMembers = 5
        };
        fixture.Db.Teams.Add(team);
        await fixture.Db.SaveChangesAsync();
        fixture.Db.TeamMembers.AddRange(
            new TeamMember { TeamId = team.Id, StudentId = leader.StudentProfile.Id, IsLeader = true },
            new TeamMember { TeamId = team.Id, StudentId = member.StudentProfile!.Id, IsLeader = false });
        await fixture.Db.SaveChangesAsync();

        var submit = await fixture.Proposals.SubmitAsync(member.Id, 17, null);
        Assert.Equal(ProjectProposalError.NotTeamLeader, submit.Error);

        await fixture.Profiles.GetOwnProfileAsync(disabled.Id);
        await fixture.Teams.GetMineAsync(disabled.Id);
        await fixture.Proposals.GetMineAsync(disabled.Id);

        Assert.Single(fixture.Audit.Entries, entry =>
            entry.EventType == SecurityAuditEvents.UnauthorizedResourceAccess &&
            entry.ReasonCode == SecurityAuditReasons.TeamLeaderRequired &&
            entry.ResourceType == SecurityAuditResourceTypes.Project &&
            entry.ResourceId == "17" &&
            entry.ActorUserId == member.Id);
        Assert.Equal(3, fixture.Audit.Entries.Count(entry =>
            entry.EventType == SecurityAuditEvents.UnauthorizedResourceAccess &&
            entry.ReasonCode == SecurityAuditReasons.AccountDisabled &&
            entry.TargetUserId == disabled.Id));
    }

    [Fact]
    public async Task AuditFailure_DoesNotChangeBusinessResult()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.EnsureRoleAsync(CD.STUDENT_ROLE);
        var user = await fixture.CreateUserAsync("fail-open@example.edu", withPassword: true);
        var logger = new CapturingLogger<SecurityAuditService>();
        var failingAudit = new SecurityAuditService(
            new ThrowingServiceScopeFactory(),
            new HttpContextAccessor(),
            logger);
        var auth = fixture.CreateAuthService(failingAudit);

        var failedLogin = await auth.LoginAsync(new LoginDto { Email = user.Email!, Password = "WrongPass1!" });
        var registration = await auth.RegisterAsync(new RegisterDto
        {
            FirstName = "Fail",
            LastName = "Open",
            Email = "registered@example.edu",
            StudentNumber = "S-FAILOPEN",
            Department = "Computer Science",
            AcademicYear = "2026",
            Password = "ExamplePass123!",
            ConfirmPassword = "ExamplePass123!"
        }, ApiBaseUrl);

        Assert.False(failedLogin.Succeeded);
        Assert.True(failedLogin.Unauthorized);
        Assert.True(registration.Succeeded, registration.Error);
        Assert.NotEmpty(logger.Messages);
        Assert.All(logger.Messages, message =>
            Assert.DoesNotContain(ThrowingServiceScopeFactory.SecretMessage, message, StringComparison.OrdinalIgnoreCase));
    }

    private static void AssertNoSensitive(IEnumerable<SecurityAuditEntry> entries, params string[] sensitiveValues)
    {
        var fields = entries.SelectMany(entry => new[]
        {
            entry.EventType,
            entry.Outcome,
            entry.ReasonCode,
            entry.ActorUserId,
            entry.TargetUserId,
            entry.Provider,
            entry.MaskedIdentifier,
            entry.ResourceType,
            entry.ResourceId
        }).Where(value => value is not null).Select(value => value!).ToArray();

        foreach (var value in sensitiveValues.Where(value => !string.IsNullOrEmpty(value)))
            Assert.All(fields, field => Assert.DoesNotContain(value, field, StringComparison.OrdinalIgnoreCase));
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private static readonly JwtSettings Jwt = new()
        {
            Issuer = "CAPNEXAAPI.Tests",
            Audience = "CAPNEXA.Tests",
            Key = "test-signing-key-that-is-long-enough-for-hmac-sha256-0123456789",
            AccessTokenExpiresInMinutes = 15,
            RefreshTokenExpiresInDays = 7
        };

        private readonly SqliteConnection _connection;
        private readonly ServiceProvider _provider;
        private readonly IEmailSender _emailSender;
        private readonly ITokenService _tokens;

        public ApplicationDbContext Db { get; }
        public UserManager<ApplicationUser> Users { get; }
        public IRefreshTokenService RefreshTokens { get; }
        public RecordingSecurityAuditService Audit { get; } = new();
        public AuthService Auth { get; }
        public StudentProfileService Profiles { get; }
        public TeamService Teams { get; }
        public ProjectProposalService Proposals { get; }

        private Fixture(
            SqliteConnection connection,
            ServiceProvider provider,
            ApplicationDbContext db,
            IEmailSender emailSender,
            ITokenService tokens,
            IRefreshTokenService refreshTokens)
        {
            _connection = connection;
            _provider = provider;
            _emailSender = emailSender;
            _tokens = tokens;
            Db = db;
            Users = provider.GetRequiredService<UserManager<ApplicationUser>>();
            RefreshTokens = refreshTokens;

            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AppUrls:ApiBaseUrl"] = ApiBaseUrl
                })
                .Build();

            Auth = CreateAuthService(Audit);
            Profiles = new StudentProfileService(
                Users,
                new Repository<StudentProfile>(db),
                new Repository<Team>(db),
                new Repository<TeamMember>(db),
                new Repository<Project>(db),
                emailSender,
                refreshTokens,
                configuration,
                db,
                new Repository<AuditLog>(db),
                provider.GetRequiredService<ILogger<StudentProfileService>>(),
                Audit);
            Teams = new TeamService(
                new Repository<Team>(db),
                new Repository<TeamMember>(db),
                new Repository<StudentProfile>(db),
                db,
                new Repository<AuditLog>(db),
                Audit);
            Proposals = new ProjectProposalService(
                new Repository<Project>(db),
                new Repository<StudentProfile>(db),
                new Repository<TeamMember>(db),
                db,
                new Repository<AuditLog>(db),
                Audit);
        }

        public AuthService CreateAuthService(ISecurityAuditService audit)
            => new(
                Users,
                new Repository<StudentProfile>(Db),
                _emailSender,
                _tokens,
                RefreshTokens,
                audit);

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

            var users = provider.GetRequiredService<UserManager<ApplicationUser>>();
            var tokens = new TokenService(users, Options.Create(Jwt));
            var refreshTokens = new RefreshTokenService(
                new Repository<RefreshToken>(db), tokens, Options.Create(Jwt));

            return new Fixture(
                connection,
                provider,
                db,
                new NoopEmailSender(),
                tokens,
                refreshTokens);
        }

        public async Task EnsureRoleAsync(string roleName)
        {
            var roles = _provider.GetRequiredService<RoleManager<IdentityRole>>();
            if (await roles.RoleExistsAsync(roleName))
                return;

            Assert.True((await roles.CreateAsync(new IdentityRole(roleName))).Succeeded);
        }

        public async Task<ApplicationUser> CreateUserAsync(
            string email,
            bool withPassword = false,
            bool confirmed = true,
            bool active = true,
            bool withProfile = false)
        {
            await EnsureRoleAsync(CD.STUDENT_ROLE);
            var user = new ApplicationUser
            {
                Email = email,
                UserName = email,
                EmailConfirmed = confirmed,
                IsActive = active,
                FirstName = "Audit",
                LastName = "User",
                CreatedAt = DateTime.UtcNow
            };

            var result = withPassword
                ? await Users.CreateAsync(user, "CurrentPass1!")
                : await Users.CreateAsync(user);
            Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(error => error.Description)));
            Assert.True((await Users.AddToRoleAsync(user, CD.STUDENT_ROLE)).Succeeded);

            if (withProfile)
            {
                Db.StudentProfiles.Add(new StudentProfile
                {
                    UserId = user.Id,
                    StudentNumber = $"S-{Guid.NewGuid():N}",
                    Department = "Computer Science",
                    AcademicYear = "2026"
                });
                await Db.SaveChangesAsync();
            }

            return user;
        }

        public async Task ExpireRefreshTokenAsync(string rawToken)
        {
            var hash = Convert.ToHexString(
                System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(rawToken)))
                .ToLowerInvariant();
            var token = await Db.RefreshTokens.SingleAsync(item => item.TokenHash == hash);
            token.ExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1);
            await Db.SaveChangesAsync();
        }

        public async Task RevokeRefreshTokenAsync(string rawToken)
        {
            var hash = Convert.ToHexString(
                System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(rawToken)))
                .ToLowerInvariant();
            var token = await Db.RefreshTokens.SingleAsync(item => item.TokenHash == hash);
            token.RevokedAtUtc = DateTime.UtcNow;
            await Db.SaveChangesAsync();
        }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await _provider.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }

    private sealed class NoopEmailSender : IEmailSender
    {
        public Task SendEmailAsync(string email, string subject, string htmlMessage) => Task.CompletedTask;
    }
}
