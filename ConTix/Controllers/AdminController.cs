using ConTix.Data;
using ConTix.Models;
using ConTix.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConTix.Controllers;

[Authorize(Roles = "Administrator")]
public class AdminController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    ILogger<AdminController> logger) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.ConcertCount = await db.Concerts.CountAsync();
        ViewBag.UpcomingCount = await db.Concerts.CountAsync(concert =>
            concert.Status == ConcertStatus.Upcoming && concert.EventDateUtc > DateTime.UtcNow);
        ViewBag.OrderCount = await db.Orders.CountAsync();
        ViewBag.PendingCount = await db.Orders.CountAsync(order =>
            order.Status == OrderStatus.Pending || order.Status == OrderStatus.AwaitingPayment);
        ViewBag.Revenue = await db.Orders
            .Where(order => order.PaymentStatus == PaymentStatus.Confirmed)
            .SumAsync(order => (decimal?)order.Total) ?? 0m;
        var recentOrders = await db.Orders
            .Include(order => order.User)
            .Include(order => order.Items)
            .OrderByDescending(order => order.CreatedAtUtc)
            .Take(8)
            .ToListAsync();
        return View(recentOrders);
    }

    public async Task<IActionResult> Customers(string? search)
    {
        var customers = await userManager.GetUsersInRoleAsync("Customer");
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            customers = customers.Where(user =>
                user.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (user.Email?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }

        var orderCounts = await db.Orders
            .GroupBy(order => order.UserId)
            .Select(group => new { UserId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.UserId, item => item.Count);
        ViewBag.Search = search;
        var model = customers.Select(user => new AdminCustomerViewModel
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            OrderCount = orderCounts.GetValueOrDefault(user.Id),
            IsBlocked = user.LockoutEnabled &&
                        user.LockoutEnd.HasValue &&
                        user.LockoutEnd > DateTimeOffset.UtcNow
        }).OrderBy(user => user.FullName).ToList();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetCustomerBlocked(string userId, bool blocked)
    {
        var customer = await userManager.FindByIdAsync(userId);
        if (customer is null || !await userManager.IsInRoleAsync(customer, "Customer"))
        {
            return NotFound();
        }

        var lockoutEnabledResult = await userManager.SetLockoutEnabledAsync(customer, true);
        if (!lockoutEnabledResult.Succeeded)
        {
            logger.LogError(
                "Could not enable lockout for customer {CustomerId}: {Errors}",
                customer.Id,
                string.Join("; ", lockoutEnabledResult.Errors.Select(error => error.Description)));
            TempData["Error"] = "Customer access could not be updated.";
            return RedirectToAction(nameof(Customers));
        }

        var lockoutEndResult = await userManager.SetLockoutEndDateAsync(
            customer,
            blocked ? DateTimeOffset.MaxValue : null);
        if (!lockoutEndResult.Succeeded)
        {
            logger.LogError(
                "Could not update lockout end for customer {CustomerId}: {Errors}",
                customer.Id,
                string.Join("; ", lockoutEndResult.Errors.Select(error => error.Description)));
            TempData["Error"] = "Customer access could not be updated.";
            return RedirectToAction(nameof(Customers));
        }
        if (!blocked)
        {
            var resetResult = await userManager.ResetAccessFailedCountAsync(customer);
            if (!resetResult.Succeeded)
            {
                logger.LogError(
                    "Could not reset failed sign-ins for customer {CustomerId}: {Errors}",
                    customer.Id,
                    string.Join("; ", resetResult.Errors.Select(error => error.Description)));
                TempData["Error"] = "Customer access could not be updated.";
                return RedirectToAction(nameof(Customers));
            }
        }

        var stampResult = await userManager.UpdateSecurityStampAsync(customer);
        if (!stampResult.Succeeded)
        {
            logger.LogError(
                "Could not refresh the security stamp for customer {CustomerId}: {Errors}",
                customer.Id,
                string.Join("; ", stampResult.Errors.Select(error => error.Description)));
            TempData["Error"] = "Customer access was updated, but active sessions could not be refreshed.";
            return RedirectToAction(nameof(Customers));
        }
        TempData["Success"] = blocked ? "Customer account blocked." : "Customer account unblocked.";
        return RedirectToAction(nameof(Customers));
    }
}
