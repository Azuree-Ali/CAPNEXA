using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace CAPNEXAAPI.Realtime;

[Authorize]
public sealed class NotificationsHub : Hub
{
    public const string NotificationReceivedEvent = "notificationReceived";
}
