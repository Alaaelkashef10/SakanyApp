using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sakany.Models;
using Sakany.Services;

namespace Sakany.Controllers
{
    public class UserController : Controller
    {
        private readonly IUserService _userService;

        public UserController(IUserService userService)
        {
            _userService = userService;
        }

        private string? SessionUserID => HttpContext.Session.GetString("UserID");
        private string? SessionRole => HttpContext.Session.GetString("UserRole");
        private bool IsLoggedIn => SessionUserID != null;
        private bool IsAdmin => SessionRole == "Admin";

        private IActionResult? AuthGuard()
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Account");
            if (!IsAdmin) { TempData["Error"] = "Admin access required."; return RedirectToAction("Index", "Home"); }
            return null;
        }

        private void LoadRoleList(UserRole? selected = null)
        {
            ViewBag.RoleList = new SelectList(
                Enum.GetValues(typeof(UserRole)).Cast<UserRole>().Select(r => new
                {
                    Value = r.ToString(),
                    Text = r.ToString()
                }), "Value", "Text", selected);
        }

        public async Task<IActionResult> Index()
        {
            var guard = AuthGuard();
            if (guard != null) return guard;

            return View(await _userService.GetAllAsync());
        }

        public async Task<IActionResult> Details(string id)
        {
            var guard = AuthGuard();
            if (guard != null) return guard;
            if (id == null) return NotFound();

            var user = await _userService.GetByIdAsync(id);
            if (user == null) return NotFound();

            return View(user);
        }

        public IActionResult Create()
        {
            var guard = AuthGuard();
            if (guard != null) return guard;

            LoadRoleList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Email,Password,Phone,Role")] User user)
        {
            var guard = AuthGuard();
            if (guard != null) return guard;

            if (ModelState.IsValid)
            {
                var result = await _userService.CreateAsync(user, IsAdmin);
                if (result == UserCreateResult.EmailExists)
                {
                    ModelState.AddModelError("Email", "An account with this email already exists.");
                    LoadRoleList(user.Role);
                    return View(user);
                }

                TempData["Success"] = "User created successfully.";
                return RedirectToAction(nameof(Index));
            }

            LoadRoleList(user.Role);
            return View(user);
        }

        public async Task<IActionResult> Edit(string id)
        {
            var guard = AuthGuard();
            if (guard != null) return guard;
            if (id == null) return NotFound();

            var user = await _userService.GetByIdAsync(id);
            if (user == null) return NotFound();

            LoadRoleList(user.Role);
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("ID,Name,Email,Phone,Role")] User user, string? newPassword)
        {
            var guard = AuthGuard();
            if (guard != null) return guard;
            if (id != user.ID) return NotFound();

            ModelState.Remove("Password");
            ModelState.Remove("newPassword");

            if (ModelState.IsValid)
            {
                try
                {
                    var result = await _userService.UpdateAsync(id, user, newPassword, IsAdmin);
                    if (result == UserUpdateResult.NotFound) return NotFound();
                    if (result == UserUpdateResult.PasswordTooShort)
                    {
                        ModelState.AddModelError("", "Password must be at least 6 characters.");
                        LoadRoleList(user.Role);
                        return View(user);
                    }

                    TempData["Success"] = "User updated successfully.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_userService.Exists(user.ID)) return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }

            LoadRoleList(user.Role);
            return View(user);
        }

        public async Task<IActionResult> Delete(string id)
        {
            var guard = AuthGuard();
            if (guard != null) return guard;
            if (id == null) return NotFound();

            var user = await _userService.GetByIdAsync(id);
            if (user == null) return NotFound();

            if (user.ID == SessionUserID)
            {
                TempData["Error"] = "You cannot delete your own account.";
                return RedirectToAction(nameof(Index));
            }

            return View(user);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var guard = AuthGuard();
            if (guard != null) return guard;

            if (id == SessionUserID)
            {
                TempData["Error"] = "You cannot delete your own account.";
                return RedirectToAction(nameof(Index));
            }

            var result = await _userService.DeleteAsync(id);
            if (result == UserDeleteResult.HasRelatedData)
            {
                TempData["Error"] = "Cannot delete user with existing properties or requests. Remove related data first.";
                return RedirectToAction(nameof(Index));
            }
            if (result == UserDeleteResult.Deleted)
                TempData["Success"] = "User deleted successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}
