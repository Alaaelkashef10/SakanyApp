using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;
using Sakany.Services;

namespace Sakany.Tests.Services
{
    public class AmenityServiceTests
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
            context.Amenity.AddRange(
                new Amenity { ID = "amenity-1", Name = "WiFi" },
                new Amenity { ID = "amenity-2", Name = "Parking" });

            await context.SaveChangesAsync();
        }

        [Fact]
        public async Task GetAllAsync_ReturnsAmenitiesOrderedByName()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new AmenityService(context);

            var amenities = await service.GetAllAsync();

            Assert.Equal(2, amenities.Count);
            Assert.Equal("Parking", amenities[0].Name);
            Assert.Equal("WiFi", amenities[1].Name);
        }

        [Fact]
        public async Task GetByIdAsync_ReturnsAmenity_WhenItExists()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new AmenityService(context);

            var amenity = await service.GetByIdAsync("amenity-1");

            Assert.NotNull(amenity);
            Assert.Equal("WiFi", amenity.Name);
        }

        [Fact]
        public async Task GetByIdAsync_ReturnsNull_WhenItDoesNotExist()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new AmenityService(context);

            var amenity = await service.GetByIdAsync("missing");

            Assert.Null(amenity);
        }

        [Fact]
        public async Task NameExistsAsync_IsCaseInsensitive()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new AmenityService(context);

            Assert.True(await service.NameExistsAsync("wifi"));
            Assert.False(await service.NameExistsAsync("Pool"));
        }

        [Fact]
        public async Task NameExistsAsync_ExcludesCurrentRecord()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new AmenityService(context);

            Assert.False(await service.NameExistsAsync("WiFi", excludeId: "amenity-1"));
            Assert.True(await service.NameExistsAsync("WiFi", excludeId: "amenity-2"));
        }

        [Fact]
        public async Task CreateAsync_AddsAmenityWithGeneratedId()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new AmenityService(context);
            var amenity = new Amenity { Name = "Pool" };

            await service.CreateAsync(amenity);

            Assert.False(string.IsNullOrEmpty(amenity.ID));
            Assert.Equal(3, await context.Amenity.CountAsync());
        }

        [Fact]
        public async Task UpdateAsync_ChangesName()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new AmenityService(context);
            var amenity = await service.GetByIdAsync("amenity-1");
            amenity!.Name = "Fast WiFi";

            await service.UpdateAsync(amenity);

            var updated = await context.Amenity.FindAsync("amenity-1");
            Assert.Equal("Fast WiFi", updated!.Name);
        }

        [Fact]
        public async Task DeleteAsync_RemovesAmenityAndItsAssociations()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            context.PropertyAmenity.Add(new Property_Amenity
            {
                PropertyID = "property-1",
                AmenityID = "amenity-1"
            });
            await context.SaveChangesAsync();
            var service = new AmenityService(context);

            var deleted = await service.DeleteAsync("amenity-1");

            Assert.NotNull(deleted);
            Assert.Equal("WiFi", deleted.Name);
            Assert.Equal(1, await context.Amenity.CountAsync());
            Assert.Equal(0, await context.PropertyAmenity.CountAsync());
        }

        [Fact]
        public async Task DeleteAsync_ReturnsNull_WhenItDoesNotExist()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new AmenityService(context);

            var deleted = await service.DeleteAsync("missing");

            Assert.Null(deleted);
            Assert.Equal(2, await context.Amenity.CountAsync());
        }

        [Fact]
        public async Task GetUsageCountAsync_CountsLinkedProperties()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            context.PropertyAmenity.AddRange(
                new Property_Amenity { PropertyID = "property-1", AmenityID = "amenity-1" },
                new Property_Amenity { PropertyID = "property-2", AmenityID = "amenity-1" });
            await context.SaveChangesAsync();
            var service = new AmenityService(context);

            Assert.Equal(2, await service.GetUsageCountAsync("amenity-1"));
            Assert.Equal(0, await service.GetUsageCountAsync("amenity-2"));
        }
    }
}
