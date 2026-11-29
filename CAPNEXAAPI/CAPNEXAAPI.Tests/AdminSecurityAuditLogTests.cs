using System.Reflection;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using CAPNEXAAPI.Areas.Admin.Controllers;
using CAPNEXAAPI.DataAccess;
using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.DTOs.Response;
using CAPNEXAAPI.Models;
using CAPNEXAAPI.Repositories;
using CAPNEXAAPI.Services;
using CAPNEXAAPI.Utils;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace CAPNEXAAPI.Tests;

public sealed class AdminSecurityAuditLogTests
{
    private const string TestScheme = "Test";

    [Fact]
    public void Controller_IsAdminOnlyReadOnlyAndDoesNotExposeUserAgent()
    {
        var type = typeof(SecurityAuditLogsController);
        var authorize = Assert.Single(
            type.GetCustomAttributes(typeof(AuthorizeAttribute), false).Cast<AuthorizeAttribute>());
        Assert.Equal(CD.ADMIN_ROLE, authorize.Roles);
        Assert.Empty(type.GetCustomAttributes(typeof(AllowAnonymousAttribute), false));

        var actions = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var action = Assert.Single(actions);
        Assert.Equal("GetLogs", action.Name);
        Assert.NotNull(action.GetCustomAttribute<HttpGetAttribute>());
        Assert.Null(action.GetCustomAttribute<HttpPostAttribute>());
        Assert.Null(action.GetCustomAttribute<HttpPutAttribute>());
        Assert.Null(action.GetCustomAttribute<HttpDeleteAttribute>());

        var responseProperties = typeof(SecurityAuditLogListItemDto)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(property => property.Name)
            .ToArray();
        Assert.DoesNotContain("UserAgent", responseProperties);
    }

    [Fact]
    public async Task AdminRolePolicy_AllowsAdminButNotAnonymousOrStudent()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthentication();
        services.AddAuthorization();
        var provider = services.BuildServiceProvider();

        var policy = await AuthorizationPolicy.CombineAsync(
            provider.GetRequiredService<IAuthorizationPolicyProvider>(),
            new[] { new AuthorizeAttribute { Roles = CD.ADMIN_ROLE } });
        Assert.NotNull(policy);
        var authorization = provider.GetRequiredService<IAuthorizationService>();

