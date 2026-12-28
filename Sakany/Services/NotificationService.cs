using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;

namespace Sakany.Services
{
    public class NotificationService : INotificationService
    {
        private readonly SakanyDbContext _context;

        public NotificationService(SakanyDbContext context)
        {
            _context = context;
        }

        public async Task CreateAsync(string userId, string title, string body)
        {
            var notification = new Notification
            {
                UserID = userId,
                Title = title,
                Body = body,
                IsRead = false,
                CreatedAt = DateTime.Now
            };

            _context.Notification.Add(notification);
            await _context.SaveChangesAsync();
        }

        public async Task<List<Notification>> GetUserNotificationsAsync(string userId)
        {
            return await _context.Notification
                .Where(n => n.UserID == userId)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();
        }

        public async Task MarkReadAsync(string id, string userId)
        {
            var notification = await _context.Notification
                .FirstOrDefaultAsync(x => x.ID == id && x.UserID == userId);
            if (notification != null)
            {
                notification.IsRead = true;
                await _context.SaveChangesAsync();
            }
        }

        public async Task MarkAllReadAsync(string userId)
        {
            var list = await _context.Notification
                .Where(n => n.UserID == userId && !n.IsRead)
                .ToListAsync();
            list.ForEach(n => n.IsRead = true);
            await _context.SaveChangesAsync();
        }

        public async Task<Notification?> GetByIdAsync(string id, bool includeUser = false)
        {
            if (includeUser)
            {
                return await _context.Notification
                    .Include(n => n.User)
                    .FirstOrDefaultAsync(m => m.ID == id);
            }

            return await _context.Notification.FindAsync(id);
        }

        public async Task<List<User>> GetUsersAsync()
        {
            return await _context.User.ToListAsync();
        }

        public async Task CreateAsync(Notification notification)
        {
            _context.Add(notification);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Notification notification)
        {
            _context.Update(notification);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(string id, string userId)
        {
            var notification = await _context.Notification
                .FirstOrDefaultAsync(x => x.ID == id && x.UserID == userId);
            if (notification != null)
            {
                _context.Notification.Remove(notification);
                await _context.SaveChangesAsync();
            }
        }

        public async Task ClearAllAsync(string userId)
        {
            var all = await _context.Notification
                .Where(n => n.UserID == userId)
                .ToListAsync();
            _context.Notification.RemoveRange(all);
            await _context.SaveChangesAsync();
        }

        public async Task<int> GetUnreadCountAsync(string userId)
        {
            return await _context.Notification
                .CountAsync(n => n.UserID == userId && !n.IsRead);
        }

        public bool Exists(string id)
        {
            return _context.Notification.Any(e => e.ID == id);
        }
    }
}
