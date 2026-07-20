using Microsoft.AspNetCore.SignalR;

namespace DigiTask.Infrastructure.Hubs
{
    public class NotificationHub : Hub
    {
        public override async Task OnConnectedAsync()
        {
            await base.OnConnectedAsync();
        }

        public async Task JoinUserGroup(
            string role,
            int userId)
        {
            var groupName = $"{role}_{userId}";

            await Groups.AddToGroupAsync(
                Context.ConnectionId,
                groupName);
        }
    }
}