        var anonymous = new ClaimsPrincipal(new ClaimsIdentity());
        var student = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.Role, CD.STUDENT_ROLE)], "test"));
        var admin = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.Role, CD.ADMIN_ROLE)], "test"));

        Assert.False((await authorization.AuthorizeAsync(anonymous, null, policy)).Succeeded);
        Assert.False((await authorization.AuthorizeAsync(student, null, policy)).Succeeded);
        Assert.True((await authorization.AuthorizeAsync(admin, null, policy)).Succeeded);
    }

    [Fact]
    public async Task AuthorizationResultHandler_RecordsRouteTemplateButNotRawUrlOrQuery()
    {
        var audit = new RecordingSecurityAuditService();
        var handler = new SecurityAuditAuthorizationResultHandler(audit);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthentication(TestScheme)
            .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(TestScheme, _ => { });
        await using var servicesProvider = services.BuildServiceProvider();

        var context = new DefaultHttpContext { RequestServices = servicesProvider };
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "student-1")], "test"));
        context.Request.Path = "/api/Admin/Students/student-1/profile";
        context.Request.QueryString = new QueryString("?token=do-not-store");
        context.SetEndpoint(new RouteEndpoint(
            _ => Task.CompletedTask,
            RoutePatternFactory.Parse("api/Admin/Students/{userId}/profile"),
            0,
            EndpointMetadataCollection.Empty,
            "test"));

        var nextCalled = false;
        await handler.HandleAsync(
            _ => { nextCalled = true; return Task.CompletedTask; },
            context,
            new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build(),
            PolicyAuthorizationResult.Forbid());

        Assert.False(nextCalled);
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
        var entry = Assert.Single(audit.Entries);
        Assert.Equal(SecurityAuditEvents.UnauthorizedResourceAccess, entry.EventType);
        Assert.Equal(SecurityAuditReasons.RoleAuthorizationFailed, entry.ReasonCode);
        Assert.Equal("api/Admin/Students/{userId}/profile", entry.ResourceId);
        Assert.Equal("student-1", entry.ActorUserId);
        Assert.DoesNotContain("do-not-store", entry.ResourceId ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Query_FiltersValidatesAndOrdersNewestFirst()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var provider = new ServiceCollection()
            .AddLogging()
            .AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection))
            .BuildServiceProvider();
        var db = provider.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureCreatedAsync();

        var baseTime = new DateTime(2026, 11, 29, 10, 0, 0, DateTimeKind.Utc);
        db.SecurityAuditLogs.AddRange(
            NewLog(baseTime, SecurityAuditEvents.LoginSucceeded, SecurityAuditOutcomes.Success, "user-1", null, SecurityAuditProviders.Password, "198.51.100.1"),
            NewLog(baseTime.AddMinutes(2), SecurityAuditEvents.LoginFailed, SecurityAuditOutcomes.Failure, null, "user-2", SecurityAuditProviders.Password, "198.51.100.2"),
            NewLog(baseTime.AddMinutes(4), SecurityAuditEvents.GitHubLoginSucceeded, SecurityAuditOutcomes.Success, "user-3", null, SecurityAuditProviders.GitHub, "198.51.100.3"));
        await db.SaveChangesAsync();

        var service = new AdminSecurityAuditLogService(new Repository<SecurityAuditLog>(db));
        var controller = new SecurityAuditLogsController(service);

        var all = await service.GetLogsAsync(new SecurityAuditLogQueryDto());
        Assert.True(all.Succeeded);
        Assert.Equal(3, all.Value!.TotalCount);
        Assert.Equal(SecurityAuditEvents.GitHubLoginSucceeded, all.Value.Items[0].EventType);

        var filtered = await service.GetLogsAsync(new SecurityAuditLogQueryDto
        {
            EventType = "loginfailed",
            Outcome = "failure",
            Provider = "password",
            UserId = "user-2",
            From = baseTime,
            To = baseTime.AddMinutes(3)
        });
        Assert.True(filtered.Succeeded);
        var item = Assert.Single(filtered.Value!.Items);
        Assert.Equal(SecurityAuditEvents.LoginFailed, item.EventType);
        Assert.Equal("198.51.100.2", item.IpAddress);
        Assert.Equal(SecurityAuditReasons.InvalidCredentials, item.ReasonCode);

        var paged = await service.GetLogsAsync(new SecurityAuditLogQueryDto { Page = 2, PageSize = 2 });
        Assert.Single(paged.Value!.Items);
        Assert.Equal(2, paged.Value.TotalPages);

        Assert.Equal("invalid_pagination", (await service.GetLogsAsync(new SecurityAuditLogQueryDto { Page = 0 })).ErrorCode);
        Assert.Equal("invalid_event_type", (await service.GetLogsAsync(new SecurityAuditLogQueryDto { EventType = "Unknown" })).ErrorCode);
        Assert.Equal("invalid_outcome", (await service.GetLogsAsync(new SecurityAuditLogQueryDto { Outcome = "Maybe" })).ErrorCode);
        Assert.Equal("invalid_provider", (await service.GetLogsAsync(new SecurityAuditLogQueryDto { Provider = "Twitter" })).ErrorCode);
        Assert.Equal("invalid_date_range", (await service.GetLogsAsync(new SecurityAuditLogQueryDto
        {
            From = baseTime.AddDays(1),
            To = baseTime
        })).ErrorCode);

        var badRequest = await controller.GetLogs(new SecurityAuditLogQueryDto { EventType = "Unknown" });
        var problem = Assert.IsType<BadRequestObjectResult>(badRequest);
        Assert.Contains("invalid_event_type", problem.Value!.ToString(), StringComparison.Ordinal);

        var ok = Assert.IsType<OkObjectResult>(await controller.GetLogs(new SecurityAuditLogQueryDto()));
        var json = JsonSerializer.Serialize(ok.Value, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.DoesNotContain("correlationId", json, StringComparison.OrdinalIgnoreCase);
        using var document = JsonDocument.Parse(json);
        foreach (var row in document.RootElement.GetProperty("items").EnumerateArray())
            Assert.False(row.TryGetProperty("correlationId", out _));
    }

    [Fact]
    public async Task EntityAndEfModel_HaveNoCorrelationIdColumn()
    {
        Assert.Null(typeof(SecurityAuditLog)
            .GetProperty("CorrelationId", BindingFlags.Public | BindingFlags.Instance));

        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var provider = new ServiceCollection()
            .AddLogging()
            .AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection))
            .BuildServiceProvider();
        var db = provider.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureCreatedAsync();

        var entityType = db.Model.FindEntityType(typeof(SecurityAuditLog));
        Assert.NotNull(entityType);
        Assert.Null(entityType!.FindProperty("CorrelationId"));
        Assert.DoesNotContain("correlationid", entityType.GetProperties()
            .Select(property => property.Name.ToLowerInvariant()));

        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA table_info('SecurityAuditLogs');";
        using var reader = await command.ExecuteReaderAsync();
        var columns = new List<string>();
        while (await reader.ReadAsync())
            columns.Add(reader.GetString(1).ToLowerInvariant());
        Assert.DoesNotContain("correlationid", columns);
    }

    private static SecurityAuditLog NewLog(
        DateTime createdAtUtc,
        string eventType,
        string outcome,
        string? actorUserId,
        string? targetUserId,
        string? provider,
        string? ipAddress)
        => new()
        {
            CreatedAtUtc = createdAtUtc,
            EventType = eventType,
            Outcome = outcome,
            ReasonCode = SecurityAuditReasons.InvalidCredentials,
            ActorUserId = actorUserId,
            TargetUserId = targetUserId,
            Provider = provider,
            MaskedIdentifier = "a***@example.edu",
            IpAddress = ipAddress,
            UserAgent = "do-not-return"
        };

    private sealed class TestAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public TestAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder)
            : base(options, logger, encoder)
        {
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
            => Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(Context.User, Scheme.Name)));

        protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
    }
}
