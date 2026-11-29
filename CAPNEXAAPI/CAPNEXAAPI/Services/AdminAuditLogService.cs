using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.DTOs.Response;
using CAPNEXAAPI.Models;
using CAPNEXAAPI.Repositories;
using CAPNEXAAPI.Utils;
using Microsoft.EntityFrameworkCore;

namespace CAPNEXAAPI.Services;

public sealed class AdminAuditLogService : IAdminAuditLogService
{
    public const int MaximumPageSize = 100;

    private readonly IRepository<AuditLog> _auditLogs;
    private readonly IRepository<ApplicationUser> _users;

    public AdminAuditLogService(
        IRepository<AuditLog> auditLogs,
        IRepository<ApplicationUser> users)
    {
        _auditLogs = auditLogs;
        _users = users;
    }

    public async Task<AdminAuditLogResult<AdminAuditLogListDto>> GetLogsAsync(
        AdminAuditLogQueryDto query)
    {
        if (query.Page < 1 || query.PageSize < 1 || query.PageSize > MaximumPageSize)
            return Failure<AdminAuditLogListDto>(
                AdminAuditLogError.InvalidRequest,
                "invalid_pagination");

        var action = TrimOrNull(query.Action);
        if (action is not null && !AdminAuditLogActions.IsKnown(action))
            return Failure<AdminAuditLogListDto>(
                AdminAuditLogError.InvalidRequest,
                "invalid_action_filter");

        DateTime? from = query.From.HasValue ? ToUtc(query.From.Value) : null;
        DateTime? to = query.To.HasValue ? ToUtc(query.To.Value) : null;
        if (from.HasValue && to.HasValue && from.Value > to.Value)
            return Failure<AdminAuditLogListDto>(
                AdminAuditLogError.InvalidRequest,
                "invalid_date_range");

        var entityType = TrimOrNull(query.EntityType);
        var entityId = TrimOrNull(query.EntityId);
        var userId = TrimOrNull(query.UserId);

        var logs = _auditLogs.GetQueryable();

        if (action is not null)
            logs = logs.Where(log => log.Action == action);

        if (entityType is not null)
            logs = logs.Where(log => log.EntityName == entityType);

        if (entityId is not null)
            logs = logs.Where(log => log.EntityId == entityId);

        if (userId is not null)
            logs = logs.Where(log => log.UserId == userId);

        if (from.HasValue)
            logs = logs.Where(log => log.CreatedAt >= from.Value);

        if (to.HasValue)
            logs = logs.Where(log => log.CreatedAt <= to.Value);

        var totalCount = await logs.CountAsync();

        var rows = await (
            from log in logs
            join user in _users.GetQueryable()
                on log.UserId equals user.Id into userMatches
            from user in userMatches.DefaultIfEmpty()
            orderby log.CreatedAt descending, log.Id descending
            select new AuditLogRow(
                log.Id,
                log.Action,
                log.EntityName,
                log.EntityId,
                log.UserId,
                log.Description,
                log.CreatedAt,
                user.FirstName,
                user.LastName))
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        return Success(new AdminAuditLogListDto
        {
            Items = rows.Select(ToItem).ToArray(),
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize)
        });
    }

    public async Task<AdminAuditLogResult<AdminAuditLogItemDto>> GetLogAsync(int id)
    {
        var row = await (
            from log in _auditLogs.GetQueryable().Where(log => log.Id == id)
            join user in _users.GetQueryable()
                on log.UserId equals user.Id into userMatches
            from user in userMatches.DefaultIfEmpty()
            select new AuditLogRow(
                log.Id,
                log.Action,
                log.EntityName,
                log.EntityId,
                log.UserId,
                log.Description,
                log.CreatedAt,
                user.FirstName,
                user.LastName))
            .FirstOrDefaultAsync();

        if (row is null)
            return Failure<AdminAuditLogItemDto>(
                AdminAuditLogError.NotFound,
                "audit_log_not_found");

        return Success(ToItem(row));
    }

    public Task<AdminAuditLogResult<AdminAuditLogActionsDto>> GetActionsAsync()
    {
        var actions = AdminAuditLogActions.All
            .Select(item => new AdminAuditLogActionDto
            {
                Action = item.Action,
                Group = item.Group
            })
            .ToArray();

        return Task.FromResult(Success(new AdminAuditLogActionsDto
        {
            Actions = actions
        }));
    }

    private static AdminAuditLogItemDto ToItem(AuditLogRow row)
        => new()
        {
            Id = row.Id,
            Action = row.Action,
            EntityType = row.EntityName,
            EntityId = row.EntityId,
            UserId = row.UserId,
            ActorName = BuildActorName(row.FirstName, row.LastName),
            Description = row.Description,
            CreatedAt = row.CreatedAt
        };

    private static string? BuildActorName(string? firstName, string? lastName)
    {
        var parts = new[] { firstName, lastName }
            .Where(part => !string.IsNullOrWhiteSpace(part))
            .Select(part => part!.Trim())
            .ToArray();

        return parts.Length == 0 ? null : string.Join(" ", parts);
    }

    private static DateTime ToUtc(DateTime value)
        => value.Kind == DateTimeKind.Local
            ? value.ToUniversalTime()
            : DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static string? TrimOrNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static AdminAuditLogResult<T> Success<T>(T value)
        => new(value);

    private static AdminAuditLogResult<T> Failure<T>(
        AdminAuditLogError error,
        string code)
        => new(default, error, code);

    private sealed record AuditLogRow(
        int Id,
        string Action,
        string? EntityName,
        string? EntityId,
        string? UserId,
        string? Description,
        DateTime CreatedAt,
        string? FirstName,
        string? LastName);
}
