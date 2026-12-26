using Sakany.Models;

namespace Sakany.Services
{
    public interface IAmenityService
    {
        Task<List<Amenity>> GetAllAsync();
        Task<Amenity?> GetByIdAsync(string id, bool includeProperties = false);
        Task<bool> NameExistsAsync(string name, string? excludeId = null);
        Task CreateAsync(Amenity amenity);
        Task UpdateAsync(Amenity amenity);
        Task<int> GetUsageCountAsync(string id);
        Task<Amenity?> DeleteAsync(string id);
        bool Exists(string id);
    }
}
