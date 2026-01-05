using System.Threading.Tasks;

namespace Assignment.Services
{
    public interface INotificationService
    {
        Task SendNotification(string userId, string message, int? applicationId = null);
        Task<int> GetUnreadCount(string userId);
        Task MarkAsRead(string userId);
    }
}
