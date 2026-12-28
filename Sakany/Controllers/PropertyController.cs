using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sakany.Models;
using Sakany.Services;

namespace Sakany.Controllers
{
    public class PropertyController : Controller
    {
        private readonly IPropertyService _propertyService;
        private readonly IWebHostEnvironment _env;

        public PropertyController(IPropertyService propertyService, IWebHostEnvironment env)
        {
            _propertyService = propertyService;
            _env = env;
        }

        private string? SessionUserID => HttpContext.Session.GetString("UserID");
        private string? SessionRole => HttpContext.Session.GetString("UserRole");
        private bool IsLoggedIn => SessionUserID != null;
        private bool IsAdmin => SessionRole == "Admin";
        private bool IsOwner => SessionRole == "Owner";
        private bool IsTenant => SessionRole == "Tenant";

        private void BuildDropdowns(Property? p = null)
        {
            ViewBag.TypeList = Enum.GetValues(typeof(PropertyType))
                .Cast<PropertyType>()
                .Select(t => new SelectListItem
                {
                    Value = t.ToString(),
                    Text = t.ToString(),
                    Selected = p != null && p.Type == t
                }).ToList();

            ViewBag.StatusList = Enum.GetValues(typeof(PropertyStatus))
                .Cast<PropertyStatus>()
                .Select(s => new SelectListItem
                {
                    Value = s.ToString(),
                    Text = s.ToString(),
                    Selected = p != null && p.Status == s
                }).ToList();
        }

