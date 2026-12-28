using Microsoft.AspNetCore.Mvc;
using Sakany.Models;
using Sakany.Services;

namespace Sakany.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAccountService _accountService;

        public AccountController(IAccountService accountService)
        {
            _accountService = accountService;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (HttpContext.Session.GetString("UserID") != null)
                return RedirectToAction("Index", "Home");

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password, string? returnUrl = null)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("", "Email and password are required.");
                return View();
            }

            var user = await _accountService.LoginAsync(email, password);
            if (user == null)
            {
                ModelState.AddModelError("", "Invalid email or password.");
                return View();
            }

            SetSession(user);
            TempData["Success"] = $"Welcome back, {user.Name}!";

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return user.Role switch
            {
                UserRole.Admin => RedirectToAction("Index", "Dashboard"),
                UserRole.Owner => RedirectToAction("Index", "Property"),
                _ => RedirectToAction("Index", "Home")
            };
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (HttpContext.Session.GetString("UserID") != null)
                return RedirectToAction("Index", "Home");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(string name, string email, string password,
                                                   string phone, UserRole role)
        {
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("", "Name, email, and password are required.");
                return View();
            }

            if (password.Length < 6)
            {
                ModelState.AddModelError("", "Password must be at least 6 characters.");
                return View();
            }

            var (result, user) = await _accountService.RegisterAsync(name, email, password, phone, role);
            if (result == RegisterResult.EmailExists)
            {
                ModelState.AddModelError("", "An account with this email already exists.");
                return View();
            }

            SetSession(user!);
            TempData["Success"] = $"Account created successfully! Welcome, {user!.Name}!";
            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            TempData["Success"] = "You have been logged out.";
            return RedirectToAction("Index", "Home");
        }

        public async Task<IActionResult> Profile()
        {
            var userId = HttpContext.Session.GetString("UserID");
            if (userId == null)
                return RedirectToAction("Login");

            var user = await _accountService.GetProfileAsync(userId);
            if (user == null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Login");
            }

            return View(user);
        }

        [HttpGet]
        public async Task<IActionResult> EditProfile()
        {
            var userId = HttpContext.Session.GetString("UserID");
            if (userId == null)
                return RedirectToAction("Login");

            var user = await _accountService.GetByIdAsync(userId);
            if (user == null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Login");
            }

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(string name, string phone, string? newPassword)
        {
            var userId = HttpContext.Session.GetString("UserID");
            if (userId == null)
                return RedirectToAction("Login");

            if (string.IsNullOrWhiteSpace(name))
            {
                var current = await _accountService.GetByIdAsync(userId);
                if (current == null)
                {
                    HttpContext.Session.Clear();
                    return RedirectToAction("Login");
                }
                ModelState.AddModelError("", "Name is required.");
                return View(current);
            }

            var (result, user) = await _accountService.EditProfileAsync(userId, name, phone, newPassword);
            if (result == EditProfileResult.NotFound)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Login");
            }
            if (result == EditProfileResult.PasswordTooShort)
            {
                ModelState.AddModelError("", "Password must be at least 6 characters.");
                return View(user);
            }

            HttpContext.Session.SetString("UserName", user!.Name);
            TempData["Success"] = "Profile updated successfully.";
            return RedirectToAction("Profile");
        }

        private void SetSession(User user)
        {
            HttpContext.Session.SetString("UserID", user.ID);
            HttpContext.Session.SetString("UserName", user.Name);
            HttpContext.Session.SetString("UserRole", user.Role.ToString());
            HttpContext.Session.SetString("UserEmail", user.Email);
        }
    }
}
