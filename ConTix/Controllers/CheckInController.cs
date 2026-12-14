using ConTix.Models;
using ConTix.Services;
using ConTix.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ConTix.Controllers;

[Authorize(Roles = "Administrator,Staff")]
public sealed class CheckInController(
    TicketService ticketService,
    UserManager<ApplicationUser> userManager) : Controller
{
    [HttpGet]
    public IActionResult Index() => View(new CheckInViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(
        CheckInViewModel model,
        CancellationToken cancellationToken)
    {
        var staffUserId = userManager.GetUserId(User);
        if (staffUserId is null)
        {
            return Challenge();
        }
        if (string.IsNullOrWhiteSpace(model.Code))
        {
            ModelState.AddModelError(nameof(model.Code), "Enter a ticket code.");
            return View(model);
        }

        model.Result = await ticketService.CheckInAsync(
            model.Code.Trim().ToUpperInvariant(),
            staffUserId,
            model.EventId,
            cancellationToken);
        return View(model);
    }
}
