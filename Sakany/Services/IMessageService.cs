using Sakany.Models;

namespace Sakany.Services
{
    public class MessageThread
    {
        public Property Property { get; set; } = null!;
        public User OtherUser { get; set; } = null!;
        public Message LastMessage { get; set; } = null!;
        public int UnreadCount { get; set; }
    }

    public interface IMessageService
    {
        Task<List<MessageThread>> GetThreadsAsync(string userId);
        Task<(Property? Property, User? OtherUser, List<Message> Messages)> GetConversationAsync(
            string userId, string propertyId, string otherUserId);
        Task<bool> SendAsync(string senderId, string? senderName, string propertyId, string receiverId, string messageText);
        Task<Property?> GetPropertyAsync(string propertyId);
        Task<int> GetUnreadCountAsync(string userId);
    }
}
