using Sakany.Models;
using Sakany.Repositories;

namespace Sakany.Services
{
    public class WishlistService : IWishlistService
    {
        private readonly IWishlistRepository _wishlistRepository;

        public WishlistService(IWishlistRepository wishlistRepository)
        {
            _wishlistRepository = wishlistRepository;
        }

        public async Task<List<Wishlist>> GetUserWishlistAsync(string userId)
        {
            return await _wishlistRepository.GetByUserAsync(userId);
        }

        public async Task<WishlistAddResult> AddAsync(string userId, string propertyId)
        {
            var exists = await _wishlistRepository.ExistsAsync(userId, propertyId);

            if (exists)
                return WishlistAddResult.AlreadyExists;

            var propertyExists = await _wishlistRepository.PropertyExistsAsync(propertyId);

            if (!propertyExists)
                return WishlistAddResult.PropertyNotFound;

            await _wishlistRepository.AddAsync(new Wishlist
            {
                UserID = userId,
                PropertyID = propertyId,
                DateAdded = DateTime.Now
            });

            return WishlistAddResult.Added;
        }

        public async Task<bool> RemoveAsync(string userId, string propertyId)
        {
            var item = await _wishlistRepository.GetAsync(userId, propertyId);

            if (item == null)
                return false;

            await _wishlistRepository.RemoveAsync(item);
            return true;
        }
    }
}
