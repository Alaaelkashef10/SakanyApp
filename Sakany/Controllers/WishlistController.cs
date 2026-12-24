using Microsoft.AspNetCore.Mvc;
using Sakany.Services;

namespace Sakany.Controllers
{
    public class WishlistController : Controller
    {
        private readonly IWishlistService _wishlistService;

        public WishlistController(IWishlistService wishlistService)
        {
            _wishlistService = wishlistService;
        }

        // GET: Wishlist
        public async Task<IActionResult> Index()
        {
            var userId = HttpContext.Session.GetString("UserID");

            if (string.IsNullOrEmpty(userId))
                return RedirectToAction("Login", "Account");

            var wishlist = await _wishlistService.GetUserWishlistAsync(userId);

            return View(wishlist);
        }

        // GET: Wishlist/Add
        public async Task<IActionResult> Add(string propertyId)
        {
            var userId = HttpContext.Session.GetString("UserID");

            if (string.IsNullOrEmpty(userId))
                return RedirectToAction("Login", "Account");

            if (string.IsNullOrEmpty(propertyId))
                return RedirectToAction("Index", "Property");

            var result = await _wishlistService.AddAsync(userId, propertyId);

            switch (result)
            {
                case WishlistAddResult.Added:
                    TempData["Success"] = "Property added to wishlist.";
                    break;
                case WishlistAddResult.AlreadyExists:
                    TempData["Info"] = "This property is already in your wishlist.";
                    break;
                case WishlistAddResult.PropertyNotFound:
                    TempData["Error"] = "Property not found.";
                    break;
            }

            return RedirectToAction("Index", "Property");
        }

        // GET: Wishlist/Remove
        public async Task<IActionResult> Remove(string propertyId)
        {
            var userId = HttpContext.Session.GetString("UserID");

            if (string.IsNullOrEmpty(userId))
                return RedirectToAction("Login", "Account");

            var removed = await _wishlistService.RemoveAsync(userId, propertyId);

            if (removed)
                TempData["Success"] = "Property removed from wishlist.";

            return RedirectToAction(nameof(Index));
        }
    }
}
