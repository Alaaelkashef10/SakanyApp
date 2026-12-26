using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;

namespace Sakany.Services
{
    public class AmenityService : IAmenityService
    {
        private readonly SakanyDbContext _context;

        public AmenityService(SakanyDbContext context)
        {
            _context = context;
        }

        public async Task<List<Amenity>> GetAllAsync()
        {
            return await _context.Amenity.OrderBy(a => a.Name).ToListAsync();
        }

        public async Task<Amenity?> GetByIdAsync(string id, bool includeProperties = false)
        {
            if (includeProperties)
            {
                return await _context.Amenity
                    .Include(a => a.Property_Amenity)
                    .FirstOrDefaultAsync(a => a.ID == id);
            }

            return await _context.Amenity.FindAsync(id);
        }

        public async Task<bool> NameExistsAsync(string name, string? excludeId = null)
        {
            return await _context.Amenity
                .AnyAsync(a => a.Name.ToLower() == name.ToLower() && a.ID != excludeId);
        }

        public async Task CreateAsync(Amenity amenity)
        {
            amenity.ID = Guid.NewGuid().ToString();
            _context.Add(amenity);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Amenity amenity)
        {
            _context.Update(amenity);
            await _context.SaveChangesAsync();
        }

        public async Task<int> GetUsageCountAsync(string id)
        {
            return await _context.PropertyAmenity.CountAsync(pa => pa.AmenityID == id);
        }

        public async Task<Amenity?> DeleteAsync(string id)
        {
            var amenity = await _context.Amenity
                .Include(a => a.Property_Amenity)
                .FirstOrDefaultAsync(a => a.ID == id);

            if (amenity == null) return null;

            if (amenity.Property_Amenity?.Any() == true)
            {
                _context.PropertyAmenity.RemoveRange(amenity.Property_Amenity);
            }

            _context.Amenity.Remove(amenity);
            await _context.SaveChangesAsync();

            return amenity;
        }

        public bool Exists(string id)
        {
            return _context.Amenity.Any(e => e.ID == id);
        }
    }
}
