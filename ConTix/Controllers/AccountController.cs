using ConTix.Models;
using ConTix.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ConTix.Controllers;

public class AccountController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ILogger<AccountController> logger) : Controller
{
    [HttpGet]
    public IActionResult Register() =>
        User.Identity?.IsAuthenticated == true
            ? RedirectToAction("Index", "Concerts")
            : View(new RegisterViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Concerts");
        }
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName.Trim()
        };
        var createResult = await userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        var roleResult = await userManager.AddToRoleAsync(user, "Customer");
        if (!roleResult.Succeeded)
        {
            var deleteResult = await userManager.DeleteAsync(user);
            if (!deleteResult.Succeeded)
            {
                logger.LogError(
                    "Could not remove customer {UserId} after role assignment failed: {Errors}",
                    user.Id,
                    string.Join("; ", deleteResult.Errors.Select(error => error.Description)));
            }
            foreach (var error in roleResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        await signInManager.SignInAsync(user, isPersistent: false);
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null) =>
        RenderLogin(returnUrl, "Customer");

    [HttpGet("/Admin/Login")]
    public IActionResult AdminLogin(string? returnUrl = null) =>
        RenderLogin(returnUrl, "Administrator");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Login(LoginViewModel model) =>
        SignInAsync(model, "Customer", "Administrator", nameof(Login));

    [HttpPost("/Admin/Login")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> AdminLogin(LoginViewModel model) =>
        SignInAsync(model, "Administrator", "Customer", nameof(AdminLogin));

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        return View(new ProfileViewModel
        {
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber
        });
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            model.Email = user.Email ?? string.Empty;
            return View(model);
        }

        user.FullName = model.FullName.Trim();
        user.PhoneNumber = model.PhoneNumber?.Trim();
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            model.Email = user.Email ?? string.Empty;
            return View(model);
        }

        await signInManager.RefreshSignInAsync(user);
        TempData["Success"] = "Your profile was updated.";
        return RedirectToAction(nameof(Profile));
    }

    [Authorize]
    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var result = await userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        await signInManager.RefreshSignInAsync(user);
        TempData["Success"] = "Your password was changed.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Concerts");
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();

    private IActionResult RenderLogin(string? returnUrl, string requiredRole)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return User.IsInRole("Administrator")
                ? RedirectToAction("Index", "Admin")
                : RedirectToAction("Index", "Dashboard");
        }

        ViewData["LoginRole"] = requiredRole;
        return requiredRole == "Administrator"
            ? View("AdminLogin", new LoginViewModel { ReturnUrl = returnUrl })
            : View("Login", new LoginViewModel { ReturnUrl = returnUrl });
    }

    private async Task<IActionResult> SignInAsync(
        LoginViewModel model,
        string requiredRole,
        string disallowedRole,
        string viewName)
    {
        ViewData["LoginRole"] = requiredRole;
        if (!ModelState.IsValid)
        {
            return View(viewName, model);
        }

        var user = await userManager.FindByEmailAsync(model.Email);
        if (user is null ||
            !await userManager.IsInRoleAsync(user, requiredRole) ||
            await userManager.IsInRoleAsync(user, disallowedRole))
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(viewName, model);
        }

        var result = await signInManager.PasswordSignInAsync(
            user, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            logger.LogInformation("{AccountRole} signed in.", requiredRole);
            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return LocalRedirect(model.ReturnUrl);
            }

            return requiredRole == "Administrator"
                ? RedirectToAction("Index", "Admin")
                : RedirectToAction("Index", "Dashboard");
        }

        ModelState.AddModelError(
            string.Empty,
            result.IsLockedOut
                ? "This account is temporarily locked. Try again later."
                : "Invalid email or password.");
        return View(viewName, model);
    }
}
