using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;
using Sakany.Services;

namespace Sakany.Tests.Services
{
    public class MessageServiceTests
    {
        private static SakanyDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<SakanyDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new SakanyDbContext(options);
        }

        private static async Task SeedAsync(SakanyDbContext context)
        {
            context.User.AddRange(
                new User { ID = "owner-1", Name = "Owner One", Email = "owner@example.com", Password = "secret1", Phone = "01012345671", Role = UserRole.Owner },
                new User { ID = "tenant-1", Name = "Tenant One", Email = "tenant@example.com", Password = "secret1", Phone = "01012345672", Role = UserRole.Tenant });

            context.Property.Add(new Property
            {
                ID = "property-1",
                OwnerID = "owner-1",
                Price = 5000,
                Address = "12 Nile Street, Cairo",
                AvailableRooms = 2,
                Type = PropertyType.Apartment,
                Status = PropertyStatus.Available,
                City = "Cairo",
                BedRooms = 3,
                BathRooms = 1,
                Area = 120
            });

            context.Message.AddRange(
                new Message
                {
                    ID = "message-1",
                    SenderID = "tenant-1",
                    ReceiverID = "owner-1",
                    PropertyID = "property-1",
                    MessageText = "Is it still available?",
                    Date = new DateTime(2026, 1, 1, 10, 0, 0),
                    IsRead = false
                },
                new Message
                {
                    ID = "message-2",
                    SenderID = "owner-1",
                    ReceiverID = "tenant-1",
                    PropertyID = "property-1",
                    MessageText = "Yes, it is.",
                    Date = new DateTime(2026, 1, 1, 11, 0, 0),
                    IsRead = false
                });

            await context.SaveChangesAsync();
        }

        [Fact]
        public async Task GetThreadsAsync_GroupsMessagesByPropertyAndOtherUser()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new MessageService(context);

            var threads = await service.GetThreadsAsync("owner-1");

            Assert.Single(threads);
            Assert.Equal(1, threads[0].UnreadCount);
            Assert.Equal("Yes, it is.", threads[0].LastMessage.MessageText);
        }

        [Fact]
        public async Task GetConversationAsync_ReturnsMessagesInOrder_AndMarksIncomingAsRead()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new MessageService(context);

            var (property, otherUser, messages) =
                await service.GetConversationAsync("owner-1", "property-1", "tenant-1");

            Assert.NotNull(property);
            Assert.NotNull(otherUser);
            Assert.Equal(2, messages.Count);
            Assert.Equal("message-1", messages[0].ID);
            Assert.True(messages[0].IsRead);
        }

        [Fact]
        public async Task GetConversationAsync_ReturnsNullProperty_WhenPropertyMissing()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new MessageService(context);

            var (property, _, messages) =
                await service.GetConversationAsync("owner-1", "missing", "tenant-1");

            Assert.Null(property);
            Assert.Empty(messages);
        }

        [Fact]
        public async Task SendAsync_AddsMessageAndNotification()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new MessageService(context);

            var sent = await service.SendAsync("tenant-1", "Tenant One", "property-1", "owner-1", "  Hello  ");

            Assert.True(sent);
            Assert.Equal(3, await context.Message.CountAsync());
            var notification = await context.Notification.SingleAsync();
            Assert.Equal("owner-1", notification.UserID);
            Assert.Contains("Tenant One", notification.Title);
            var message = await context.Message.OrderByDescending(m => m.Date).FirstAsync();
            Assert.Equal("Hello", message.MessageText);
        }

        [Fact]
        public async Task SendAsync_ReturnsFalse_WhenPropertyOrReceiverMissing()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new MessageService(context);

            Assert.False(await service.SendAsync("tenant-1", "Tenant One", "missing", "owner-1", "Hello"));
            Assert.False(await service.SendAsync("tenant-1", "Tenant One", "property-1", "missing", "Hello"));
            Assert.Equal(2, await context.Message.CountAsync());
        }

        [Fact]
        public async Task GetUnreadCountAsync_CountsOnlyUnreadIncoming()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new MessageService(context);

            Assert.Equal(1, await service.GetUnreadCountAsync("owner-1"));
            Assert.Equal(1, await service.GetUnreadCountAsync("tenant-1"));
        }
    }
}
