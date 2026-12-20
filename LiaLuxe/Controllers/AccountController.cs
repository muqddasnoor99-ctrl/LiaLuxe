
using Microsoft.AspNetCore.Authorization;
using LiaLuxe.Models.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
namespace LiaLuxe.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;

        public AccountController(
            UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = new IdentityUser
            {
                UserName = model.Email,
                Email = model.Email
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                await _userManager.AddClaimAsync(
                    user, new Claim("FullName", model.FullName));

                await _signInManager.SignInAsync(user, isPersistent: false);

                return RedirectToAction("Welcome", "Home");
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);

            return View(model);
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var result = await _signInManager.PasswordSignInAsync(
                model.Email,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: false);

            if (result.Succeeded)
                return RedirectToAction("Welcome", "Home");

            ModelState.AddModelError("", "Invalid email or password.");
            return View(model);
        }

        [Authorize]
        [HttpGet]
        public IActionResult Profile()
        {
            ViewBag.FullName = User.FindFirst("FullName")?.Value ?? User.Identity?.Name;
            ViewBag.Email = User.Identity?.Name;

            return View();
        }


        [Authorize]
        [HttpGet]
        public IActionResult EditProfile()
        {
            ViewBag.FullName = User.FindFirst("FullName")?.Value ?? User.Identity?.Name;
            ViewBag.Email = User.Identity?.Name;

            return View();
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
            {
                ModelState.AddModelError("", "Full Name is required.");
                ViewBag.FullName = fullName;
                ViewBag.Email = User.Identity?.Name;
                return View();
            }

            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var oldClaim = (await _userManager.GetClaimsAsync(user))
                .FirstOrDefault(c => c.Type == "FullName");

            if (oldClaim != null)
                await _userManager.RemoveClaimAsync(user, oldClaim);

            await _userManager.AddClaimAsync(
                user, new Claim("FullName", fullName.Trim()));

            await _signInManager.RefreshSignInAsync(user);

            return RedirectToAction("Profile");
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Welcome", "Home");
        }
    }
}
