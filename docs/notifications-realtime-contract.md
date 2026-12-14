# Shared notification foundation

This branch adds the shared notification plumbing used by both Student and Admin API workflows. It does not add Student/Admin event producers; each feature branch should call `INotificationService.CreateAndPublishAsync` after its business change has been saved.

## Shared delivery contract

- SignalR hub: `GET /hubs/notifications` (authenticated JWT connection).
- Server-to-client event: `notificationReceived`.
- The server routes events to the recipient's authenticated `UserId`. The client must not choose or send a recipient ID.
- The notification is saved first. A failed real-time delivery is logged, while the saved notification remains available through REST.
- REST routes are role-agnostic and return only the authenticated caller's own records:
  - `GET /api/Notifications?page=1&pageSize=20&unreadOnly=false`
  - `GET /api/Notifications/unread-count`
  - `PATCH /api/Notifications/{notificationId}/read`
  - `PATCH /api/Notifications/read-all`

## SignalR payload

The `notificationReceived` event carries the same shape returned by the list endpoint:

```json
{
  "id": 42,
  "type": "submission.received",
  "title": "New milestone submission",
  "message": "A student submitted version 2.",
  "createdAtUtc": "2026-12-15T12:30:00Z",
  "isRead": false,
  "resourceType": "submission",
  "resourceId": 42
}
```

Use stable event types such as `proposal.approved`, `proposal.rejected`, `project.supervisor-assigned`, and `submission.received`. Keep recipient selection in the workflow service that knows the business context.

## Creating a notification from a workflow

Inject `INotificationService` into the Student or Admin application service and call it after the business update has committed:

```csharp
await _notifications.CreateAndPublishAsync(new CreateNotificationCommand(
    UserId: recipientUserId,
    Type: "submission.received",
    Title: "New milestone submission",
    Message: "A student submitted a milestone file.",
    ResourceType: "submission",
    ResourceId: submissionId), cancellationToken);
```

For team-wide events, create one notification per recipient user. Do not accept recipient IDs from a public API request and do not insert notification rows directly from controllers.

## Client behavior

Connect to `/hubs/notifications` with the current access token and listen for `notificationReceived`. On initial load and after reconnect, fetch the REST list and unread count to catch up on notifications sent while offline. Use REST to mark items read. SignalR delivery is best-effort, not a durable queue.
