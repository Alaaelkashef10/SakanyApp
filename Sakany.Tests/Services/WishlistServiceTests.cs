using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;
using Sakany.Repositories;
using Sakany.Services;

namespace Sakany.Tests.Services
{
    public class WishlistServiceTests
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
                new User
                {
                    ID = "owner-1",
                    Name = "Owner One",
                    Email = "owner@example.com",
                    Password = "secret1",
                    Phone = "01012345678",
                    Role = UserRole.Owner
                },
                new User
                {
                    ID = "tenant-1",
                    Name = "Tenant One",
                    Email = "tenant@example.com",
                    Password = "secret1",
                    Phone = "01012345679",
                    Role = UserRole.Tenant
                });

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

            await context.SaveChangesAsync();
        }

        [Fact]
        public async Task AddAsync_AddsPropertyToWishlist()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new WishlistService(new WishlistRepository(context));

            var result = await service.AddAsync("tenant-1", "property-1");

            Assert.Equal(WishlistAddResult.Added, result);
            Assert.Equal(1, await context.Wishlist.CountAsync());
        }

        [Fact]
        public async Task AddAsync_ReturnsAlreadyExists_WhenPropertyAlreadyInWishlist()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new WishlistService(new WishlistRepository(context));
            await service.AddAsync("tenant-1", "property-1");

            var result = await service.AddAsync("tenant-1", "property-1");

            Assert.Equal(WishlistAddResult.AlreadyExists, result);
            Assert.Equal(1, await context.Wishlist.CountAsync());
        }

        [Fact]
        public async Task AddAsync_ReturnsPropertyNotFound_WhenPropertyDoesNotExist()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new WishlistService(new WishlistRepository(context));

            var result = await service.AddAsync("tenant-1", "missing-property");

            Assert.Equal(WishlistAddResult.PropertyNotFound, result);
            Assert.Equal(0, await context.Wishlist.CountAsync());
        }

        [Fact]
        public async Task RemoveAsync_RemovesPropertyFromWishlist()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new WishlistService(new WishlistRepository(context));
            await service.AddAsync("tenant-1", "property-1");

            var removed = await service.RemoveAsync("tenant-1", "property-1");

            Assert.True(removed);
            Assert.Equal(0, await context.Wishlist.CountAsync());
        }

        [Fact]
        public async Task RemoveAsync_ReturnsFalse_WhenItemDoesNotExist()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new WishlistService(new WishlistRepository(context));

            var removed = await service.RemoveAsync("tenant-1", "property-1");

            Assert.False(removed);
        }

        [Fact]
        public async Task GetUserWishlistAsync_ReturnsOnlyCurrentUserItems()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new WishlistService(new WishlistRepository(context));
            await service.AddAsync("tenant-1", "property-1");

            var wishlist = await service.GetUserWishlistAsync("tenant-1");
            var otherWishlist = await service.GetUserWishlistAsync("owner-1");

            Assert.Single(wishlist);
            Assert.Empty(otherWishlist);
        }
    }
}
