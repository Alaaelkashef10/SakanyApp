using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;

namespace Sakany.Services
{
    public class UserService : IUserService
    {
        private readonly SakanyDbContext _context;

        public UserService(SakanyDbContext context)
        {
            _context = context;
        }

        public async Task<List<User>> GetAllAsync()
        {
            return await _context.User.ToListAsync();
        }

        public async Task<User?> GetByIdAsync(string id)
        {
            return await _context.User.FirstOrDefaultAsync(m => m.ID == id);
        }

        public async Task<UserCreateResult> CreateAsync(User user, bool currentUserIsAdmin)
        {
            if (user.Role == UserRole.Admin && !currentUserIsAdmin)
                user.Role = UserRole.Tenant;

            user.ID = Guid.NewGuid().ToString();

            if (await _context.User.AnyAsync(u => u.Email == user.Email))
                return UserCreateResult.EmailExists;

            _context.Add(user);
            await _context.SaveChangesAsync();

            return UserCreateResult.Created;
        }

        public async Task<UserUpdateResult> UpdateAsync(
            string id, User user, string? newPassword, bool currentUserIsAdmin)
        {
            if (user.Role == UserRole.Admin && !currentUserIsAdmin)
                user.Role = UserRole.Tenant;

            var existing = await _context.User.FirstOrDefaultAsync(u => u.ID == id);
            if (existing == null) return UserUpdateResult.NotFound;

            if (!string.IsNullOrWhiteSpace(newPassword) && newPassword.Length < 6)
                return UserUpdateResult.PasswordTooShort;

            existing.Name = user.Name;
            existing.Email = user.Email;
            existing.Phone = user.Phone;
            existing.Role = user.Role;

            if (!string.IsNullOrWhiteSpace(newPassword))
                existing.Password = newPassword;

            await _context.SaveChangesAsync();

            return UserUpdateResult.Updated;
        }

        public async Task<UserDeleteResult> DeleteAsync(string id)
        {
            var user = await _context.User.FindAsync(id);
            if (user == null) return UserDeleteResult.NotFound;

            var hasProperties = await _context.Property.AnyAsync(p => p.OwnerID == id);
            var hasRequests = await _context.Request.AnyAsync(r => r.ClientID == id);
            if (hasProperties || hasRequests)
                return UserDeleteResult.HasRelatedData;

            _context.User.Remove(user);
            await _context.SaveChangesAsync();

            return UserDeleteResult.Deleted;
        }

        public bool Exists(string id) => _context.User.Any(e => e.ID == id);
    }
}
