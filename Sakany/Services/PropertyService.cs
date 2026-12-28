using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;

namespace Sakany.Services
{
    public class PropertyService : IPropertyService
    {
        private readonly SakanyDbContext _context;

        public PropertyService(SakanyDbContext context)
        {
            _context = context;
        }

        public async Task<PaginatedList<Property>> GetPropertiesAsync(
            string? userId, string? role, string? city, string? type, string? status,
            decimal? minPrice, decimal? maxPrice, string? sortBy, int pageNumber, int pageSize)
        {
            var query = _context.Property
                .Include(p => p.Owner)
                .Include(p => p.Image)
                .Include(p => p.PropertyAmenity).ThenInclude(pa => pa.Amenity)
                .AsQueryable();

            if (role == "Owner")
                query = query.Where(p => p.OwnerID == userId);

            if (role == "Tenant")
                query = query.Where(p => p.Status == PropertyStatus.Available);

            if (!string.IsNullOrEmpty(city))
                query = query.Where(p => p.City == city);

            if (!string.IsNullOrEmpty(type) && Enum.TryParse<PropertyType>(type, out var pt))
                query = query.Where(p => p.Type == pt);

            if (!string.IsNullOrEmpty(status) && Enum.TryParse<PropertyStatus>(status, out var ps))
                query = query.Where(p => p.Status == ps);

            if (minPrice.HasValue)
                query = query.Where(p => p.Price >= minPrice);

            if (maxPrice.HasValue)
                query = query.Where(p => p.Price <= maxPrice);

            query = sortBy?.ToLowerInvariant() switch
            {
                "price_asc" => query.OrderBy(p => p.Price),
                "price_desc" => query.OrderByDescending(p => p.Price),
                "recent" => query.OrderByDescending(p => p.CreatedAt),
                _ => query.OrderByDescending(p => p.CreatedAt)
            };

            return await PaginatedList<Property>.CreateAsync(query, pageNumber, pageSize);
        }

        public async Task<List<string>> GetCitiesAsync()
        {
            return await _context.Property
                .Select(p => p.City).Distinct().OrderBy(c => c).ToListAsync();
        }

        public async Task<List<string>> GetWishlistPropertyIdsAsync(string userId)
        {
            return await _context.Wishlist
                .Where(w => w.UserID == userId)
                .Select(w => w.PropertyID)
                .ToListAsync();
        }

        public async Task<Property?> GetDetailsAsync(string id)
        {
            return await _context.Property
                .Include(p => p.Owner)
                .Include(p => p.Image)
                .Include(p => p.PropertyAmenity)
                    .ThenInclude(pa => pa.Amenity)
                .Include(p => p.Reviews)
                    .ThenInclude(r => r.Client)
                .FirstOrDefaultAsync(p => p.ID == id);
        }

        public async Task<PropertyDetailsInfo> GetTenantDetailsInfoAsync(string userId, string propertyId)
        {
            return new PropertyDetailsInfo
            {
                IsInWishlist = await _context.Wishlist
                    .AnyAsync(w => w.UserID == userId && w.PropertyID == propertyId),
                HasPendingRequest = await _context.Request
                    .AnyAsync(r => r.ClientID == userId &&
                                   r.PropertyID == propertyId &&
                                   r.Status == RequestStatus.Pending),
                ApprovedRequestId = await _context.Request
                    .Where(r => r.ClientID == userId &&
                                r.PropertyID == propertyId &&
                                r.Status == RequestStatus.Approved)
                    .Select(r => r.ID)
                    .FirstOrDefaultAsync(),
                HasReviewed = await _context.Review
                    .AnyAsync(r => r.ClientID == userId && r.PropertyID == propertyId)
            };
        }

        public async Task<int> GetPendingRequestCountAsync(string propertyId)
        {
            return await _context.Request
                .CountAsync(r => r.PropertyID == propertyId && r.Status == RequestStatus.Pending);
        }

        public async Task<List<User>> GetOwnersAsync()
        {
            return await _context.User.Where(u => u.Role == UserRole.Owner).ToListAsync();
        }

        public async Task<Property?> GetByIdAsync(string id)
        {
            return await _context.Property.FindAsync(id);
        }

        public async Task<PropertySaveResult> CreateAsync(Property property, string? userId, string? role)
        {
            if (role == "Owner") property.OwnerID = userId!;

            if (!string.IsNullOrEmpty(property.OwnerID) &&
                !await _context.User.AnyAsync(u => u.ID == property.OwnerID))
                return PropertySaveResult.OwnerNotFound;

            if (property.AvailableRooms > property.BedRooms)
                return PropertySaveResult.RoomsExceedBedrooms;

            property.ID = Guid.NewGuid().ToString();
            property.CreatedAt = DateTime.Now;
            if (role != "Admin") property.Status = PropertyStatus.Available;

            _context.Add(property);
            await _context.SaveChangesAsync();

            return PropertySaveResult.Saved;
        }

        public async Task<PropertySaveResult> UpdateAsync(
            string id, Property property, string? userId, string? role)
        {
            var existing = await _context.Property.FirstOrDefaultAsync(p => p.ID == id);
            if (existing == null) return PropertySaveResult.NotFound;
            if (role == "Owner" && existing.OwnerID != userId) return PropertySaveResult.NotOwner;
            if (property.AvailableRooms > property.BedRooms)
                return PropertySaveResult.RoomsExceedBedrooms;

            existing.OwnerID = role == "Owner" ? existing.OwnerID : property.OwnerID;
            existing.Price = property.Price;
            existing.Address = property.Address;
            existing.AvailableRooms = property.AvailableRooms;
            existing.Type = property.Type;
            existing.Status = property.Status;
            existing.City = property.City;
            existing.BedRooms = property.BedRooms;
            existing.BathRooms = property.BathRooms;
            existing.Area = property.Area;

            await _context.SaveChangesAsync();

            return PropertySaveResult.Saved;
        }

        public async Task<PropertySaveResult> DeleteAsync(string id, string? userId, string? role)
        {
            var property = await _context.Property
                .Include(p => p.PropertyAmenity)
                .Include(p => p.Image)
                .FirstOrDefaultAsync(p => p.ID == id);

            if (property == null) return PropertySaveResult.NotFound;
            if (role == "Owner" && property.OwnerID != userId) return PropertySaveResult.NotOwner;

            _context.PropertyAmenity.RemoveRange(property.PropertyAmenity);
            _context.PropertyImage.RemoveRange(property.Image);
            _context.Property.Remove(property);
            await _context.SaveChangesAsync();

            return PropertySaveResult.Saved;
        }

        public async Task AddImagesAsync(string propertyId, List<string> urls)
        {
            foreach (var url in urls)
                _context.PropertyImage.Add(new PropertyImage
                {
                    ID = Guid.NewGuid().ToString(),
                    PropertyID = propertyId,
                    ImageURL = url,
                    UploadDate = DateTime.Now
                });

            if (urls.Any()) await _context.SaveChangesAsync();
        }

        public async Task DeleteImagesAsync(string propertyId, List<string> imageIds)
        {
            var toDelete = await _context.PropertyImage
                .Where(i => imageIds.Contains(i.ID) && i.PropertyID == propertyId)
                .ToListAsync();
            _context.PropertyImage.RemoveRange(toDelete);
            await _context.SaveChangesAsync();
        }

        public async Task<List<PropertyImage>> GetImagesAsync(string propertyId)
        {
            return await _context.PropertyImage
                .Where(i => i.PropertyID == propertyId).ToListAsync();
        }

        public bool Exists(string id) => _context.Property.Any(e => e.ID == id);
    }
}
