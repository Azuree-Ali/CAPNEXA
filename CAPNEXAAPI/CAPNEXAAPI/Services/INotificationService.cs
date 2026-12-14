using CAPNEXAAPI.DTOs.Response;

namespace CAPNEXAAPI.Services;

public interface INotificationService
{
    Task<NotificationPageDto> GetForUserAsync(
        string userId,
        int page = 1,
        int pageSize = 20,
        bool unreadOnly = false,
        CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(string userId, CancellationToken cancellationToken = default);
    Task<bool> MarkAsReadAsync(string userId, int notificationId, CancellationToken cancellationToken = default);
    Task<int> MarkAllAsReadAsync(string userId, CancellationToken cancellationToken = default);
    Task<NotificationDto> CreateAndPublishAsync(CreateNotificationCommand notification, CancellationToken cancellationToken = default);
}

public sealed record CreateNotificationCommand(
    string UserId,
    string Type,
    string Title,
    string? Message = null,
    string? ResourceType = null,
    int? ResourceId = null);
