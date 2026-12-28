using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;
using Sakany.Services;

namespace Sakany.Tests.Services
{
    public class AccountServiceTests
    {
        private static SakanyDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<SakanyDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new SakanyDbContext(options);
        }

        [Fact]
        public async Task RegisterAsync_CreatesUserWithHashedPassword()
        {
            using var context = CreateContext();
            var service = new AccountService(context);

            var (result, user) = await service.RegisterAsync(
                "  Alaa  ", "  ALAA@Example.com ", "secret1", " 01012345671 ", UserRole.Tenant);

            Assert.Equal(RegisterResult.Registered, result);
            Assert.NotNull(user);
            Assert.Equal("Alaa", user!.Name);
            Assert.Equal("alaa@example.com", user.Email);
            Assert.Equal("01012345671", user.Phone);
            Assert.NotEqual("secret1", user.Password);
            Assert.True(PasswordHasher.Verify("secret1", user.Password));
        }

        [Fact]
        public async Task RegisterAsync_DowngradesAdminRoleToTenant()
        {
            using var context = CreateContext();
            var service = new AccountService(context);

            var (_, user) = await service.RegisterAsync(
                "Sneaky", "sneaky@example.com", "secret1", null, UserRole.Admin);

            Assert.Equal(UserRole.Tenant, user!.Role);
        }

        [Fact]
        public async Task RegisterAsync_ReturnsEmailExists_ForDuplicateEmail()
        {
            using var context = CreateContext();
            var service = new AccountService(context);
            await service.RegisterAsync("First", "dup@example.com", "secret1", null, UserRole.Tenant);

            var (result, user) = await service.RegisterAsync(
                "Second", "dup@example.com", "secret2", null, UserRole.Owner);

            Assert.Equal(RegisterResult.EmailExists, result);
            Assert.Null(user);
            Assert.Equal(1, await context.User.CountAsync());
        }

        [Fact]
        public async Task LoginAsync_ReturnsUser_ForCorrectPassword()
        {
            using var context = CreateContext();
            var service = new AccountService(context);
            await service.RegisterAsync("Alaa", "alaa@example.com", "secret1", null, UserRole.Owner);

            var user = await service.LoginAsync("alaa@example.com", "secret1");

            Assert.NotNull(user);
            Assert.Equal(UserRole.Owner, user!.Role);
        }

        [Fact]
        public async Task LoginAsync_ReturnsNull_ForWrongPasswordOrUnknownEmail()
        {
            using var context = CreateContext();
            var service = new AccountService(context);
            await service.RegisterAsync("Alaa", "alaa@example.com", "secret1", null, UserRole.Tenant);

            Assert.Null(await service.LoginAsync("alaa@example.com", "wrong-password"));
            Assert.Null(await service.LoginAsync("nobody@example.com", "secret1"));
        }

        [Fact]
        public async Task LoginAsync_AcceptsLegacyPlainTextPassword()
        {
            using var context = CreateContext();
            context.User.Add(new User
            {
                ID = "seed-1",
                Name = "Seed Owner",
                Email = "seed@example.com",
                Password = "hashed_pass",
                Phone = "01012345671",
                Role = UserRole.Owner
            });
            await context.SaveChangesAsync();
            var service = new AccountService(context);

            Assert.NotNull(await service.LoginAsync("seed@example.com", "hashed_pass"));
            Assert.Null(await service.LoginAsync("seed@example.com", "other"));
        }

        [Fact]
        public async Task EditProfileAsync_UpdatesNamePhoneAndPassword()
        {
            using var context = CreateContext();
            var service = new AccountService(context);
            var (_, user) = await service.RegisterAsync(
                "Old Name", "edit@example.com", "secret1", "01000000000", UserRole.Tenant);

            var (result, updated) = await service.EditProfileAsync(
                user!.ID, "  New Name ", " 01111111111 ", "newsecret");

            Assert.Equal(EditProfileResult.Updated, result);
            Assert.Equal("New Name", updated!.Name);
            Assert.Equal("01111111111", updated.Phone);
            Assert.NotNull(await service.LoginAsync("edit@example.com", "newsecret"));
        }

        [Fact]
        public async Task EditProfileAsync_ReturnsPasswordTooShort_AndKeepsOldPassword()
        {
            using var context = CreateContext();
            var service = new AccountService(context);
            var (_, user) = await service.RegisterAsync(
                "Alaa", "short@example.com", "secret1", null, UserRole.Tenant);

            var (result, _) = await service.EditProfileAsync(user!.ID, "Alaa", null, "123");

            Assert.Equal(EditProfileResult.PasswordTooShort, result);
            Assert.NotNull(await service.LoginAsync("short@example.com", "secret1"));
        }
    }
}
