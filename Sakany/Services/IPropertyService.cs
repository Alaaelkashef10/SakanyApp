using Sakany.Models;

namespace Sakany.Services
{
    public enum PropertySaveResult
    {
        Saved,
        NotFound,
        NotOwner,
        OwnerNotFound,
        RoomsExceedBedrooms
    }

    public class PropertyDetailsInfo
    {
        public bool IsInWishlist { get; set; }
        public bool HasPendingRequest { get; set; }
        public string? ApprovedRequestId { get; set; }
        public bool HasReviewed { get; set; }
        public int PendingRequestCount { get; set; }
    }

    public interface IPropertyService
    {
        Task<PaginatedList<Property>> GetPropertiesAsync(
            string? userId, string? role, string? city, string? type, string? status,
            decimal? minPrice, decimal? maxPrice, string? sortBy, int pageNumber, int pageSize);
        Task<List<string>> GetCitiesAsync();
        Task<List<string>> GetWishlistPropertyIdsAsync(string userId);
        Task<Property?> GetDetailsAsync(string id);
        Task<PropertyDetailsInfo> GetTenantDetailsInfoAsync(string userId, string propertyId);
        Task<int> GetPendingRequestCountAsync(string propertyId);
        Task<List<User>> GetOwnersAsync();
        Task<Property?> GetByIdAsync(string id);
        Task<PropertySaveResult> CreateAsync(Property property, string? userId, string? role);
        Task<PropertySaveResult> UpdateAsync(string id, Property property, string? userId, string? role);
        Task<PropertySaveResult> DeleteAsync(string id, string? userId, string? role);
        Task AddImagesAsync(string propertyId, List<string> urls);
        Task DeleteImagesAsync(string propertyId, List<string> imageIds);
        Task<List<PropertyImage>> GetImagesAsync(string propertyId);
        bool Exists(string id);
    }
}
