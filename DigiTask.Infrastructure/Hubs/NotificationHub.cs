using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;


namespace DigiTask.Infrastructure.Hubs
    {
        public class NotificationHub : Hub
        {
            public override async Task OnConnectedAsync()
            {
                await base.OnConnectedAsync();
            }

            public async Task JoinUserGroup(string userId)
            {
                await Groups.AddToGroupAsync(
                    Context.ConnectionId,
                    userId);
            }
        }
    }

