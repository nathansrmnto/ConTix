using ConTix.Data;
using ConTix.Models;
using ConTix.Services;
using ConTix.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConTix.Controllers;

[Authorize(Roles = "Customer")]
public class RegistrationsController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    TicketRegistrationService registrationService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        var registrations = await db.Registrations
            .Where(registration => registration.UserId == userId)
            .Include(registration => registration.TicketCategory)
            .ThenInclude(category => category.Concert)
            .AsNoTracking()
            .OrderByDescending(registration => registration.CreatedAtUtc)
            .ToListAsync();
        return View(registrations);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RegistrationRequestViewModel model)
    {
        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            var invalidRequestConcertId = await FindConcertIdAsync(model.TicketCategoryId);
            if (invalidRequestConcertId is null)
            {
                return NotFound();
            }
            TempData["Error"] = "Choose a quantity between 1 and 10.";
            return RedirectToAction("Details", "Concerts", new { id = invalidRequestConcertId.Value });
        }

        var attempt = await registrationService.RegisterAsync(
            userId,
            model.TicketCategoryId,
            model.Quantity);
        switch (attempt.Status)
        {
            case RegistrationAttemptStatus.Registered:
                TempData["Success"] = $"Registration confirmed. Your code is {attempt.Registration!.ConfirmationCode}.";
                return RedirectToAction(nameof(Index));
            case RegistrationAttemptStatus.CategoryNotFound:
                return NotFound();
            case RegistrationAttemptStatus.InvalidQuantity:
                TempData["Error"] = "Choose a quantity between 1 and 10.";
                break;
            case RegistrationAttemptStatus.ConcertUnavailable:
                TempData["Error"] = "This concert is no longer accepting registrations.";
                break;
            case RegistrationAttemptStatus.NotEnoughCapacity:
                TempData["Error"] = "There is not enough capacity for that quantity.";
                break;
            default:
                throw new InvalidOperationException("Unexpected ticket registration result.");
        }

        var concertId = await FindConcertIdAsync(model.TicketCategoryId);
        return concertId is null
            ? NotFound()
            : RedirectToAction("Details", "Concerts", new { id = concertId.Value });
    }

    private async Task<int?> FindConcertIdAsync(int ticketCategoryId) =>
        await db.TicketCategories
            .Where(category => category.Id == ticketCategoryId)
            .Select(category => (int?)category.ConcertId)
            .SingleOrDefaultAsync();
}