        private async Task<string?> SaveImageFile(IFormFile file, string propertyId)
        {
            try
            {
                var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowed.Contains(ext)) return null;

                var folder = Path.Combine(_env.WebRootPath, "uploads", "properties");
                Directory.CreateDirectory(folder);

                var fileName = $"{propertyId}_{Guid.NewGuid()}{ext}";
                using var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create);
                await file.CopyToAsync(stream);
                return $"/uploads/properties/{fileName}";
            }
            catch { return null; }
        }

        private async Task SaveImages(
            string propertyId,
            IFormFile? mainFile, string? mainUrl,
            List<IFormFile>? extraFiles, List<string>? extraUrls)
        {
            var urls = new List<string>();

            if (mainFile?.Length > 0)
            {
                var s = await SaveImageFile(mainFile, propertyId);
                if (s != null) urls.Add(s);
            }
            if (!string.IsNullOrWhiteSpace(mainUrl)) urls.Add(mainUrl.Trim());

            if (extraFiles != null)
                foreach (var f in extraFiles.Where(f => f.Length > 0))
                {
                    var s = await SaveImageFile(f, propertyId);
                    if (s != null) urls.Add(s);
                }

            if (extraUrls != null)
                foreach (var u in extraUrls.Where(u => !string.IsNullOrWhiteSpace(u)))
                    urls.Add(u.Trim());

            await _propertyService.AddImagesAsync(propertyId, urls);
        }

        private async Task LoadOwnerDropdownAsync(string? selectedOwnerId = null)
        {
            if (IsAdmin)
                ViewData["OwnerID"] = new SelectList(
                    await _propertyService.GetOwnersAsync(), "ID", "Name", selectedOwnerId);
            else
                ViewBag.OwnerID = SessionUserID;
        }

        public async Task<IActionResult> Index(string? city, string? type, string? status,
                                               decimal? minPrice, decimal? maxPrice, string? sortBy,
                                               int pageNumber = 1)
        {
            var paginatedResult = await _propertyService.GetPropertiesAsync(
                SessionUserID, SessionRole, city, type, status,
                minPrice, maxPrice, sortBy, pageNumber, pageSize: 9);

            ViewBag.CurrentPage = paginatedResult.PageIndex;
            ViewBag.TotalPages = paginatedResult.TotalPages;
            ViewBag.TotalCount = paginatedResult.TotalCount;

            ViewBag.Cities = await _propertyService.GetCitiesAsync();
            ViewBag.Types = Enum.GetNames(typeof(PropertyType));
            ViewBag.Statuses = Enum.GetNames(typeof(PropertyStatus));

            ViewBag.CurrentCity = city;
            ViewBag.CurrentType = type;
            ViewBag.CurrentStatus = status;
            ViewBag.CurrentMinPrice = minPrice;
            ViewBag.CurrentMaxPrice = maxPrice;
            ViewBag.CurrentSort = sortBy ?? "recent";

            ViewBag.WishlistIds = IsTenant && IsLoggedIn
                ? await _propertyService.GetWishlistPropertyIdsAsync(SessionUserID!)
                : new List<string>();

            return View(paginatedResult.Items);
        }

        public async Task<IActionResult> Details(string? id)
        {
            if (id == null) return NotFound();

            var property = await _propertyService.GetDetailsAsync(id);
            if (property == null) return NotFound();

            if (IsTenant && IsLoggedIn)
            {
                var info = await _propertyService.GetTenantDetailsInfoAsync(SessionUserID!, id);
                ViewBag.IsInWishlist = info.IsInWishlist;
                ViewBag.HasPendingRequest = info.HasPendingRequest;
                ViewBag.ApprovedRequestId = info.ApprovedRequestId;
                ViewBag.HasReviewed = info.HasReviewed;
            }

            if (IsOwner && property.OwnerID == SessionUserID)
                ViewBag.PendingRequestCount = await _propertyService.GetPendingRequestCountAsync(id);

            return View(property);
        }

        public async Task<IActionResult> Create()
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (IsTenant) { TempData["Error"] = "Only owners can list properties."; return RedirectToAction(nameof(Index)); }

            BuildDropdowns();
            await LoadOwnerDropdownAsync();

            return View(new Property { Status = PropertyStatus.Available, Type = PropertyType.Apartment });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            Property property,
            IFormFile? imageFile, string? imageUrl,
            List<IFormFile>? extraImages, List<string>? extraUrls)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (IsTenant) return Forbid();

            ModelState.Remove("Owner"); ModelState.Remove("Image");
            ModelState.Remove("PropertyAmenity"); ModelState.Remove("Wishlist");
            ModelState.Remove("Requests"); ModelState.Remove("Reviews"); ModelState.Remove("Messages");

            if (ModelState.IsValid)
            {
                var result = await _propertyService.CreateAsync(property, SessionUserID, SessionRole);
                if (result == PropertySaveResult.Saved)
                {
                    await SaveImages(property.ID, imageFile, imageUrl, extraImages, extraUrls);
                    TempData["Success"] = "Property listed successfully!";
                    return RedirectToAction(nameof(Index));
                }

                if (result == PropertySaveResult.OwnerNotFound)
                    ModelState.AddModelError("OwnerID", "Selected owner does not exist.");
                if (result == PropertySaveResult.RoomsExceedBedrooms)
                    ModelState.AddModelError("AvailableRooms", "Available rooms cannot exceed total bedrooms.");
            }

            BuildDropdowns(property);
            await LoadOwnerDropdownAsync(property.OwnerID);

            return View(property);
        }

        public async Task<IActionResult> Edit(string? id)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (id == null) return NotFound();

            var property = await _propertyService.GetByIdAsync(id);
            if (property == null) return NotFound();

            if (IsOwner && property.OwnerID != SessionUserID)
            {
                TempData["Error"] = "You can only edit your own properties.";
                return RedirectToAction(nameof(Index));
            }
            if (IsTenant)
            {
                TempData["Error"] = "Tenants cannot edit properties.";
                return RedirectToAction(nameof(Index));
            }

            BuildDropdowns(property);
            if (IsAdmin) await LoadOwnerDropdownAsync(property.OwnerID);

            return View(property);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            string id, Property property,
            IFormFile? imageFile, string? imageUrl,
            List<IFormFile>? extraImages, List<string>? extraUrls,
            List<string>? deleteImageIds)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (IsTenant) return Forbid();
            if (id != property.ID) return NotFound();

            ModelState.Remove("Owner"); ModelState.Remove("Image");
            ModelState.Remove("PropertyAmenity"); ModelState.Remove("Wishlist");
            ModelState.Remove("Requests"); ModelState.Remove("Reviews"); ModelState.Remove("Messages");

            if (ModelState.IsValid)
            {
                try
                {
                    var result = await _propertyService.UpdateAsync(id, property, SessionUserID, SessionRole);
                    if (result == PropertySaveResult.NotFound) return NotFound();
                    if (result == PropertySaveResult.NotOwner)
                    {
                        TempData["Error"] = "You can only edit your own properties.";
                        return RedirectToAction(nameof(Index));
                    }
                    if (result == PropertySaveResult.RoomsExceedBedrooms)
                    {
                        ModelState.AddModelError("AvailableRooms", "Available rooms cannot exceed total bedrooms.");
                    }
                    else
                    {
                        if (deleteImageIds?.Any() == true)
                            await _propertyService.DeleteImagesAsync(id, deleteImageIds);

                        await SaveImages(id, imageFile, imageUrl, extraImages, extraUrls);

                        TempData["Success"] = "Property updated.";
                        return RedirectToAction(nameof(Index));
                    }
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_propertyService.Exists(id)) return NotFound();
                    throw;
                }
            }

            property.Image = await _propertyService.GetImagesAsync(id);
            BuildDropdowns(property);
            if (IsAdmin) await LoadOwnerDropdownAsync(property.OwnerID);

            return View(property);
        }

        public async Task<IActionResult> Delete(string? id)
        {
            if (id == null) return NotFound();
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (IsTenant) { TempData["Error"] = "Tenants cannot delete properties."; return RedirectToAction(nameof(Index)); }

            var property = await _propertyService.GetDetailsAsync(id);
            if (property == null) return NotFound();

            if (IsOwner && property.OwnerID != SessionUserID)
            {
                TempData["Error"] = "You can only delete your own properties.";
                return RedirectToAction(nameof(Index));
            }

            return View(property);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (IsTenant) return Forbid();

            var result = await _propertyService.DeleteAsync(id, SessionUserID, SessionRole);
            if (result == PropertySaveResult.NotOwner)
            { TempData["Error"] = "Access denied."; return RedirectToAction(nameof(Index)); }
            if (result == PropertySaveResult.Saved)
                TempData["Success"] = "Property deleted.";

            return RedirectToAction(nameof(Index));
        }
    }
}
