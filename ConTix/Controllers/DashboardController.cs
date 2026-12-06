using ConTix.Data;
using ConTix.Models;
using ConTix.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConTix.Controllers;

[Authorize(Roles = "Customer")]
public class DashboardController(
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

        var orders = db.Orders.Where(order => order.UserId == userId);
        var model = new CustomerDashboardViewModel
        {
            UpcomingConcerts = await db.Concerts
                .Where(concert =>
                    concert.Status == ConcertStatus.Upcoming &&
                    concert.EventDateUtc >= DateTime.UtcNow)
                .OrderBy(concert => concert.EventDateUtc)
                .Take(3)
                .AsNoTracking()
                .ToListAsync(),
            RecentOrders = await orders
                .Include(order => order.Items)
                .OrderByDescending(order => order.CreatedAtUtc)
                .Take(5)
                .AsNoTracking()
                .ToListAsync(),
            PendingOrders = await orders.CountAsync(order =>
                order.Status == OrderStatus.Pending ||
                order.Status == OrderStatus.AwaitingPayment),
            ConfirmedOrders = await orders.CountAsync(order => order.Status == OrderStatus.Confirmed),
            IssuedTickets = await db.Tickets.CountAsync(ticket =>
                ticket.OrderItem.Order.UserId == userId &&
                ticket.OrderItem.Order.Status == OrderStatus.Confirmed)
        };
        return View(model);
    }
}
