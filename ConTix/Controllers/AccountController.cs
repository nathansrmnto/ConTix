using ConTix.Models;
using ConTix.ViewModels;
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
        return RedirectToAction("Index", "Concerts");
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

    [HttpPost]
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
                : RedirectToAction("Index", "Concerts");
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
                : RedirectToAction("Index", "Concerts");
        }

        ModelState.AddModelError(
            string.Empty,
            result.IsLockedOut
                ? "This account is temporarily locked. Try again later."
                : "Invalid email or password.");
        return View(viewName, model);
    }
}
