using ConTix.Data;
using ConTix.Models;
using ConTix.Services;
using ConTix.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConTix.Controllers;

[Authorize]
public class OrdersController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    OrderService orderService,
    ILogger<OrdersController> logger) : Controller
{
    public async Task<IActionResult> Index(
        string? search,
        OrderStatus? status,
        PaymentStatus? paymentStatus,
        DateTime? from,
        DateTime? to,
        string sort = "newest",
        int page = 1)
    {
        var isAdmin = User.IsInRole("Administrator");
        var orders = db.Orders.Include(order => order.Items).AsQueryable();
        if (!isAdmin)
        {
            var userId = userManager.GetUserId(User);
            if (userId is null)
            {
                return Challenge();
            }
            orders = orders.Where(order => order.UserId == userId);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            orders = isAdmin
                ? orders.Where(order =>
                    order.Reference.Contains(term) ||
                    order.User.FullName.Contains(term) ||
                    (order.User.Email != null && order.User.Email.Contains(term)) ||
                    order.Items.Any(item => item.ConcertTitle.Contains(term)))
                : orders.Where(order =>
                    order.Reference.Contains(term) ||
                    order.Items.Any(item => item.ConcertTitle.Contains(term)));
        }
        if (status.HasValue)
        {
            orders = orders.Where(order => order.Status == status.Value);
        }
        if (paymentStatus.HasValue)
        {
            orders = orders.Where(order => order.PaymentStatus == paymentStatus.Value);
        }
        if (from.HasValue)
        {
            orders = orders.Where(order => order.CreatedAtUtc >= from.Value.Date);
        }
        if (to.HasValue && to.Value.Date < DateTime.MaxValue.Date)
        {
            orders = orders.Where(order => order.CreatedAtUtc < to.Value.Date.AddDays(1));
        }

        var count = await orders.CountAsync();
        const int pageSize = 10;
        var totalPages = Math.Max(1, (int)Math.Ceiling(count / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);
        orders = sort == "oldest"
            ? orders.OrderBy(order => order.CreatedAtUtc)
            : orders.OrderByDescending(order => order.CreatedAtUtc);

        return View(new OrdersIndexViewModel
        {
            Orders = await orders.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(),
            IsAdministrator = isAdmin,
            Search = search,
            Status = status,
            PaymentStatus = paymentStatus,
            From = from,
            To = to,
            Sort = sort == "oldest" ? "oldest" : "newest",
            Page = page,
            TotalPages = totalPages
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var orders = db.Orders.AsQueryable();
        if (!User.IsInRole("Administrator"))
        {
            var userId = userManager.GetUserId(User);
            if (userId is null)
            {
                return Challenge();
            }
            orders = orders.Where(order => order.UserId == userId);
        }

        var order = await orders
            .Include(item => item.Items)
                .ThenInclude(item => item.Tickets)
            .Include(item => item.StatusHistory)
            .Include(item => item.Payments)
            .SingleOrDefaultAsync(item => item.Id == id);
        if (order is null)
        {
            return NotFound();
        }

        ViewBag.IsAdministrator = User.IsInRole("Administrator");
        return View(order);
    }

    [HttpPost]
    [Authorize(Roles = "Administrator")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(
        int id,
        OrderStatus status,
        CancellationToken cancellationToken)
    {
        try
        {
            await orderService.ChangeStatusAsync(
                id,
                status,
                userManager.GetUserId(User) ?? throw new InvalidOperationException("The administrator account could not be identified."),
                cancellationToken);
            TempData["Success"] = $"Order status updated to {status}.";
        }
        catch (InvalidOperationException exception)
        {
            logger.LogWarning("Order {OrderId} status update rejected: {Reason}", id, exception.Message);
            TempData["Error"] = exception.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}
