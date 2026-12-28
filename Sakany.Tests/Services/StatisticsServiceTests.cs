using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;
using Sakany.Services;

namespace Sakany.Tests.Services
{
    public class StatisticsServiceTests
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
                new User { ID = "admin-1", Name = "Admin", Email = "admin@example.com", Password = "secret1", Phone = "01012345670", Role = UserRole.Admin },
                new User { ID = "owner-1", Name = "Owner One", Email = "owner@example.com", Password = "secret1", Phone = "01012345671", Role = UserRole.Owner },
                new User { ID = "tenant-1", Name = "Tenant One", Email = "tenant@example.com", Password = "secret1", Phone = "01012345672", Role = UserRole.Tenant });

            context.Property.AddRange(
                NewProperty("property-1", "Cairo", PropertyStatus.Available, PropertyType.Apartment),
                NewProperty("property-2", "Giza", PropertyStatus.Rented, PropertyType.Villa),
                NewProperty("property-3", "Cairo", PropertyStatus.Available, PropertyType.Studio));

            context.Request.AddRange(
                new Request { ID = "request-1", ClientID = "tenant-1", PropertyID = "property-1", Status = RequestStatus.Pending },
                new Request { ID = "request-2", ClientID = "tenant-1", PropertyID = "property-3", Status = RequestStatus.Approved });

            context.Review.AddRange(
                new Review { ID = "review-1", ClientID = "tenant-1", PropertyID = "property-1", RequestID = "request-2", Rate = 5, Description = "Great" },
                new Review { ID = "review-2", ClientID = "tenant-1", PropertyID = "property-3", RequestID = "request-1", Rate = 4, Description = "Good" });

            await context.SaveChangesAsync();
        }

        private static Property NewProperty(
            string id, string city, PropertyStatus status, PropertyType type) => new()
            {
                ID = id,
                OwnerID = "owner-1",
                Price = 5000,
                Address = "12 Nile Street, " + city,
                AvailableRooms = 2,
                Type = type,
                Status = status,
                City = city,
                BedRooms = 3,
                BathRooms = 1,
                Area = 120
            };

        [Fact]
        public async Task GetHomeStatisticsAsync_ReturnsCountsCitiesAndAvailableOnly()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new StatisticsService(context);

            var stats = await service.GetHomeStatisticsAsync(null, null);

            Assert.Equal(3, stats.UsersCount);
            Assert.Equal(3, stats.PropertiesCount);
            Assert.Equal(2, stats.RequestsCount);
            Assert.Equal(2, stats.ReviewsCount);
            Assert.Equal(new[] { "Cairo", "Giza" }, stats.Cities);
            Assert.Equal(2, stats.LatestProperties.Count);
            Assert.All(stats.LatestProperties,
                p => Assert.Equal(PropertyStatus.Available, p.Status));
        }

        [Fact]
        public async Task GetHomeStatisticsAsync_FiltersByCityAndType()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new StatisticsService(context);

            var stats = await service.GetHomeStatisticsAsync("Cairo", "Studio");

            Assert.Single(stats.LatestProperties);
            Assert.Equal("property-3", stats.LatestProperties[0].ID);
        }

        [Fact]
        public async Task GetDashboardStatisticsAsync_ReturnsBreakdownsAndAverageRating()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new StatisticsService(context);

            var stats = await service.GetDashboardStatisticsAsync();

            Assert.Equal(2, stats.AvailableProperties);
            Assert.Equal(1, stats.RentedProperties);
            Assert.Equal(1, stats.PendingRequests);
            Assert.Equal(1, stats.ApprovedRequests);
            Assert.Equal(1, stats.AdminCount);
            Assert.Equal(1, stats.OwnerCount);
            Assert.Equal(1, stats.TenantCount);
            Assert.Equal(4.5, stats.AvgRating);
            Assert.Equal(2, stats.RecentRequests.Count);
            Assert.Equal(3, stats.RecentProperties.Count);
        }

        [Fact]
        public async Task GetDashboardStatisticsAsync_AverageRatingIsZeroWithoutReviews()
        {
            using var context = CreateContext();
            var service = new StatisticsService(context);

            var stats = await service.GetDashboardStatisticsAsync();

            Assert.Equal(0, stats.AvgRating);
            Assert.Equal(0, stats.UsersCount);
        }
    }
}
