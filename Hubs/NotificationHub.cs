using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;

namespace Assignment.Hubs
{
    public class NotificationHub : Hub
    {
        public async Task SendNotification(string userEmail, string message)
        {
            await Clients.User(userEmail).SendAsync("ReceiveNotification", message);
        }
    }
}
