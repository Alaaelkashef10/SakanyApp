using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;

namespace Sakany.Services
{
    public class MessageService : IMessageService
    {
        private readonly SakanyDbContext _context;

        public MessageService(SakanyDbContext context)
        {
            _context = context;
        }

        public async Task<List<MessageThread>> GetThreadsAsync(string userId)
        {
            var allMessages = await _context.Message
                .Include(m => m.Property)
                .Include(m => m.Receiver)
                .Include(m => m.Sender)
                .Where(m => m.SenderID == userId || m.ReceiverID == userId)
                .OrderByDescending(m => m.Date)
                .ToListAsync();

            return allMessages
                .GroupBy(m => new
                {
                    m.PropertyID,
                    OtherID = m.SenderID == userId ? m.ReceiverID : m.SenderID
                })
                .Select(g =>
                {
                    var last = g.First();
                    return new MessageThread
                    {
                        Property = last.Property,
                        OtherUser = last.SenderID == userId ? last.Receiver : last.Sender,
                        LastMessage = last,
                        UnreadCount = g.Count(m => m.ReceiverID == userId && !m.IsRead)
                    };
                })
                .ToList();
        }

        public async Task<(Property? Property, User? OtherUser, List<Message> Messages)> GetConversationAsync(
            string userId, string propertyId, string otherUserId)
        {
            var property = await _context.Property.Include(p => p.Owner).FirstOrDefaultAsync(p => p.ID == propertyId);
            var otherUser = await _context.User.FindAsync(otherUserId);
            if (property == null || otherUser == null)
                return (property, otherUser, new List<Message>());

            var unread = await _context.Message
                .Where(m => m.PropertyID == propertyId && m.SenderID == otherUserId &&
                            m.ReceiverID == userId && !m.IsRead)
                .ToListAsync();
            unread.ForEach(m => m.IsRead = true);
            if (unread.Any()) await _context.SaveChangesAsync();

            var messages = await _context.Message
                .Include(m => m.Sender)
                .Where(m => m.PropertyID == propertyId &&
                            ((m.SenderID == userId && m.ReceiverID == otherUserId) ||
                             (m.SenderID == otherUserId && m.ReceiverID == userId)))
                .OrderBy(m => m.Date)
                .ToListAsync();

            return (property, otherUser, messages);
        }

        public async Task<bool> SendAsync(string senderId, string? senderName, string propertyId, string receiverId, string messageText)
        {
            var property = await _context.Property.FirstOrDefaultAsync(p => p.ID == propertyId);
            var receiver = await _context.User.FindAsync(receiverId);
            if (property == null || receiver == null) return false;

            _context.Message.Add(new Message
            {
                ID = Guid.NewGuid().ToString(),
                SenderID = senderId,
                ReceiverID = receiverId,
                PropertyID = propertyId,
                MessageText = messageText.Trim(),
                Date = DateTime.Now,
                IsRead = false
            });
            await _context.SaveChangesAsync();

            var preview = messageText.Length > 60 ? messageText[..60] + "…" : messageText;
            _context.Notification.Add(new Notification
            {
                ID = Guid.NewGuid().ToString(),
                UserID = receiverId,
                Title = $"💬 New message from {senderName}",
                Body = $"Re: {property.Address} — \"{preview}\"",
                IsRead = false,
                CreatedAt = DateTime.Now
            });
            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<Property?> GetPropertyAsync(string propertyId)
        {
            return await _context.Property.FirstOrDefaultAsync(p => p.ID == propertyId);
        }

        public async Task<int> GetUnreadCountAsync(string userId)
        {
            return await _context.Message.CountAsync(m => m.ReceiverID == userId && !m.IsRead);
        }
    }
}
