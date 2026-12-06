using ConTix.Data;
using ConTix.Models;
using ConTix.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConTix.Controllers;

[Authorize(Roles = "Customer")]
public class CartController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    OrderService orderService,
    ILogger<CartController> logger) : Controller
{
    public async Task<IActionResult> Index()
    {
        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        var items = await GetCartItemsAsync(userId);
        ViewBag.Total = items.Sum(item => item.TicketCategory.Price * item.Quantity);
        return View(items);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int ticketCategoryId, int quantity = 1)
    {
        if (quantity is < 1 or > 10)
        {
            TempData["Error"] = "Choose a quantity between 1 and 10.";
        return await RedirectToCategoryConcertAsync(ticketCategoryId);
        }

        var category = await db.TicketCategories
            .Include(item => item.Concert)
            .SingleOrDefaultAsync(item => item.Id == ticketCategoryId);
        if (category is null)
        {
            return NotFound();
        }
        if (!category.IsAvailable(DateTime.UtcNow))
        {
            TempData["Error"] = "This ticket category is not currently available.";
            return RedirectToAction("Details", "Concerts", new { id = category.ConcertId });
        }

        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        var cartItem = await db.CartItems
            .SingleOrDefaultAsync(item =>
                item.UserId == userId &&
                item.TicketCategoryId == ticketCategoryId);
        var nextQuantity = (cartItem?.Quantity ?? 0) + quantity;
        if (nextQuantity > Math.Min(10, category.AvailableQuantity))
        {
            TempData["Error"] = "The requested quantity exceeds the tickets currently available.";
            return RedirectToAction("Details", "Concerts", new { id = category.ConcertId });
        }

        if (cartItem is null)
        {
            db.CartItems.Add(new CartItem
            {
                UserId = userId,
                TicketCategoryId = ticketCategoryId,
                Quantity = quantity
            });
        }
        else
        {
            cartItem.Quantity = nextQuantity;
        }

        await db.SaveChangesAsync();
        TempData["Success"] = "Tickets added to your cart.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, int quantity)
    {
        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        var item = await db.CartItems
            .Include(cartItem => cartItem.TicketCategory)
            .ThenInclude(category => category.Concert)
            .SingleOrDefaultAsync(cartItem => cartItem.Id == id && cartItem.UserId == userId);
        if (item is null)
        {
            return NotFound();
        }
        if (quantity is < 1 or > 10 ||
            quantity > item.TicketCategory.AvailableQuantity ||
            !item.TicketCategory.IsAvailable(DateTime.UtcNow))
        {
            TempData["Error"] = "Choose a valid quantity within the current inventory and sales window.";
            return RedirectToAction(nameof(Index));
        }

        item.Quantity = quantity;
        await db.SaveChangesAsync();
        TempData["Success"] = "Cart updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int id)
    {
        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        var item = await db.CartItems
            .SingleOrDefaultAsync(cartItem => cartItem.Id == id && cartItem.UserId == userId);
        if (item is null)
        {
            return NotFound();
        }

        db.CartItems.Remove(item);
        await db.SaveChangesAsync();
        TempData["Success"] = "Ticket removed from your cart.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Checkout()
    {
        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        var items = await GetCartItemsAsync(userId);
        if (items.Count == 0)
        {
            TempData["Error"] = "Add tickets to your cart before checkout.";
            return RedirectToAction(nameof(Index));
        }
        if (items.Any(item =>
                !item.TicketCategory.IsAvailable(DateTime.UtcNow) ||
                item.Quantity > item.TicketCategory.AvailableQuantity))
        {
            TempData["Error"] = "A ticket in your cart is no longer available. Review your cart before checkout.";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.Total = items.Sum(item => item.TicketCategory.Price * item.Quantity);
        return View(items);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CancellationToken cancellationToken)
    {
        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        try
        {
            var orderId = await orderService.CheckoutAsync(userId, cancellationToken);
            TempData["Success"] = "Your simulated payment was approved and your tickets are ready.";
            return RedirectToAction("Details", "Orders", new { id = orderId });
        }
        catch (InvalidOperationException exception)
        {
            logger.LogInformation(
                "Checkout was rejected for customer {UserId}: {Reason}",
                userId,
                exception.Message);
            TempData["Error"] = exception.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    private Task<List<CartItem>> GetCartItemsAsync(string userId) =>
        db.CartItems
            .Where(item => item.UserId == userId)
            .Include(item => item.TicketCategory)
            .ThenInclude(category => category.Concert)
            .OrderBy(item => item.Id)
            .ToListAsync();

    private async Task<IActionResult> RedirectToCategoryConcertAsync(int ticketCategoryId)
    {
        var concertId = await db.TicketCategories
            .Where(item => item.Id == ticketCategoryId)
            .Select(item => (int?)item.ConcertId)
            .SingleOrDefaultAsync();
        return concertId is null
            ? NotFound()
            : RedirectToAction("Details", "Concerts", new { id = concertId.Value });
    }
}
