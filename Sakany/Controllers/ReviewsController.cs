using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sakany.Models;
using Sakany.Services;

namespace Sakany.Controllers
{
    public class ReviewsController : Controller
    {
        private readonly IReviewService _reviewService;

        public ReviewsController(IReviewService reviewService)
        {
            _reviewService = reviewService;
        }

        private string? SessionUserID => HttpContext.Session.GetString("UserID");
        private string? SessionRole => HttpContext.Session.GetString("UserRole");
        private bool IsLoggedIn => SessionUserID != null;
        private bool IsOwner => SessionRole == "Owner";
        private bool IsTenant => SessionRole == "Tenant";

        public async Task<IActionResult> Index(int pageNumber = 1)
        {
            var paginatedResult = await _reviewService.GetReviewsAsync(
                SessionUserID, SessionRole, pageNumber, pageSize: 9);

            ViewBag.CurrentPage = paginatedResult.PageIndex;
            ViewBag.TotalPages = paginatedResult.TotalPages;
            ViewBag.TotalCount = paginatedResult.TotalCount;

            return View(paginatedResult.Items);
        }

        public async Task<IActionResult> Details(string id)
        {
            if (id == null) return NotFound();

            var review = await _reviewService.GetByIdAsync(id);
            if (review == null) return NotFound();

            if (IsTenant && review.ClientID != SessionUserID)
            {
                TempData["Error"] = "You can only view your own reviews.";
                return RedirectToAction(nameof(Index));
            }

            return View(review);
        }

        public async Task<IActionResult> Create(string? requestId, string? propertyId)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (!IsTenant)
            {
                TempData["Error"] = "Only tenants can write reviews.";
                return RedirectToAction(nameof(Index));
            }

            var approvedRequests = await _reviewService.GetReviewableRequestsAsync(SessionUserID!);
            if (!approvedRequests.Any())
            {
                TempData["Error"] = "You need an approved rental request to leave a review.";
                return RedirectToAction(nameof(Index));
            }

            ViewData["RequestID"] = new SelectList(
                approvedRequests.Select(r => new { r.ID, Display = r.Property?.Address ?? r.ID }),
                "ID", "Display", requestId);

            if (!string.IsNullOrEmpty(requestId))
            {
                var req = approvedRequests.FirstOrDefault(r => r.ID == requestId);
                ViewBag.PreselectedPropertyId = req?.PropertyID;
                ViewBag.PreselectedPropertyAddress = req?.Property?.Address;
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("RequestID,Rate,Description")] Review review)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (!IsTenant)
            {
                TempData["Error"] = "Only tenants can write reviews.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.Remove("Client");
            ModelState.Remove("Property");
            ModelState.Remove("Request");
            ModelState.Remove("ID");
            ModelState.Remove("Date");
            ModelState.Remove("ClientID");
            ModelState.Remove("PropertyID");

            if (ModelState.IsValid)
            {
                var result = await _reviewService.CreateAsync(review, SessionUserID!);
                if (result == ReviewCreateResult.Created)
                {
                    TempData["Success"] = "Review submitted successfully!";
                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError("", result switch
                {
                    ReviewCreateResult.InvalidRequest => "Invalid request selected.",
                    ReviewCreateResult.RequestNotApproved => "You can only review properties with an approved request.",
                    _ => "You have already reviewed this request."
                });
            }

            var approvedRequests = await _reviewService.GetReviewableRequestsAsync(SessionUserID!);
            ViewData["RequestID"] = new SelectList(
                approvedRequests.Select(r => new { r.ID, Display = r.Property?.Address ?? r.ID }),
                "ID", "Display", review.RequestID);

            return View(review);
        }

        public async Task<IActionResult> Edit(string id)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (id == null) return NotFound();

            var review = await _reviewService.GetByIdAsync(id);
            if (review == null) return NotFound();

            if (IsTenant && review.ClientID != SessionUserID)
            {
                TempData["Error"] = "You can only edit your own reviews.";
                return RedirectToAction(nameof(Index));
            }
            if (IsOwner)
            {
                TempData["Error"] = "Owners cannot edit reviews.";
                return RedirectToAction(nameof(Index));
            }

            return View(review);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("ID,Rate,Description")] Review review)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (IsOwner) return Forbid();
            if (id != review.ID) return NotFound();

            ModelState.Remove("Client");
            ModelState.Remove("Property");
            ModelState.Remove("Request");
            ModelState.Remove("ClientID");
            ModelState.Remove("PropertyID");
            ModelState.Remove("RequestID");
            ModelState.Remove("Date");

            if (ModelState.IsValid)
            {
                try
                {
                    var result = await _reviewService.UpdateAsync(id, review, SessionUserID, IsTenant);
                    if (result == ReviewUpdateResult.NotFound) return NotFound();
                    if (result == ReviewUpdateResult.NotOwner)
                    {
                        TempData["Error"] = "You can only edit your own reviews.";
                        return RedirectToAction(nameof(Index));
                    }
                    TempData["Success"] = "Review updated.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_reviewService.Exists(id)) return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }

            return View(review);
        }

        public async Task<IActionResult> Delete(string id)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (id == null) return NotFound();

            var review = await _reviewService.GetByIdAsync(id);
            if (review == null) return NotFound();

            if (IsTenant && review.ClientID != SessionUserID)
            {
                TempData["Error"] = "You can only delete your own reviews.";
                return RedirectToAction(nameof(Index));
            }
            if (IsOwner)
            {
                TempData["Error"] = "Owners cannot delete reviews.";
                return RedirectToAction(nameof(Index));
            }

            return View(review);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (IsOwner) return Forbid();

            var result = await _reviewService.DeleteAsync(id, SessionUserID, IsTenant);
            if (result == ReviewUpdateResult.NotOwner)
            {
                TempData["Error"] = "You can only delete your own reviews.";
                return RedirectToAction(nameof(Index));
            }
            if (result == ReviewUpdateResult.Updated)
                TempData["Success"] = "Review deleted.";

            return RedirectToAction(nameof(Index));
        }
    }
}
