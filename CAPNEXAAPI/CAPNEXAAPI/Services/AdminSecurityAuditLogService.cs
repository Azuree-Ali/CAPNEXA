using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.DTOs.Response;
using CAPNEXAAPI.Models;
using CAPNEXAAPI.Repositories;
using CAPNEXAAPI.Utils;
using Microsoft.EntityFrameworkCore;

namespace CAPNEXAAPI.Services;

public sealed class AdminSecurityAuditLogService : IAdminSecurityAuditLogService
{
    public const int MaximumPageSize = 100;

    private readonly IRepository<SecurityAuditLog> _securityAuditLogs;

    public AdminSecurityAuditLogService(IRepository<SecurityAuditLog> securityAuditLogs)
    {
        _securityAuditLogs = securityAuditLogs;
    }

    public async Task<AdminSecurityAuditResult<SecurityAuditLogListDto>> GetLogsAsync(SecurityAuditLogQueryDto query)
    {
        if (query.Page < 1 || query.PageSize < 1 || query.PageSize > MaximumPageSize)
            return Failure<SecurityAuditLogListDto>("invalid_pagination");

        var eventType = MatchAllowed(query.EventType, SecurityAuditEvents.All);
        if (!string.IsNullOrWhiteSpace(query.EventType) && eventType is null)
            return Failure<SecurityAuditLogListDto>("invalid_event_type");

        var outcome = MatchAllowed(query.Outcome, SecurityAuditOutcomes.All);
        if (!string.IsNullOrWhiteSpace(query.Outcome) && outcome is null)
            return Failure<SecurityAuditLogListDto>("invalid_outcome");

        var provider = MatchAllowed(query.Provider, SecurityAuditProviders.All);
        if (!string.IsNullOrWhiteSpace(query.Provider) && provider is null)
            return Failure<SecurityAuditLogListDto>("invalid_provider");

        var from = AsUtc(query.From);
        var to = AsUtc(query.To);
        if (from.HasValue && to.HasValue && from > to)
            return Failure<SecurityAuditLogListDto>("invalid_date_range");

        var logs = _securityAuditLogs.GetQueryable();

        if (eventType is not null)
            logs = logs.Where(log => log.EventType == eventType);
        if (outcome is not null)
            logs = logs.Where(log => log.Outcome == outcome);
        if (provider is not null)
            logs = logs.Where(log => log.Provider == provider);
        if (!string.IsNullOrWhiteSpace(query.UserId))
        {
            var userId = query.UserId.Trim();
            logs = logs.Where(log => log.ActorUserId == userId || log.TargetUserId == userId);
        }
        if (from.HasValue)
            logs = logs.Where(log => log.CreatedAtUtc >= from.Value);
        if (to.HasValue)
            logs = logs.Where(log => log.CreatedAtUtc <= to.Value);

        var totalCount = await logs.CountAsync();
        var skip = (long)(query.Page - 1) * query.PageSize;

        var rows = await logs
            .OrderByDescending(log => log.CreatedAtUtc)
            .ThenByDescending(log => log.Id)
            .Skip(skip > int.MaxValue ? int.MaxValue : (int)skip)
            .Take(query.PageSize)
            .Select(log => new SecurityAuditLogListItemDto
            {
                Id = log.Id,
                CreatedAtUtc = log.CreatedAtUtc,
                EventType = log.EventType,
                Outcome = log.Outcome,
                ReasonCode = log.ReasonCode,
                Provider = log.Provider,
                ActorUserId = log.ActorUserId,
                TargetUserId = log.TargetUserId,
                MaskedIdentifier = log.MaskedIdentifier,
                IpAddress = log.IpAddress,
                ResourceType = log.ResourceType,
                ResourceId = log.ResourceId,
                CorrelationId = log.CorrelationId
            })
            .ToListAsync();

        return new(new SecurityAuditLogListDto
        {
            Items = rows,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount,
            TotalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)query.PageSize)
        });
    }

    private static string? MatchAllowed(string? value, string[] allowed)
        => string.IsNullOrWhiteSpace(value)
            ? null
            : allowed.FirstOrDefault(item => string.Equals(item, value.Trim(), StringComparison.OrdinalIgnoreCase));

    private static DateTime? AsUtc(DateTime? value)
        => value?.Kind switch
        {
            null => null,
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value!.Value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value!.Value, DateTimeKind.Utc)
        };

    private static AdminSecurityAuditResult<T> Failure<T>(string code)
        => new(default, AdminSecurityAuditError.InvalidRequest, code);
}
