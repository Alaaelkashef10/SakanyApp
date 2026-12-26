using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sakany.Models;
using Sakany.Services;

namespace Sakany.Controllers
{
    public class AmenityController : Controller
    {
        private readonly IAmenityService _amenityService;

        public AmenityController(IAmenityService amenityService)
        {
            _amenityService = amenityService;
        }

        private string? SessionUserID => HttpContext.Session.GetString("UserID");
        private string? SessionRole => HttpContext.Session.GetString("UserRole");
        private bool IsLoggedIn => SessionUserID != null;
        private bool IsAdmin => SessionRole == "Admin";

        private IActionResult? AdminGuard()
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (!IsAdmin) { TempData["Error"] = "Only administrators can manage amenities."; return RedirectToAction("Index", "Home"); }
            return null;
        }

        public async Task<IActionResult> Index()
        {
            var guard = AdminGuard();
            if (guard != null) return guard;

            return View(await _amenityService.GetAllAsync());
        }

        public async Task<IActionResult> Details(string id)
        {
            var guard = AdminGuard();
            if (guard != null) return guard;
            if (id == null) return NotFound();

            var amenity = await _amenityService.GetByIdAsync(id, includeProperties: true);
            if (amenity == null) return NotFound();

            return View(amenity);
        }

        public IActionResult Create()
        {
            var guard = AdminGuard();
            if (guard != null) return guard;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name")] Amenity amenity)
        {
            var guard = AdminGuard();
            if (guard != null) return guard;

            ModelState.Remove("PropertyAmenity");
            ModelState.Remove("ID");

            if (await _amenityService.NameExistsAsync(amenity.Name))
            {
                ModelState.AddModelError("Name", "An amenity with this name already exists.");
            }

            if (ModelState.IsValid)
            {
                await _amenityService.CreateAsync(amenity);

                TempData["Success"] = $"Amenity '{amenity.Name}' created successfully.";
                return RedirectToAction(nameof(Index));
            }

            return View(amenity);
        }

        public async Task<IActionResult> Edit(string id)
        {
            var guard = AdminGuard();
            if (guard != null) return guard;
            if (id == null) return NotFound();

            var amenity = await _amenityService.GetByIdAsync(id);
            if (amenity == null) return NotFound();

            return View(amenity);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("ID,Name")] Amenity amenity)
        {
            var guard = AdminGuard();
            if (guard != null) return guard;
            if (id != amenity.ID) return NotFound();

            ModelState.Remove("PropertyAmenity");

            if (await _amenityService.NameExistsAsync(amenity.Name, excludeId: id))
            {
                ModelState.AddModelError("Name", "An amenity with this name already exists.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    await _amenityService.UpdateAsync(amenity);
                    TempData["Success"] = $"Amenity '{amenity.Name}' updated successfully.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_amenityService.Exists(amenity.ID))
                        return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }

            return View(amenity);
        }

        public async Task<IActionResult> Delete(string id)
        {
            var guard = AdminGuard();
            if (guard != null) return guard;
            if (id == null) return NotFound();

            var amenity = await _amenityService.GetByIdAsync(id, includeProperties: true);
            if (amenity == null) return NotFound();

            ViewBag.UsageCount = await _amenityService.GetUsageCountAsync(id);

            return View(amenity);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var guard = AdminGuard();
            if (guard != null) return guard;

            var amenity = await _amenityService.DeleteAsync(id);
            if (amenity != null)
            {
                TempData["Success"] = $"Amenity '{amenity.Name}' deleted successfully.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
