using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sakany.Models;
using Sakany.Services;

namespace Sakany.Controllers
{
    public class RequestsController : Controller
    {
        private readonly IRentalRequestService _requestService;

        public RequestsController(IRentalRequestService requestService)
        {
            _requestService = requestService;
        }

        private string? SessionUserID => HttpContext.Session.GetString("UserID");
        private string? SessionRole => HttpContext.Session.GetString("UserRole");
        private bool IsLoggedIn => SessionUserID != null;
        private bool IsAdmin => SessionRole == "Admin";
        private bool IsOwner => SessionRole == "Owner";
        private bool IsTenant => SessionRole == "Tenant";

        public async Task<IActionResult> Index(int pageNumber = 1)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");

            var paginatedResult = await _requestService.GetRequestsAsync(
                SessionUserID!, SessionRole, pageNumber, pageSize: 10);

            ViewBag.CurrentPage = paginatedResult.PageIndex;
            ViewBag.TotalPages = paginatedResult.TotalPages;
            ViewBag.TotalCount = paginatedResult.TotalCount;

            return View(paginatedResult.Items);
        }

        public async Task<IActionResult> Details(string id)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (id == null) return NotFound();

            var request = await _requestService.GetByIdAsync(id);
            if (request == null) return NotFound();

            if (IsTenant && request.ClientID != SessionUserID)
            { TempData["Error"] = "Access denied."; return RedirectToAction(nameof(Index)); }

            if (IsOwner && request.Property?.OwnerID != SessionUserID)
            { TempData["Error"] = "Access denied."; return RedirectToAction(nameof(Index)); }

            return View(request);
        }

        public async Task<IActionResult> Create(string? propertyId)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (!IsTenant)
            {
                TempData["Error"] = "Only tenants can submit rental requests.";
                return RedirectToAction(nameof(Index));
            }

            await LoadPropertyDropdownAsync(propertyId);
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("PropertyID")] Request request)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (!IsTenant)
            {
                TempData["Error"] = "Only tenants can submit requests.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.Remove("Client"); ModelState.Remove("Property");
            ModelState.Remove("Review"); ModelState.Remove("Contract");
            ModelState.Remove("ID"); ModelState.Remove("Date");
            ModelState.Remove("ClientID");

            if (ModelState.IsValid)
            {
                var result = await _requestService.CreateAsync(
                    request, SessionUserID!, HttpContext.Session.GetString("UserName"));

                if (result == RequestCreateResult.Created)
                {
                    TempData["Success"] = "Rental request submitted!";
                    return RedirectToAction(nameof(Index));
                }

                if (result.HasFlag(RequestCreateResult.PropertyNotFound))
                    ModelState.AddModelError("", "Property not found.");
                if (result.HasFlag(RequestCreateResult.PropertyUnavailable))
                    ModelState.AddModelError("", "This property is no longer available.");
                if (result.HasFlag(RequestCreateResult.NoAvailableRooms))
                    ModelState.AddModelError("", "No available rooms in this property.");
                if (result.HasFlag(RequestCreateResult.AlreadyPending))
                    ModelState.AddModelError("", "You already have a pending request for this property.");
            }

            await LoadPropertyDropdownAsync(request.PropertyID);
            return View(request);
        }

        public async Task<IActionResult> Edit(string id)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (IsTenant)
            {
                TempData["Error"] = "Tenants cannot edit requests.";
                return RedirectToAction(nameof(Index));
            }
            if (id == null) return NotFound();

            var request = await _requestService.GetByIdAsync(id);
            if (request == null) return NotFound();

            if (IsOwner && request.Property?.OwnerID != SessionUserID)
            {
                TempData["Error"] = "You can only manage your own property requests.";
                return RedirectToAction(nameof(Index));
            }

            return View(request);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("ID,Status")] Request request)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (IsTenant)
            {
                TempData["Error"] = "Tenants cannot edit requests.";
                return RedirectToAction(nameof(Index));
            }
            if (id != request.ID) return NotFound();

            ModelState.Remove("Client"); ModelState.Remove("Property");
            ModelState.Remove("Review"); ModelState.Remove("Contract");
            ModelState.Remove("ClientID"); ModelState.Remove("PropertyID");
            ModelState.Remove("Date");

            if (ModelState.IsValid)
            {
                try
                {
                    var result = await _requestService.UpdateStatusAsync(
                        id, request.Status, SessionUserID!, SessionRole);

                    switch (result)
                    {
                        case RequestUpdateResult.NotFound:
                            return NotFound();
                        case RequestUpdateResult.AccessDenied:
                            TempData["Error"] = "Access denied.";
                            return RedirectToAction(nameof(Index));
                        case RequestUpdateResult.NoAvailableRooms:
                            TempData["Error"] = "No available rooms to approve.";
                            return RedirectToAction(nameof(Index));
                        case RequestUpdateResult.UpdatedWithContractExistsWarning:
                            TempData["Warning"] = "A contract already exists for this request.";
                            break;
                        case RequestUpdateResult.UpdatedWithEmailWarning:
                            TempData["Warning"] = "Request approved and contract created, but email could not be sent.";
                            break;
                        default:
                            TempData["Success"] = request.Status == RequestStatus.Rejected
                                ? "Request rejected."
                                : $"Request marked as {request.Status}.";
                            break;
                    }
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_requestService.Exists(request.ID)) return NotFound();
                    throw;
                }

                return RedirectToAction(nameof(Index));
            }

            return View(await _requestService.GetByIdAsync(id));
        }

        public async Task<IActionResult> Delete(string id)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (!IsAdmin)
            {
                TempData["Error"] = "Only admins can delete requests.";
                return RedirectToAction(nameof(Index));
            }
            if (id == null) return NotFound();

            var request = await _requestService.GetByIdAsync(id);
            if (request == null) return NotFound();

            return View(request);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (!IsAdmin)
            {
                TempData["Error"] = "Only admins can delete requests.";
                return RedirectToAction(nameof(Index));
            }

            if (await _requestService.DeleteAsync(id))
                TempData["Success"] = "Request deleted.";

            return RedirectToAction(nameof(Index));
        }

        private async Task LoadPropertyDropdownAsync(string? selectedPropertyId)
        {
            var available = await _requestService.GetAvailablePropertiesAsync();

            ViewData["PropertyID"] = new SelectList(
                available.Select(p => new
                {
                    p.ID,
                    Display = $"{p.Address} — {p.City} (EGP {p.Price:N0})"
                }),
                "ID", "Display", selectedPropertyId);
        }
    }
}
