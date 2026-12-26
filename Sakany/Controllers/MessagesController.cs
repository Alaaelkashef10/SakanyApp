using Microsoft.AspNetCore.Mvc;
using Sakany.Services;

namespace Sakany.Controllers
{
    public class MessagesController : Controller
    {
        private readonly IMessageService _messageService;

        public MessagesController(IMessageService messageService)
        {
            _messageService = messageService;
        }

        private string? SessionUserID => HttpContext.Session.GetString("UserID");
        private string? SessionUserName => HttpContext.Session.GetString("UserName");
        private bool IsLoggedIn => SessionUserID != null;

        public async Task<IActionResult> Inbox()
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");

            ViewBag.Threads = await _messageService.GetThreadsAsync(SessionUserID!);
            return View();
        }

        public async Task<IActionResult> Conversation(string propertyId, string otherUserId)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");

            var (property, otherUser, messages) =
                await _messageService.GetConversationAsync(SessionUserID!, propertyId, otherUserId);
            if (property == null || otherUser == null) return NotFound();

            ViewBag.Property = property;
            ViewBag.OtherUser = otherUser;
            ViewBag.Messages = messages;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(string propertyId, string receiverId, string messageText)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");

            if (string.IsNullOrWhiteSpace(messageText))
            {
                TempData["Error"] = "Message cannot be empty.";
                return RedirectToAction(nameof(Conversation), new { propertyId, otherUserId = receiverId });
            }

            var sent = await _messageService.SendAsync(
                SessionUserID!, SessionUserName, propertyId, receiverId, messageText);
            if (!sent)
            { TempData["Error"] = "Invalid property or recipient."; return RedirectToAction(nameof(Inbox)); }

            return RedirectToAction(nameof(Conversation), new { propertyId, otherUserId = receiverId });
        }

        public async Task<IActionResult> Start(string propertyId)
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");

            var property = await _messageService.GetPropertyAsync(propertyId);
            if (property == null) return NotFound();

            if (property.OwnerID == SessionUserID)
            { TempData["Error"] = "You cannot message yourself."; return RedirectToAction("Details", "Property", new { id = propertyId }); }

            return RedirectToAction(nameof(Conversation), new { propertyId, otherUserId = property.OwnerID });
        }

        public async Task<IActionResult> UnreadCount()
        {
            if (!IsLoggedIn) return Json(0);

            return Json(await _messageService.GetUnreadCountAsync(SessionUserID!));
        }
    }
}
