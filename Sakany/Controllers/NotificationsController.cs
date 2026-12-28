using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sakany.Models;
using Sakany.Services;

namespace Sakany.Controllers
{
    public class NotificationsController : Controller
    {
        private readonly INotificationService _notificationService;

        public NotificationsController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        private string? SessionUserID => HttpContext.Session.GetString("UserID");
        private bool IsLoggedIn => SessionUserID != null;

        public async Task<IActionResult> Index()
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");

            return View(await _notificationService.GetUserNotificationsAsync(SessionUserID!));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkRead(string id)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");

            await _notificationService.MarkReadAsync(id, SessionUserID!);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllRead()
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");

            await _notificationService.MarkAllReadAsync(SessionUserID!);
            TempData["Success"] = "All notifications marked as read.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Details(string id)
        {
            if (id == null) return NotFound();

            var notification = await _notificationService.GetByIdAsync(id, includeUser: true);
            if (notification == null) return NotFound();

            return View(notification);
        }

        public async Task<IActionResult> Create()
        {
            ViewData["UserID"] = new SelectList(await _notificationService.GetUsersAsync(), "ID", "Name");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("ID,UserID,Title,Body,IsRead,CreatedAt")] Notification notification)
        {
            if (ModelState.IsValid)
            {
                await _notificationService.CreateAsync(notification);
                return RedirectToAction(nameof(Index));
            }
            ViewData["UserID"] = new SelectList(await _notificationService.GetUsersAsync(), "ID", "Name", notification.UserID);
            return View(notification);
        }

        public async Task<IActionResult> Edit(string id)
        {
            if (id == null) return NotFound();

            var notification = await _notificationService.GetByIdAsync(id);
            if (notification == null) return NotFound();

            ViewData["UserID"] = new SelectList(await _notificationService.GetUsersAsync(), "ID", "Name", notification.UserID);
            return View(notification);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("ID,UserID,Title,Body,IsRead,CreatedAt")] Notification notification)
        {
            if (id != notification.ID) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    await _notificationService.UpdateAsync(notification);
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_notificationService.Exists(notification.ID))
                        return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["UserID"] = new SelectList(await _notificationService.GetUsersAsync(), "ID", "ID", notification.UserID);
            return View(notification);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");

            await _notificationService.DeleteAsync(id, SessionUserID!);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ClearAll()
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");

            await _notificationService.ClearAllAsync(SessionUserID!);
            TempData["Success"] = "All cleared.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> UnreadCount()
        {
            if (!IsLoggedIn) return Json(0);

            return Json(await _notificationService.GetUnreadCountAsync(SessionUserID!));
        }
    }
}
