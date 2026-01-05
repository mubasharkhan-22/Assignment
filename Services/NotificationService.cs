using Assignment.Data;
using Assignment.Hubs;
using Assignment.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace Assignment.Services
{
    public class NotificationService : INotificationService
    {
        private readonly ApplicationDbContext _context;
        private readonly IHubContext<NotificationHub> _hubContext;

        public NotificationService(ApplicationDbContext context, IHubContext<NotificationHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }

        public async Task SendNotification(string userId, string message, int? applicationId = null)
        {
            var notification = new Notification
            {
                ReceiverId = userId,
                Message = message,
                NDCApplicationId = applicationId,
                CreatedAt = DateTime.Now,
                IsRead = false
            };

            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            var unreadCount = await GetUnreadCount(userId);
            
            await _hubContext.Clients.User(userId).SendAsync("ReceiveNotification", message, unreadCount);
        }

        public async Task<int> GetUnreadCount(string userId)
        {
            return await _context.Notifications.CountAsync(n => n.ReceiverId == userId && !n.IsRead);
        }

        public async Task MarkAsRead(string userId)
        {
            var unread = await _context.Notifications
                .Where(n => n.ReceiverId == userId && !n.IsRead)
                .ToListAsync();

            foreach (var n in unread)
            {
                n.IsRead = true;
            }

            await _context.SaveChangesAsync();
        }
    }
}
