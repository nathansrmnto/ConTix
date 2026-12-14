using ConTix.Models;
using ConTix.Services;
using ConTix.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ConTix.Controllers;

[Authorize(Roles = "Customer")]
public sealed class TicketsController(
    TicketService ticketService,
    UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        var tickets = await ticketService.GetWalletAsync(userId, cancellationToken);
        var now = DateTime.UtcNow;
        return View(new TicketWalletViewModel
        {
            Upcoming = tickets
                .Where(ticket => ticket.OrderItem.EventDateUtc >= now)
                .ToList(),
            Past = tickets
                .Where(ticket => ticket.OrderItem.EventDateUtc < now)
                .ToList()
        });
    }

    public async Task<IActionResult> Details(
        int id,
        CancellationToken cancellationToken)
    {
        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        var ticket = await ticketService.GetForUserAsync(id, userId, cancellationToken);
        return ticket is null ? NotFound() : View(ticket);
    }

    [HttpGet]
    public async Task<IActionResult> Qr(
        int id,
        CancellationToken cancellationToken)
    {
        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        var bytes = await ticketService.GetQrAsync(id, userId, cancellationToken);
        return File(bytes, "image/png", $"ticket-{id}.png");
    }

    [HttpGet]
    public async Task<IActionResult> Pdf(
        int id,
        CancellationToken cancellationToken)
    {
        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        var bytes = await ticketService.GetPdfAsync(id, userId, cancellationToken);
        return File(bytes, "application/pdf", $"ticket-{id}.pdf");
    }

    [HttpGet]
    public async Task<IActionResult> Calendar(
        int id,
        CancellationToken cancellationToken)
    {
        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        var bytes = await ticketService.GetCalendarAsync(id, userId, cancellationToken);
        return File(bytes, "text/calendar", $"ticket-{id}.ics");
    }
}
