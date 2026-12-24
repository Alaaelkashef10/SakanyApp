using Sakany.Models;

namespace Sakany.Services
{
    public enum WishlistAddResult
    {
        Added,
        AlreadyExists,
        PropertyNotFound
    }

    public interface IWishlistService
    {
        Task<List<Wishlist>> GetUserWishlistAsync(string userId);
        Task<WishlistAddResult> AddAsync(string userId, string propertyId);
        Task<bool> RemoveAsync(string userId, string propertyId);
    }
}
