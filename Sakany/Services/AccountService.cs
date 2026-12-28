using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;

namespace Sakany.Services
{
    public class AccountService : IAccountService
    {
        private readonly SakanyDbContext _context;

        public AccountService(SakanyDbContext context)
        {
            _context = context;
        }

        public async Task<User?> LoginAsync(string email, string password)
        {
            var user = await _context.User.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null || !PasswordHasher.Verify(password, user.Password))
                return null;

            return user;
        }

        public async Task<(RegisterResult Result, User? User)> RegisterAsync(
            string name, string email, string password, string? phone, UserRole role)
        {
            if (await _context.User.AnyAsync(u => u.Email == email))
                return (RegisterResult.EmailExists, null);

            if (role == UserRole.Admin)
                role = UserRole.Tenant;

            var user = new User
            {
                ID = Guid.NewGuid().ToString(),
                Name = name.Trim(),
                Email = email.Trim().ToLower(),
                Password = PasswordHasher.Hash(password),
                Phone = phone?.Trim() ?? "",
                Role = role
            };

            _context.User.Add(user);
            await _context.SaveChangesAsync();

            return (RegisterResult.Registered, user);
        }

        public async Task<User?> GetProfileAsync(string userId)
        {
            return await _context.User
                .Include(u => u.OwnedProperties)
                .Include(u => u.ClientRequests)
                    .ThenInclude(r => r.Property)
                .Include(u => u.Reviews)
                .Include(u => u.Wishlists)
                    .ThenInclude(w => w.Property)
                .FirstOrDefaultAsync(u => u.ID == userId);
        }

        public async Task<User?> GetByIdAsync(string userId)
        {
            return await _context.User.FindAsync(userId);
        }

        public async Task<(EditProfileResult Result, User? User)> EditProfileAsync(
            string userId, string name, string? phone, string? newPassword)
        {
            var user = await _context.User.FindAsync(userId);
            if (user == null) return (EditProfileResult.NotFound, null);

            if (!string.IsNullOrWhiteSpace(newPassword) && newPassword.Length < 6)
                return (EditProfileResult.PasswordTooShort, user);

            user.Name = name.Trim();

            if (!string.IsNullOrWhiteSpace(phone))
                user.Phone = phone.Trim();

            if (!string.IsNullOrWhiteSpace(newPassword))
                user.Password = PasswordHasher.Hash(newPassword);

            await _context.SaveChangesAsync();

            return (EditProfileResult.Updated, user);
        }
    }
}
