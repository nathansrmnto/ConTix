using ConTix.Data;
using ConTix.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConTix.Controllers;

[Authorize(Roles = "Customer")]
public class RegistrationsController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager) : Controller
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
}
