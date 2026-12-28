using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;
using Sakany.Services;

namespace Sakany.Tests.Services
{
    public class UserServiceTests
    {
        private static SakanyDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<SakanyDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new SakanyDbContext(options);
        }

        private static User NewUser(string email, UserRole role = UserRole.Tenant) => new()
        {
            Name = "Test User",
            Email = email,
            Password = "secret1",
            Phone = "01012345671",
            Role = role
        };

        [Fact]
        public async Task CreateAsync_CreatesUserWithGeneratedId()
        {
            using var context = CreateContext();
            var service = new UserService(context);
            var user = NewUser("new@example.com");

            var result = await service.CreateAsync(user, currentUserIsAdmin: true);

            Assert.Equal(UserCreateResult.Created, result);
            Assert.False(string.IsNullOrEmpty(user.ID));
            Assert.Equal(1, await context.User.CountAsync());
        }

        [Fact]
        public async Task CreateAsync_ReturnsEmailExists_ForDuplicateEmail()
        {
            using var context = CreateContext();
            var service = new UserService(context);
            await service.CreateAsync(NewUser("dup@example.com"), currentUserIsAdmin: true);

            var result = await service.CreateAsync(NewUser("dup@example.com"), currentUserIsAdmin: true);

            Assert.Equal(UserCreateResult.EmailExists, result);
            Assert.Equal(1, await context.User.CountAsync());
        }

        [Fact]
        public async Task CreateAsync_DowngradesAdminRole_WhenCreatorIsNotAdmin()
        {
            using var context = CreateContext();
            var service = new UserService(context);
            var user = NewUser("admin@example.com", UserRole.Admin);

            await service.CreateAsync(user, currentUserIsAdmin: false);

            Assert.Equal(UserRole.Tenant, user.Role);
        }

        [Fact]
        public async Task UpdateAsync_UpdatesFieldsAndKeepsPasswordWhenBlank()
        {
            using var context = CreateContext();
            var service = new UserService(context);
            var user = NewUser("old@example.com");
            await service.CreateAsync(user, currentUserIsAdmin: true);

            var edit = new User
            {
                ID = user.ID,
                Name = "Renamed",
                Email = "renamed@example.com",
                Phone = "01099999999",
                Role = UserRole.Owner
            };
            var result = await service.UpdateAsync(user.ID, edit, newPassword: null, currentUserIsAdmin: true);

            Assert.Equal(UserUpdateResult.Updated, result);
            var updated = await context.User.FindAsync(user.ID);
            Assert.Equal("Renamed", updated!.Name);
            Assert.Equal(UserRole.Owner, updated.Role);
            Assert.Equal("secret1", updated.Password);
        }

        [Fact]
        public async Task UpdateAsync_ChangesPassword_WhenProvided()
        {
            using var context = CreateContext();
            var service = new UserService(context);
            var user = NewUser("pw@example.com");
            await service.CreateAsync(user, currentUserIsAdmin: true);

            var edit = new User { ID = user.ID, Name = user.Name, Email = user.Email, Phone = user.Phone, Role = user.Role };
            var result = await service.UpdateAsync(user.ID, edit, "newsecret", currentUserIsAdmin: true);

            Assert.Equal(UserUpdateResult.Updated, result);
            Assert.Equal("newsecret", (await context.User.FindAsync(user.ID))!.Password);
        }

        [Fact]
        public async Task UpdateAsync_ReturnsPasswordTooShort_ForShortPassword()
        {
            using var context = CreateContext();
            var service = new UserService(context);
            var user = NewUser("short@example.com");
            await service.CreateAsync(user, currentUserIsAdmin: true);

            var edit = new User { ID = user.ID, Name = user.Name, Email = user.Email, Phone = user.Phone, Role = user.Role };
            var result = await service.UpdateAsync(user.ID, edit, "123", currentUserIsAdmin: true);

            Assert.Equal(UserUpdateResult.PasswordTooShort, result);
            Assert.Equal("secret1", (await context.User.FindAsync(user.ID))!.Password);
        }

        [Fact]
        public async Task DeleteAsync_DeletesUserWithoutRelatedData()
        {
            using var context = CreateContext();
            var service = new UserService(context);
            var user = NewUser("delete@example.com");
            await service.CreateAsync(user, currentUserIsAdmin: true);

            var result = await service.DeleteAsync(user.ID);

            Assert.Equal(UserDeleteResult.Deleted, result);
            Assert.Equal(0, await context.User.CountAsync());
        }

        [Fact]
        public async Task DeleteAsync_ReturnsHasRelatedData_ForOwnerWithProperty()
        {
            using var context = CreateContext();
            var service = new UserService(context);
            var owner = NewUser("owner@example.com", UserRole.Owner);
            await service.CreateAsync(owner, currentUserIsAdmin: true);

            context.Property.Add(new Property
            {
                ID = "property-1",
                OwnerID = owner.ID,
                Price = 5000,
                Address = "12 Nile Street",
                AvailableRooms = 2,
                Type = PropertyType.Apartment,
                Status = PropertyStatus.Available,
                City = "Cairo",
                BedRooms = 3,
                BathRooms = 1,
                Area = 120
            });
            await context.SaveChangesAsync();

            var result = await service.DeleteAsync(owner.ID);

            Assert.Equal(UserDeleteResult.HasRelatedData, result);
            Assert.Equal(1, await context.User.CountAsync());
        }
    }
}
