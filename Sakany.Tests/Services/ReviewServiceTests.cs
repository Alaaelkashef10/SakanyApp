using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;
using Sakany.Services;

namespace Sakany.Tests.Services
{
    public class ReviewServiceTests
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
                new User { ID = "tenant-1", Name = "Tenant One", Email = "tenant1@example.com", Password = "secret1", Phone = "01012345672", Role = UserRole.Tenant },
                new User { ID = "tenant-2", Name = "Tenant Two", Email = "tenant2@example.com", Password = "secret1", Phone = "01012345673", Role = UserRole.Tenant });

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

            context.Request.AddRange(
                new Request { ID = "request-1", ClientID = "tenant-1", PropertyID = "property-1", Status = RequestStatus.Approved },
                new Request { ID = "request-2", ClientID = "tenant-1", PropertyID = "property-1", Status = RequestStatus.Pending },
                new Request { ID = "request-3", ClientID = "tenant-2", PropertyID = "property-1", Status = RequestStatus.Approved });

            await context.SaveChangesAsync();
        }

        private static Review NewReview(string requestId) => new()
        {
            RequestID = requestId,
            Rate = 5,
            Description = "Great place"
        };

        [Fact]
        public async Task CreateAsync_CreatesReviewForApprovedRequest()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new ReviewService(context);

            var result = await service.CreateAsync(NewReview("request-1"), "tenant-1");

            Assert.Equal(ReviewCreateResult.Created, result);
            var review = await context.Review.SingleAsync();
            Assert.Equal("tenant-1", review.ClientID);
            Assert.Equal("property-1", review.PropertyID);
        }

        [Fact]
        public async Task CreateAsync_ReturnsInvalidRequest_ForOtherTenantRequest()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new ReviewService(context);

            var result = await service.CreateAsync(NewReview("request-3"), "tenant-1");

            Assert.Equal(ReviewCreateResult.InvalidRequest, result);
            Assert.Equal(0, await context.Review.CountAsync());
        }

        [Fact]
        public async Task CreateAsync_ReturnsRequestNotApproved_ForPendingRequest()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new ReviewService(context);

            var result = await service.CreateAsync(NewReview("request-2"), "tenant-1");

            Assert.Equal(ReviewCreateResult.RequestNotApproved, result);
        }

        [Fact]
        public async Task CreateAsync_ReturnsAlreadyReviewed_ForSecondReview()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new ReviewService(context);
            await service.CreateAsync(NewReview("request-1"), "tenant-1");

            var result = await service.CreateAsync(NewReview("request-1"), "tenant-1");

            Assert.Equal(ReviewCreateResult.AlreadyReviewed, result);
            Assert.Equal(1, await context.Review.CountAsync());
        }

        [Fact]
        public async Task GetReviewableRequestsAsync_ReturnsApprovedUnreviewedOnly()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new ReviewService(context);

            var requests = await service.GetReviewableRequestsAsync("tenant-1");
            Assert.Single(requests);
            Assert.Equal("request-1", requests[0].ID);

            await service.CreateAsync(NewReview("request-1"), "tenant-1");
            Assert.Empty(await service.GetReviewableRequestsAsync("tenant-1"));
        }

        [Fact]
        public async Task GetReviewsAsync_FiltersByRole()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new ReviewService(context);
            await service.CreateAsync(NewReview("request-1"), "tenant-1");
            await service.CreateAsync(NewReview("request-3"), "tenant-2");

            var ownerReviews = await service.GetReviewsAsync("owner-1", "Owner", 1, 9);
            var tenantReviews = await service.GetReviewsAsync("tenant-1", "Tenant", 1, 9);
            var adminReviews = await service.GetReviewsAsync("admin-1", "Admin", 1, 9);

            Assert.Equal(2, ownerReviews.TotalCount);
            Assert.Equal(1, tenantReviews.TotalCount);
            Assert.Equal(2, adminReviews.TotalCount);
        }

        [Fact]
        public async Task UpdateAsync_UpdatesRateAndKeepsOriginalFields()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new ReviewService(context);
            var review = NewReview("request-1");
            await service.CreateAsync(review, "tenant-1");

            var edit = new Review { ID = review.ID, Rate = 3, Description = "Okay" };
            var result = await service.UpdateAsync(review.ID, edit, "tenant-1", isTenant: true);

            Assert.Equal(ReviewUpdateResult.Updated, result);
            var updated = await context.Review.FindAsync(review.ID);
            Assert.Equal(3, updated!.Rate);
            Assert.Equal("tenant-1", updated.ClientID);
            Assert.Equal("request-1", updated.RequestID);
        }

        [Fact]
        public async Task UpdateAsync_ReturnsNotOwner_ForOtherTenant()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new ReviewService(context);
            var review = NewReview("request-1");
            await service.CreateAsync(review, "tenant-1");

            var edit = new Review { ID = review.ID, Rate = 1, Description = "Bad" };
            var result = await service.UpdateAsync(review.ID, edit, "tenant-2", isTenant: true);

            Assert.Equal(ReviewUpdateResult.NotOwner, result);
            Assert.Equal(5, (await context.Review.FindAsync(review.ID))!.Rate);
        }

        [Fact]
        public async Task DeleteAsync_RemovesOwnReviewOnly()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new ReviewService(context);
            var review = NewReview("request-1");
            await service.CreateAsync(review, "tenant-1");

            Assert.Equal(ReviewUpdateResult.NotOwner,
                await service.DeleteAsync(review.ID, "tenant-2", isTenant: true));
            Assert.Equal(1, await context.Review.CountAsync());

            Assert.Equal(ReviewUpdateResult.Updated,
                await service.DeleteAsync(review.ID, "tenant-1", isTenant: true));
            Assert.Equal(0, await context.Review.CountAsync());
        }
    }
}
