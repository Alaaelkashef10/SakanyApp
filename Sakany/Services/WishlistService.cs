using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;

namespace Sakany.Services
{
    public class WishlistService : IWishlistService
    {
        private readonly SakanyDbContext _context;

        public WishlistService(SakanyDbContext context)
        {
            _context = context;
        }

        public async Task<List<Wishlist>> GetUserWishlistAsync(string userId)
        {
            return await _context.Wishlist
                .Include(w => w.Property)
                    .ThenInclude(p => p.Image)
                .Include(w => w.Property)
                    .ThenInclude(p => p.Owner)
                .Where(w => w.UserID == userId)
                .OrderByDescending(w => w.DateAdded)
                .ToListAsync();
        }

        public async Task<WishlistAddResult> AddAsync(string userId, string propertyId)
        {
            var exists = await _context.Wishlist
                .AnyAsync(w => w.UserID == userId && w.PropertyID == propertyId);

            if (exists)
                return WishlistAddResult.AlreadyExists;

            var propertyExists = await _context.Property
                .AnyAsync(p => p.ID == propertyId);

            if (!propertyExists)
                return WishlistAddResult.PropertyNotFound;

            _context.Add(new Wishlist
            {
                UserID = userId,
                PropertyID = propertyId,
                DateAdded = DateTime.Now
            });
            await _context.SaveChangesAsync();

            return WishlistAddResult.Added;
        }

        public async Task<bool> RemoveAsync(string userId, string propertyId)
        {
            var item = await _context.Wishlist
                .FirstOrDefaultAsync(w => w.UserID == userId && w.PropertyID == propertyId);

            if (item == null)
                return false;

            _context.Wishlist.Remove(item);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
