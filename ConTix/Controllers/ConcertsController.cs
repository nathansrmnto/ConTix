using ConTix.Data;
using ConTix.Models;
using ConTix.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConTix.Controllers;

public class ConcertsController(
    ApplicationDbContext db,
    ILogger<ConcertsController> logger) : Controller
{
    public async Task<IActionResult> Index(
        string? search,
        string? genre,
        string? venue,
        DateTime? from,
        DateTime? to,
        string sort = "date")
    {
        var concerts = db.Concerts
            .Where(concert =>
                concert.Status == ConcertStatus.Upcoming &&
                concert.EventDateUtc > DateTime.UtcNow)
            .Include(concert => concert.TicketCategories)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            concerts = concerts.Where(concert =>
                concert.Title.Contains(term) || concert.Artist.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(genre))
        {
            concerts = concerts.Where(concert => concert.Genre == genre);
        }
        if (!string.IsNullOrWhiteSpace(venue))
        {
            concerts = concerts.Where(concert => concert.Venue.Contains(venue));
        }
        if (from.HasValue)
        {
            concerts = concerts.Where(concert => concert.EventDateUtc >= from.Value.Date);
        }
        if (to.HasValue && to.Value.Date < DateTime.MaxValue.Date)
        {
            concerts = concerts.Where(concert => concert.EventDateUtc < to.Value.Date.AddDays(1));
        }

        concerts = sort == "title"
            ? concerts.OrderBy(concert => concert.Title)
            : sort == "popular"
                ? concerts.OrderByDescending(concert =>
                    concert.TicketCategories.Sum(category => category.Capacity - category.AvailableQuantity))
                : concerts.OrderBy(concert => concert.EventDateUtc);

        ViewBag.Search = search;
        ViewBag.Genre = genre;
        ViewBag.Venue = venue;
        ViewBag.From = from?.ToString("yyyy-MM-dd");
        ViewBag.To = to?.ToString("yyyy-MM-dd");
        ViewBag.Sort = sort;
        ViewBag.Genres = await db.Concerts
            .Select(concert => concert.Genre)
            .Distinct()
            .OrderBy(item => item)
            .ToListAsync();
        return View(await concerts.ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var concert = await db.Concerts
            .Include(item => item.TicketCategories)
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id);
        return concert is null ? NotFound() : View(concert);
    }

    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Manage()
    {
        var concerts = await db.Concerts
            .Include(concert => concert.TicketCategories)
            .OrderBy(concert => concert.EventDateUtc)
            .ToListAsync();
        return View(concerts);
    }

    [Authorize(Roles = "Administrator")]
    public IActionResult Create()
    {
        var now = DateTime.UtcNow;
        return View(new ConcertFormViewModel
        {
            EventDateUtc = now.AddMonths(1),
            SalesOpenUtc = now,
            SalesCloseUtc = now.AddDays(29)
        });
    }

    [HttpPost]
    [Authorize(Roles = "Administrator")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ConcertFormViewModel model)
    {
        ValidateStatus(model.Status);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        db.Concerts.Add(model.ToConcert());
        await db.SaveChangesAsync();
        TempData["Success"] = "Concert created. Add ticket categories to make it available for sale.";
        return RedirectToAction(nameof(Manage));
    }

    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Edit(int id)
    {
        var concert = await db.Concerts.FindAsync(id);
        return concert is null ? NotFound() : View(ConcertFormViewModel.FromConcert(concert));
    }

    [HttpPost]
    [Authorize(Roles = "Administrator")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ConcertFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        ValidateStatus(model.Status);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var concert = await db.Concerts.FindAsync(id);
        if (concert is null)
        {
            return NotFound();
        }

        var updated = model.ToConcert();
        concert.Title = updated.Title;
        concert.Artist = updated.Artist;
        concert.Description = updated.Description;
        concert.Genre = updated.Genre;
        concert.Venue = updated.Venue;
        concert.PosterUrl = updated.PosterUrl;
        concert.EventDateUtc = updated.EventDateUtc;
        concert.SalesOpenUtc = updated.SalesOpenUtc;
        concert.SalesCloseUtc = updated.SalesCloseUtc;
        concert.Status = updated.Status;
        await db.SaveChangesAsync();
        TempData["Success"] = "Concert updated.";
        return RedirectToAction(nameof(Manage));
    }

    [HttpPost]
    [Authorize(Roles = "Administrator")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var concert = await db.Concerts.FindAsync(id);
        if (concert is null)
        {
            return NotFound();
        }

        db.Concerts.Remove(concert);
        try
        {
            await db.SaveChangesAsync();
            TempData["Success"] = "Concert deleted.";
        }
        catch (DbUpdateException exception)
        {
            logger.LogWarning(
                exception,
                "Concert {ConcertId} could not be deleted because it has related ticket records.",
                id);
            TempData["Error"] = "This concert has ticket, cart, registration, or order records and cannot be deleted. Cancel the event instead.";
        }
        return RedirectToAction(nameof(Manage));
    }

    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> TicketCategories(int id)
    {
        var concert = await db.Concerts
            .Include(item => item.TicketCategories)
            .SingleOrDefaultAsync(item => item.Id == id);
        return concert is null ? NotFound() : View(concert);
    }

    [HttpPost]
    [Authorize(Roles = "Administrator")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddTicketCategory(
        int concertId,
        string name,
        string? description,
        decimal price,
        int capacity)
    {
        var concert = await db.Concerts.FindAsync(concertId);
        if (concert is null)
        {
            return NotFound();
        }
        if (!IsValidTicketCategory(name, price, capacity, minimumCapacity: 1))
        {
            TempData["Error"] = "Enter a ticket category name, a price from 0.01 to 1,000,000, and a capacity from 1 to 1,000,000.";
            return RedirectToAction(nameof(TicketCategories), new { id = concertId });
        }

        db.TicketCategories.Add(new TicketCategory
        {
            ConcertId = concertId,
            Name = name.Trim(),
            Description = description?.Trim(),
            Price = price,
            Capacity = capacity,
            AvailableQuantity = capacity
        });
        await db.SaveChangesAsync();
        TempData["Success"] = "Ticket category added.";
        return RedirectToAction(nameof(TicketCategories), new { id = concertId });
    }

    [HttpPost]
    [Authorize(Roles = "Administrator")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateTicketCategory(
        int id,
        string name,
        string? description,
        decimal price,
        int capacity,
        byte[] rowVersion)
    {
        var category = await db.TicketCategories.FindAsync(id);
        if (category is null)
        {
            return NotFound();
        }
        var concertId = category.ConcertId;
        if (!IsValidTicketCategory(name, price, capacity, minimumCapacity: 0))
        {
            TempData["Error"] = "Enter a ticket category name, a price from 0.01 to 1,000,000, and a non-negative capacity.";
            return RedirectToAction(nameof(TicketCategories), new { id = concertId });
        }
        if (rowVersion.Length == 0 || !category.RowVersion.SequenceEqual(rowVersion))
        {
            TempData["Error"] = "This ticket category changed while you were editing it. Reload and try again.";
            return RedirectToAction(nameof(TicketCategories), new { id = concertId });
        }

        var alreadyAllocated = category.Capacity - category.AvailableQuantity;
        if (capacity < alreadyAllocated)
        {
            TempData["Error"] = "Capacity cannot be lower than the number of tickets already allocated.";
            return RedirectToAction(nameof(TicketCategories), new { id = concertId });
        }

        category.Name = name.Trim();
        category.Description = description?.Trim();
        category.Price = price;
        category.Capacity = capacity;
        category.AvailableQuantity = capacity - alreadyAllocated;
        await db.SaveChangesAsync();
        TempData["Success"] = "Ticket category updated.";
        return RedirectToAction(nameof(TicketCategories), new { id = concertId });
    }

    [HttpPost]
    [Authorize(Roles = "Administrator")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteTicketCategory(int id)
    {
        var category = await db.TicketCategories.FindAsync(id);
        if (category is null)
        {
            return NotFound();
        }
        var concertId = category.ConcertId;
        var hasReferences =
            await db.Registrations.AnyAsync(item => item.TicketCategoryId == id) ||
            await db.CartItems.AnyAsync(item => item.TicketCategoryId == id) ||
            await db.OrderItems.AnyAsync(item => item.TicketCategoryId == id);
        if (hasReferences)
        {
            TempData["Error"] = "This category is referenced by a registration, cart, or order and cannot be deleted.";
            return RedirectToAction(nameof(TicketCategories), new { id = concertId });
        }

        db.TicketCategories.Remove(category);
        await db.SaveChangesAsync();
        TempData["Success"] = "Ticket category deleted.";
        return RedirectToAction(nameof(TicketCategories), new { id = concertId });
    }

    private void ValidateStatus(ConcertStatus status)
    {
        if (!Enum.IsDefined(status))
        {
            ModelState.AddModelError(nameof(ConcertFormViewModel.Status), "Choose a valid concert status.");
        }
    }

    private static bool IsValidTicketCategory(
        string name,
        decimal price,
        int capacity,
        int minimumCapacity) =>
        !string.IsNullOrWhiteSpace(name) &&
        name.Length <= 80 &&
        price is > 0 and <= 1_000_000 &&
        capacity >= minimumCapacity &&
        capacity <= 1_000_000;
}
