using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace LabLedger.Hubs;

[Authorize(Roles = "Admin")]
public  class AdminNotificationHub : Hub
{
}