using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;
using Sakany.Services;

namespace Sakany.Tests.Services
{
    public class NotificationServiceTests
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
            context.Notification.AddRange(
                new Notification
                {
                    ID = "notification-1",
                    UserID = "user-1",
                    Title = "First",
                    Body = "First body",
                    IsRead = false,
                    CreatedAt = new DateTime(2026, 1, 1)
                },
                new Notification
                {
                    ID = "notification-2",
                    UserID = "user-1",
                    Title = "Second",
                    Body = "Second body",
                    IsRead = false,
                    CreatedAt = new DateTime(2026, 1, 2)
                },
                new Notification
                {
                    ID = "notification-3",
                    UserID = "user-2",
                    Title = "Other user",
                    Body = "Other body",
                    IsRead = true,
                    CreatedAt = new DateTime(2026, 1, 3)
                });

            await context.SaveChangesAsync();
        }

        [Fact]
        public async Task CreateAsync_AddsUnreadNotification()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new NotificationService(context);

            await service.CreateAsync("user-1", "Hello", "World");

            var notification = await context.Notification
                .SingleAsync(n => n.Title == "Hello");
            Assert.Equal("user-1", notification.UserID);
            Assert.False(notification.IsRead);
        }

        [Fact]
        public async Task GetUserNotificationsAsync_ReturnsOnlyUserNotificationsNewestFirst()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new NotificationService(context);

            var notifications = await service.GetUserNotificationsAsync("user-1");

            Assert.Equal(2, notifications.Count);
            Assert.Equal("notification-2", notifications[0].ID);
        }

        [Fact]
        public async Task MarkReadAsync_MarksOnlyOwnNotification()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new NotificationService(context);

            await service.MarkReadAsync("notification-1", "user-2");
            Assert.False((await context.Notification.FindAsync("notification-1"))!.IsRead);

            await service.MarkReadAsync("notification-1", "user-1");
            Assert.True((await context.Notification.FindAsync("notification-1"))!.IsRead);
        }

        [Fact]
        public async Task MarkAllReadAsync_MarksAllUserNotifications()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new NotificationService(context);

            await service.MarkAllReadAsync("user-1");

            Assert.Equal(0, await service.GetUnreadCountAsync("user-1"));
        }

        [Fact]
        public async Task DeleteAsync_RemovesOnlyOwnNotification()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new NotificationService(context);

            await service.DeleteAsync("notification-1", "user-2");
            Assert.Equal(3, await context.Notification.CountAsync());

            await service.DeleteAsync("notification-1", "user-1");
            Assert.Equal(2, await context.Notification.CountAsync());
        }

        [Fact]
        public async Task ClearAllAsync_RemovesAllUserNotifications()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new NotificationService(context);

            await service.ClearAllAsync("user-1");

            Assert.Equal(1, await context.Notification.CountAsync());
            Assert.Equal("user-2", (await context.Notification.SingleAsync()).UserID);
        }

        [Fact]
        public async Task GetUnreadCountAsync_CountsOnlyUnread()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new NotificationService(context);

            Assert.Equal(2, await service.GetUnreadCountAsync("user-1"));
            Assert.Equal(0, await service.GetUnreadCountAsync("user-2"));
        }
    }
}
