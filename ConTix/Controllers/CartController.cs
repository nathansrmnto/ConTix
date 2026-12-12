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
public class CartController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    CheckoutService checkoutService,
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

        var user = await userManager.GetUserAsync(User);
        var subtotal = items.Sum(item => item.TicketCategory.Price * item.Quantity);
        return View(new CheckoutDetailsViewModel
        {
            BuyerName = user?.FullName ?? string.Empty,
            BuyerEmail = user?.Email ?? string.Empty,
            Items = items,
            Subtotal = subtotal,
            Total = subtotal
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(
        CheckoutDetailsViewModel model,
        CancellationToken cancellationToken)
    {
        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            var items = await GetCartItemsAsync(userId);
            model.Items = items;
            model.Subtotal = items.Sum(item => item.TicketCategory.Price * item.Quantity);
            model.Total = model.Subtotal;
            return View(model);
        }

        try
        {
            var orderId = await checkoutService.CreateHoldAsync(
                userId,
                model.BuyerName,
                model.BuyerEmail,
                cancellationToken);
            return RedirectToAction(nameof(Payment), new { id = orderId });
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

    [HttpGet]
    public async Task<IActionResult> Payment(int id)
        {
            var userId = userManager.GetUserId(User);
            if (userId is null)
            {
                return Challenge();
            }

            var order = await db.Orders
                .AsNoTracking()
                .SingleOrDefaultAsync(item => item.Id == id && item.UserId == userId);
            if (order is null)
            {
                return NotFound();
            }
            if (order.Status != OrderStatus.AwaitingPayment)
            {
                return RedirectToAction(nameof(Confirmation), new { id });
            }

            return View(new PaymentViewModel
            {
                OrderId = order.Id,
                Reference = order.Reference,
                Total = order.Total,
                ExpiresAtUtc = order.ExpiresAtUtc ?? DateTime.UtcNow,
                CurrencyCode = order.CurrencyCode
            });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Pay(
            int id,
            string method,
            string? testCardNumber,
            string idempotencyKey,
            CancellationToken cancellationToken)
        {
            var userId = userManager.GetUserId(User);
            if (userId is null)
            {
                return Challenge();
            }

            try
            {
                var result = await checkoutService.ConfirmAsync(
                    id,
                    userId,
                    method,
                    testCardNumber,
                    idempotencyKey,
                    cancellationToken);
                if (result.Outcome == SimulatedPaymentOutcome.RequiresAction)
                {
                    return RedirectToAction(nameof(Challenge), new { id, idempotencyKey });
                }
                if (result.Outcome != SimulatedPaymentOutcome.Succeeded)
                {
                    TempData["Error"] = result.FailureReason ?? "The simulated payment failed.";
                    return RedirectToAction(nameof(Payment), new { id });
                }

                return RedirectToAction(nameof(Confirmation), new { id });
            }
            catch (InvalidOperationException exception)
            {
                TempData["Error"] = exception.Message;
                return RedirectToAction(nameof(Payment), new { id });
            }
    }

    [HttpGet]
    public async Task<IActionResult> Challenge(int id, string idempotencyKey)
        {
            var userId = userManager.GetUserId(User);
            if (userId is null)
            {
                return Challenge();
            }
            var order = await db.Orders
                .AsNoTracking()
                .SingleOrDefaultAsync(item => item.Id == id && item.UserId == userId);
            return order is null
                    ? NotFound()
                    : View(new ChallengeViewModel
                    {
                        OrderId = order.Id,
                        IdempotencyKey = idempotencyKey
                    });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Challenge(
            int id,
            string idempotencyKey,
            CancellationToken cancellationToken)
        {
            var userId = userManager.GetUserId(User);
            if (userId is null)
            {
                return Challenge();
            }
            await checkoutService.CompleteRequiresActionAsync(
                id,
                userId,
                idempotencyKey,
                cancellationToken);
            return RedirectToAction(nameof(Confirmation), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Confirmation(int id)
        {
            var userId = userManager.GetUserId(User);
            if (userId is null)
            {
                return Challenge();
            }
            var order = await db.Orders
                .Include(item => item.Items)
                .ThenInclude(item => item.Tickets)
                .SingleOrDefaultAsync(item => item.Id == id && item.UserId == userId);
            return order is null
                ? NotFound()
                : View(new ConfirmationViewModel { Order = order });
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
