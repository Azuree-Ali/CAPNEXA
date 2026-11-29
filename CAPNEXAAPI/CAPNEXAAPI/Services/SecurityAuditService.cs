using CAPNEXAAPI.DataAccess;
using CAPNEXAAPI.Models;
using Microsoft.AspNetCore.Http;

namespace CAPNEXAAPI.Services;

public sealed class SecurityAuditService : ISecurityAuditService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<SecurityAuditService> _logger;

    public SecurityAuditService(
        IServiceScopeFactory scopeFactory,
        IHttpContextAccessor httpContextAccessor,
        ILogger<SecurityAuditService> logger)
    {
        _scopeFactory = scopeFactory;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    public async Task RecordAsync(SecurityAuditEntry entry)
    {
        try
        {
            var httpContext = _httpContextAccessor.HttpContext;

            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            db.SecurityAuditLogs.Add(new SecurityAuditLog
            {
                CreatedAtUtc = DateTime.UtcNow,
                EventType = Truncate(entry.EventType, 100) ?? string.Empty,
                Outcome = Truncate(entry.Outcome, 20) ?? string.Empty,
                ReasonCode = Truncate(entry.ReasonCode, 100),
                ActorUserId = Truncate(entry.ActorUserId, 450),
                TargetUserId = Truncate(entry.TargetUserId, 450),
                Provider = Truncate(entry.Provider, 50),
                MaskedIdentifier = Truncate(entry.MaskedIdentifier, 320),
                IpAddress = Truncate(httpContext?.Connection.RemoteIpAddress?.ToString(), 64),
                UserAgent = Truncate(httpContext?.Request.Headers.UserAgent.ToString(), 512),
                CorrelationId = Truncate(httpContext?.TraceIdentifier, 128),
                ResourceType = Truncate(entry.ResourceType, 100),
                ResourceId = Truncate(entry.ResourceId, 100)
            });

            await db.SaveChangesAsync(CancellationToken.None);
        }
        catch (Exception exception)
        {
            // Fail open. Never log exception messages: they can contain tokens,
            // confirmation links, connection strings, or other sensitive values.
            _logger.LogWarning(
                "Security audit write failed. EventType={EventType}, ExceptionType={ExceptionType}",
                entry.EventType,
                exception.GetType().Name);
        }
    }

    private static string? Truncate(string? value, int maximumLength)
        => string.IsNullOrEmpty(value)
            ? null
            : value.Length <= maximumLength ? value : value[..maximumLength];
}
