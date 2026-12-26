using Microsoft.AspNetCore.Mvc;
using Sakany.Models;
using Sakany.Services;

namespace Sakany.Controllers
{
    public class ContractController : Controller
    {
        private readonly IContractService _contractService;

        public ContractController(IContractService contractService)
        {
            _contractService = contractService;
        }

        private string? SessionUserID => HttpContext.Session.GetString("UserID");
        private string? SessionRole => HttpContext.Session.GetString("UserRole");
        private bool IsLoggedIn => SessionUserID != null;
        private bool IsAdmin => SessionRole == "Admin";

        public async Task<IActionResult> Index()
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");

            return View(await _contractService.GetContractsAsync(SessionUserID!, SessionRole));
        }

        public async Task<IActionResult> Details(string id)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (id == null) return NotFound();

            var contract = await _contractService.GetByIdAsync(id);
            if (contract == null) return NotFound();
            if (!IsAdmin && contract.OwnerID != SessionUserID && contract.TenantID != SessionUserID)
            { TempData["Error"] = "Access denied."; return RedirectToAction(nameof(Index)); }

            return View(contract);
        }

        public async Task<IActionResult> Edit(string id)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (!IsAdmin) { TempData["Error"] = "Only admins can edit contracts."; return RedirectToAction(nameof(Index)); }

            var contract = await _contractService.GetByIdAsync(id);
            if (contract == null) return NotFound();

            return View(contract);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, ContractStatus status, DateTime? endDate)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (!IsAdmin) return Forbid();

            if (!await _contractService.UpdateAsync(id, status, endDate)) return NotFound();

            TempData["Success"] = "Contract updated.";
            return RedirectToAction(nameof(Index));
        }
    }
}
