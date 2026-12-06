using ConTix.Data;
using ConTix.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConTix.Controllers;

[Authorize(Roles = "Administrator")]
public class AdminController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.ConcertCount = await db.Concerts.CountAsync();
        ViewBag.RegistrationCount = await db.Registrations.CountAsync();
        ViewBag.UpcomingCount = await db.Concerts.CountAsync(concert =>
            concert.Status == ConcertStatus.Upcoming && concert.EventDateUtc > DateTime.UtcNow);
        return View();
    }
}
