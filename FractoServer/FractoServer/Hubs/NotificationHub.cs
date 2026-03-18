using Microsoft.AspNetCore.SignalR;

namespace FractoServer.Hubs
{
    public class NotificationHub : Hub
    {
        // Hub methods if needed for two-way communication
        // For now, we'll mostly use it to push from controllers
        
        public async Task JoinUserGroup(string userId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, "User_" + userId);
        }

        public async Task JoinAdminGroup()
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, "Admins");
        }
    }
}
