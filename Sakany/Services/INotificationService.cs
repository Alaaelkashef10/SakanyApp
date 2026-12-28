using Sakany.Models;

namespace Sakany.Services
{
    public interface INotificationService
    {
        Task CreateAsync(string userId, string title, string body);
        Task<List<Notification>> GetUserNotificationsAsync(string userId);
        Task MarkReadAsync(string id, string userId);
        Task MarkAllReadAsync(string userId);
        Task<Notification?> GetByIdAsync(string id, bool includeUser = false);
        Task<List<User>> GetUsersAsync();
        Task CreateAsync(Notification notification);
        Task UpdateAsync(Notification notification);
        Task DeleteAsync(string id, string userId);
        Task ClearAllAsync(string userId);
        Task<int> GetUnreadCountAsync(string userId);
        bool Exists(string id);
    }
}
