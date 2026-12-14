using System.Security.Claims;
using CAPNEXAAPI.DTOs.Response;
using CAPNEXAAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CAPNEXAAPI.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class NotificationsController : ControllerBase
{
    private readonly INotificationService _notifications;

    public NotificationsController(INotificationService notifications)
        => _notifications = notifications;

    [HttpGet]
    [ProducesResponseType<NotificationPageDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool unreadOnly = false,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();

        return Ok(await _notifications.GetForUserAsync(userId, page, pageSize, unreadOnly, cancellationToken));
    }

    [HttpGet("unread-count")]
    [ProducesResponseType<NotificationUnreadCountDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();

        return Ok(new NotificationUnreadCountDto
        {
            UnreadCount = await _notifications.GetUnreadCountAsync(userId, cancellationToken)
        });
    }

    [HttpPatch("{notificationId:int}/read")]
    public async Task<IActionResult> MarkAsRead(int notificationId, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();

        return await _notifications.MarkAsReadAsync(userId, notificationId, cancellationToken)
            ? NoContent()
            : NotFound(new { code = "notification_not_found", message = "The notification was not found." });
    }

    [HttpPatch("read-all")]
    [ProducesResponseType<NotificationReadAllDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();

        return Ok(new NotificationReadAllDto
        {
            UpdatedCount = await _notifications.MarkAllAsReadAsync(userId, cancellationToken)
        });
    }

    private string? GetUserId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return string.IsNullOrWhiteSpace(userId) ? null : userId;
    }
}
