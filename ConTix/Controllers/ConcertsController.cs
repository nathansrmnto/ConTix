using ConTix.Data;
using ConTix.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConTix.Controllers;

public class ConcertsController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var concerts = await db.Concerts
            .Where(concert =>
                concert.Status == ConcertStatus.Upcoming &&
                concert.EventDateUtc > DateTime.UtcNow)
            .Include(concert => concert.TicketCategories)
            .AsNoTracking()
            .OrderBy(concert => concert.EventDateUtc)
            .ToListAsync();
        return View(concerts);
    }

    public async Task<IActionResult> Details(int id)
    {
        var concert = await db.Concerts
            .Include(item => item.TicketCategories)
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id);
        return concert is null ? NotFound() : View(concert);
    }
}
