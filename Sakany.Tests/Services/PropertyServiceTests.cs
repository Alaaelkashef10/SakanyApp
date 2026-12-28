using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;
using Sakany.Services;

namespace Sakany.Tests.Services
{
    public class PropertyServiceTests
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
                new User { ID = "owner-1", Name = "Owner One", Email = "owner1@example.com", Password = "secret1", Phone = "01012345671", Role = UserRole.Owner },
                new User { ID = "owner-2", Name = "Owner Two", Email = "owner2@example.com", Password = "secret1", Phone = "01012345672", Role = UserRole.Owner },
                new User { ID = "tenant-1", Name = "Tenant One", Email = "tenant1@example.com", Password = "secret1", Phone = "01012345673", Role = UserRole.Tenant });

            context.Property.AddRange(
                NewProperty("property-1", "owner-1", 5000, "Cairo", PropertyStatus.Available),
                NewProperty("property-2", "owner-1", 3000, "Giza", PropertyStatus.Rented),
                NewProperty("property-3", "owner-2", 8000, "Cairo", PropertyStatus.Available));

            await context.SaveChangesAsync();
        }

        private static Property NewProperty(
            string id, string ownerId, decimal price, string city,
            PropertyStatus status = PropertyStatus.Available) => new()
            {
                ID = id,
                OwnerID = ownerId,
                Price = price,
                Address = "12 Nile Street, " + city,
                AvailableRooms = 2,
                Type = PropertyType.Apartment,
                Status = status,
                City = city,
                BedRooms = 3,
                BathRooms = 1,
                Area = 120
            };

        [Fact]
        public async Task GetPropertiesAsync_OwnerSeesOnlyOwnProperties()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new PropertyService(context);

            var result = await service.GetPropertiesAsync(
                "owner-1", "Owner", null, null, null, null, null, null, 1, 9);

            Assert.Equal(2, result.TotalCount);
            Assert.All(result.Items, p => Assert.Equal("owner-1", p.OwnerID));
        }

        [Fact]
        public async Task GetPropertiesAsync_TenantSeesOnlyAvailable()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new PropertyService(context);

            var result = await service.GetPropertiesAsync(
                "tenant-1", "Tenant", null, null, null, null, null, null, 1, 9);

            Assert.Equal(2, result.TotalCount);
            Assert.All(result.Items, p => Assert.Equal(PropertyStatus.Available, p.Status));
        }

        [Fact]
        public async Task GetPropertiesAsync_FiltersByCityAndPriceAndSorts()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new PropertyService(context);

            var result = await service.GetPropertiesAsync(
                "admin-1", "Admin", "Cairo", null, null, 4000, 9000, "price_asc", 1, 9);

            Assert.Equal(2, result.TotalCount);
            Assert.Equal("property-1", result.Items[0].ID);
            Assert.Equal("property-3", result.Items[1].ID);
        }

        [Fact]
        public async Task CreateAsync_OwnerCreatesForSelfWithAvailableStatus()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new PropertyService(context);
            var property = NewProperty("", "someone-else", 6000, "Cairo", PropertyStatus.Rented);

            var result = await service.CreateAsync(property, "owner-1", "Owner");

            Assert.Equal(PropertySaveResult.Saved, result);
            Assert.Equal("owner-1", property.OwnerID);
            Assert.Equal(PropertyStatus.Available, property.Status);
            Assert.False(string.IsNullOrEmpty(property.ID));
        }

        [Fact]
        public async Task CreateAsync_ReturnsOwnerNotFound_ForMissingOwner()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new PropertyService(context);

            var result = await service.CreateAsync(
                NewProperty("", "missing-owner", 6000, "Cairo"), "admin-1", "Admin");

            Assert.Equal(PropertySaveResult.OwnerNotFound, result);
        }

        [Fact]
        public async Task CreateAsync_ReturnsRoomsExceedBedrooms()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new PropertyService(context);
            var property = NewProperty("", "owner-1", 6000, "Cairo");
            property.AvailableRooms = 5;

            var result = await service.CreateAsync(property, "owner-1", "Owner");

            Assert.Equal(PropertySaveResult.RoomsExceedBedrooms, result);
            Assert.Equal(3, await context.Property.CountAsync());
        }

        [Fact]
        public async Task UpdateAsync_OwnerCannotEditOthersProperty()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new PropertyService(context);
            var edit = NewProperty("property-3", "owner-1", 1, "Cairo");

            var result = await service.UpdateAsync("property-3", edit, "owner-1", "Owner");

            Assert.Equal(PropertySaveResult.NotOwner, result);
            Assert.Equal(8000, (await context.Property.FindAsync("property-3"))!.Price);
        }

        [Fact]
        public async Task UpdateAsync_UpdatesFieldsAndKeepsOwner()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new PropertyService(context);
            var edit = NewProperty("property-1", "owner-2", 5500, "Alexandria");

            var result = await service.UpdateAsync("property-1", edit, "owner-1", "Owner");

            Assert.Equal(PropertySaveResult.Saved, result);
            var updated = await context.Property.FindAsync("property-1");
            Assert.Equal(5500, updated!.Price);
            Assert.Equal("Alexandria", updated.City);
            Assert.Equal("owner-1", updated.OwnerID);
        }

        [Fact]
        public async Task DeleteAsync_RemovesPropertyWithImagesAndAmenities()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new PropertyService(context);
            await service.AddImagesAsync("property-1", new List<string> { "/uploads/a.jpg" });
            context.Amenity.Add(new Amenity { ID = "amenity-1", Name = "Pool" });
            context.PropertyAmenity.Add(new Property_Amenity
            {
                PropertyID = "property-1",
                AmenityID = "amenity-1"
            });
            await context.SaveChangesAsync();

            var result = await service.DeleteAsync("property-1", "owner-1", "Owner");

            Assert.Equal(PropertySaveResult.Saved, result);
            Assert.Null(await context.Property.FindAsync("property-1"));
            Assert.Equal(0, await context.PropertyImage.CountAsync());
            Assert.Equal(0, await context.PropertyAmenity.CountAsync());
        }

        [Fact]
        public async Task DeleteAsync_OwnerCannotDeleteOthersProperty()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new PropertyService(context);

            var result = await service.DeleteAsync("property-3", "owner-1", "Owner");

            Assert.Equal(PropertySaveResult.NotOwner, result);
            Assert.NotNull(await context.Property.FindAsync("property-3"));
        }
    }
}
