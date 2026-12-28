using Sakany.Models;

namespace Sakany.Repositories
{
    public interface IWishlistRepository
    {
        Task<List<Wishlist>> GetByUserAsync(string userId);
        Task<bool> ExistsAsync(string userId, string propertyId);
        Task<bool> PropertyExistsAsync(string propertyId);
        Task AddAsync(Wishlist item);
        Task<Wishlist?> GetAsync(string userId, string propertyId);
        Task RemoveAsync(Wishlist item);
    }
}
