using System.Reflection;
using CAPNEXAAPI.DataAccess;
using CAPNEXAAPI.Models;
using CAPNEXAAPI.Services;
using CAPNEXAAPI.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace CAPNEXAAPI.Tests;

public sealed class SecurityAuditServiceTests
{
    [Fact]
    public void MaskEmail_KeepsOnlyFirstCharacterAndDomain()
    {
        Assert.Equal("a***@example.edu", SecurityIdentifierMasker.MaskEmail("alice.smith@example.edu"));
        Assert.Null(SecurityIdentifierMasker.MaskEmail(null));
        Assert.Equal("a***", SecurityIdentifierMasker.MaskEmail("alice"));
    }

    [Fact]
    public async Task RecordAsync_PersistsContextMetadataAndNeverStoresRawIdentifier()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        await using var provider = new ServiceCollection()
            .AddLogging()
            .AddHttpContextAccessor()
            .AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection))
            .AddSingleton<ISecurityAuditService, SecurityAuditService>()
            .BuildServiceProvider();

        await using (var setupScope = provider.CreateAsyncScope())
        {
            var setupDb = setupScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await setupDb.Database.EnsureCreatedAsync();
        }

        var accessor = provider.GetRequiredService<IHttpContextAccessor>();
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("198.51.100.7");
        context.Request.Headers.UserAgent = "TestAgent/1.0";
        context.TraceIdentifier = "corr-123";
        accessor.HttpContext = context;

        const string rawEmail = "alice.smith@example.edu";
        const string rawToken = "refresh-token-secret";
        const string rawPassword = "ExamplePass123!";

        await provider.GetRequiredService<ISecurityAuditService>().RecordAsync(new SecurityAuditEntry
        {
            EventType = SecurityAuditEvents.LoginSucceeded,
            Outcome = SecurityAuditOutcomes.Success,
            ReasonCode = null,
            ActorUserId = "user-1",
            TargetUserId = "user-1",
            Provider = SecurityAuditProviders.Password,
            MaskedIdentifier = SecurityIdentifierMasker.MaskEmail(rawEmail),
            ResourceType = null,
            ResourceId = null
        });

        await using var scope = provider.CreateAsyncScope();
        var stored = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>()
            .SecurityAuditLogs.AsNoTracking()
            .SingleAsync();

        Assert.Equal(SecurityAuditEvents.LoginSucceeded, stored.EventType);
        Assert.Equal(SecurityAuditOutcomes.Success, stored.Outcome);
        Assert.Equal("user-1", stored.ActorUserId);
        Assert.Equal("a***@example.edu", stored.MaskedIdentifier);
        Assert.Equal("198.51.100.7", stored.IpAddress);
        Assert.Equal("TestAgent/1.0", stored.UserAgent);
        Assert.Equal("corr-123", stored.CorrelationId);
        AssertNotSensitive(stored, rawEmail, rawToken, rawPassword);
    }

    [Fact]
    public async Task RecordAsync_FailsOpenAndLogsOnlyEventAndExceptionType()
    {
        var logger = new CapturingLogger<SecurityAuditService>();
        var service = new SecurityAuditService(
            new ThrowingServiceScopeFactory(),
            new HttpContextAccessor(),
            logger);

        await service.RecordAsync(new SecurityAuditEntry
        {
            EventType = SecurityAuditEvents.LoginFailed,
            Outcome = SecurityAuditOutcomes.Failure,
            ReasonCode = SecurityAuditReasons.InvalidCredentials,
            MaskedIdentifier = "a***@example.edu"
        });

        var message = Assert.Single(logger.Messages);
        Assert.Contains(SecurityAuditEvents.LoginFailed, message, StringComparison.Ordinal);
        Assert.Contains(nameof(InvalidOperationException), message, StringComparison.Ordinal);
        Assert.DoesNotContain(ThrowingServiceScopeFactory.SecretMessage, message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("a***@example.edu", message, StringComparison.OrdinalIgnoreCase);
    }

    private static void AssertNotSensitive(SecurityAuditLog log, params string[] sensitiveValues)
    {
        var fields = typeof(SecurityAuditLog)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.PropertyType == typeof(string))
            .Select(property => property.GetValue(log)?.ToString() ?? string.Empty)
            .ToArray();

        foreach (var value in sensitiveValues)
            Assert.All(fields, field => Assert.DoesNotContain(value, field, StringComparison.OrdinalIgnoreCase));
    }
}
