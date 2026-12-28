using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Sakany.Models;
using Sakany.Services;

namespace Sakany.Controllers
{
    public class ReportController : Controller
    {
        private readonly IReportService _reportService;

        public ReportController(IReportService reportService)
        {
            _reportService = reportService;
        }

        private string? SessionUserID => HttpContext.Session.GetString("UserID");
        private string? SessionRole => HttpContext.Session.GetString("UserRole");
        private bool IsLoggedIn => SessionUserID != null;
        private bool IsAdmin => SessionRole == "Admin";

        public async Task<IActionResult> Index()
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");

            return View(await _reportService.GetReportsAsync(SessionUserID!, IsAdmin));
        }

        public async Task<IActionResult> Details(string id)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (id == null) return NotFound();

            var report = await _reportService.GetByIdAsync(id);
            if (report == null) return NotFound();

            if (!IsAdmin && report.ReporterID != SessionUserID)
            {
                TempData["Error"] = "Access denied. You can only view your own reports.";
                return RedirectToAction(nameof(Index));
            }

            return View(report);
        }

        public async Task<IActionResult> Create(string? propertyId = null)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");

            await LoadPropertyDropdownAsync(propertyId);

            return View(new Report { PropertyID = propertyId ?? "" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("PropertyID,Reason")] Report report)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");

            ModelState.Remove("Reporter");
            ModelState.Remove("Property");
            ModelState.Remove("ID");
            ModelState.Remove("Status");
            ModelState.Remove("CreatedAt");
            ModelState.Remove("ReporterID");

            if (ModelState.IsValid)
            {
                var result = await _reportService.CreateAsync(report, SessionUserID!, SessionRole);
                if (result == ReportCreateResult.Created)
                {
                    TempData["Success"] = "Report submitted successfully. An administrator will review it shortly.";
                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError("PropertyID", result == ReportCreateResult.PropertyNotFound
                    ? "Selected property not found."
                    : "You can only report issues for your own properties.");
            }

            await LoadPropertyDropdownAsync(report.PropertyID);

            return View(report);
        }

        public async Task<IActionResult> Edit(string id)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (!IsAdmin) { TempData["Error"] = "Only administrators can update report status."; return RedirectToAction(nameof(Index)); }
            if (id == null) return NotFound();

            var report = await _reportService.GetByIdAsync(id);
            if (report == null) return NotFound();

            return View(report);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, ReportStatus status)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (!IsAdmin) return Forbid();

            if (!await _reportService.UpdateStatusAsync(id, status)) return NotFound();

            TempData["Success"] = "Report status updated.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(string id)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (id == null) return NotFound();

            var report = await _reportService.GetByIdAsync(id);
            if (report == null) return NotFound();

            if (!IsAdmin && report.ReporterID != SessionUserID)
            {
                TempData["Error"] = "Access denied.";
                return RedirectToAction(nameof(Index));
            }

            return View(report);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");

            var result = await _reportService.DeleteAsync(id, SessionUserID!, IsAdmin);
            if (result == ReportDeleteResult.AccessDenied)
            {
                TempData["Error"] = "Access denied.";
                return RedirectToAction(nameof(Index));
            }
            if (result == ReportDeleteResult.Deleted)
                TempData["Success"] = "Report deleted.";

            return RedirectToAction(nameof(Index));
        }

        private async Task LoadPropertyDropdownAsync(string? selectedPropertyId)
        {
            var properties = await _reportService.GetReportablePropertiesAsync(SessionUserID!, SessionRole);

            ViewData["PropertyID"] = new SelectList(
                properties.Select(p => new { p.ID, Display = $"{p.Address} - {p.City} ({p.Type})" }),
                "ID", "Display", selectedPropertyId);
        }
    }
}
