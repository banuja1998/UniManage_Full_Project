using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using UniManage.Models;
using UniManage.Services;
using UniManage.ViewModels;

namespace UniManage.Controllers
{
    public class AccountController : Controller
    {
        private readonly AuthService _authService;

        public AccountController(AuthService authService)
        {
            _authService = authService;
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View(new LoginViewModel { Role = UserRole.Student });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _authService.ValidateUserAsync(model);

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid login details.");
                return View(model);
            }

            await _authService.SignInAsync(HttpContext, user);

            return user.Role switch
            {
                UserRole.Student => RedirectToAction("Dashboard", "Student"),
                UserRole.Lecturer => RedirectToAction("Dashboard", "Lecturer"),
                UserRole.Administrator => RedirectToAction("Dashboard", "Admin"),
                _ => RedirectToAction(nameof(Login))
            };
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View(new RegisterViewModel { Role = UserRole.Student });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var result = await _authService.RegisterAsync(model);

            if (!result.success)
            {
                ModelState.AddModelError(string.Empty, result.message);
                return View(model);
            }

            TempData["Success"] = result.message;
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}