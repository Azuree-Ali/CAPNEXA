using CAPNEXAAPI.DataAccess;
using CAPNEXAAPI.DTOs.Response;
using CAPNEXAAPI.Models;
using CAPNEXAAPI.Realtime;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace CAPNEXAAPI.Services;

public sealed class NotificationService : INotificationService
{
    private const int MaximumPageSize = 100;
    private readonly ApplicationDbContext _db;
    private readonly IHubContext<NotificationsHub> _hub;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        ApplicationDbContext db,
        IHubContext<NotificationsHub> hub,
        ILogger<NotificationService> logger)
    {
        _db = db;
        _hub = hub;
        _logger = logger;
    }

    public async Task<NotificationPageDto> GetForUserAsync(
        string userId,
        int page = 1,
        int pageSize = 20,
        bool unreadOnly = false,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaximumPageSize);

        var query = _db.Notifications.AsNoTracking().Where(item => item.UserId == userId);
        if (unreadOnly)
            query = query.Where(item => !item.IsRead);

        var totalCount = await query.CountAsync(cancellationToken);
        var notifications = await query
            .OrderByDescending(item => item.CreatedAt)
            .ThenByDescending(item => item.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToArrayAsync(cancellationToken);
        var items = notifications.Select(ToDto).ToArray();

        return new NotificationPageDto
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public Task<int> GetUnreadCountAsync(string userId, CancellationToken cancellationToken = default)
        => _db.Notifications.CountAsync(item => item.UserId == userId && !item.IsRead, cancellationToken);

    public async Task<bool> MarkAsReadAsync(string userId, int notificationId, CancellationToken cancellationToken = default)
    {
        var notification = await _db.Notifications
            .FirstOrDefaultAsync(item => item.Id == notificationId && item.UserId == userId, cancellationToken);
        if (notification is null)
            return false;

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            await _db.SaveChangesAsync(cancellationToken);
        }

        return true;
    }

    public Task<int> MarkAllAsReadAsync(string userId, CancellationToken cancellationToken = default)
        => _db.Notifications
            .Where(item => item.UserId == userId && !item.IsRead)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.IsRead, true), cancellationToken);

    public async Task<NotificationDto> CreateAndPublishAsync(
        CreateNotificationCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
            throw new ArgumentException("A recipient user ID is required.", nameof(command));
        if (string.IsNullOrWhiteSpace(command.Type))
            throw new ArgumentException("A notification type is required.", nameof(command));
        if (string.IsNullOrWhiteSpace(command.Title) || command.Title.Length > 200)
            throw new ArgumentException("A notification title between 1 and 200 characters is required.", nameof(command));
        if (command.ResourceType?.Length > 100)
            throw new ArgumentException("Resource type cannot exceed 100 characters.", nameof(command));

        var notification = new Notification
        {
            UserId = command.UserId,
            Type = command.Type.Trim(),
            Title = command.Title.Trim(),
            Message = command.Message,
            ResourceType = command.ResourceType?.Trim(),
            ResourceId = command.ResourceId,
            CreatedAt = DateTime.UtcNow
        };

        _db.Notifications.Add(notification);
        await _db.SaveChangesAsync(cancellationToken);

        var dto = ToDto(notification);
        try
        {
            await _hub.Clients.User(command.UserId).SendAsync(
                NotificationsHub.NotificationReceivedEvent,
                dto,
                CancellationToken.None);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception,
                "Notification {NotificationId} was saved, but its SignalR event could not be delivered to user {UserId}.",
                notification.Id,
                command.UserId);
        }

        return dto;
    }

    private static NotificationDto ToDto(Notification notification)
        => new()
        {
            Id = notification.Id,
            Type = notification.Type,
            Title = notification.Title,
            Message = notification.Message,
            CreatedAtUtc = DateTime.SpecifyKind(notification.CreatedAt, DateTimeKind.Utc),
            IsRead = notification.IsRead,
            ResourceType = notification.ResourceType,
            ResourceId = notification.ResourceId
        };
}
