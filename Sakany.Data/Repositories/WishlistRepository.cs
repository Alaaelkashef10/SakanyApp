using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;

namespace Sakany.Repositories
{
    public class WishlistRepository : IWishlistRepository
    {
        private readonly SakanyDbContext _context;

        public WishlistRepository(SakanyDbContext context)
        {
            _context = context;
        }

        public async Task<List<Wishlist>> GetByUserAsync(string userId)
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

        public async Task<bool> ExistsAsync(string userId, string propertyId)
        {
            return await _context.Wishlist
                .AnyAsync(w => w.UserID == userId && w.PropertyID == propertyId);
        }

        public async Task<bool> PropertyExistsAsync(string propertyId)
        {
            return await _context.Property
                .AnyAsync(p => p.ID == propertyId);
        }

        public async Task AddAsync(Wishlist item)
        {
            _context.Wishlist.Add(item);
            await _context.SaveChangesAsync();
        }

        public async Task<Wishlist?> GetAsync(string userId, string propertyId)
        {
            return await _context.Wishlist
                .FirstOrDefaultAsync(w => w.UserID == userId && w.PropertyID == propertyId);
        }

        public async Task RemoveAsync(Wishlist item)
        {
            _context.Wishlist.Remove(item);
            await _context.SaveChangesAsync();
        }
    }
}
