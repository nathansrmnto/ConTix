using System.Data;
using ConTix.Data;
using ConTix.Models;
using Microsoft.EntityFrameworkCore;

namespace ConTix.Services;

public sealed class CheckoutService(
    ApplicationDbContext db,
    IPaymentGateway paymentGateway,
    IConfiguration configuration,
    IEmailSender? emailSender = null)
{
    public async Task<int> CreateHoldAsync(
        string userId,
        string buyerName,
        string buyerEmail,
        CancellationToken cancellationToken = default)
    {
        return await TransactionRunner.ExecuteAsync(
            db,
            IsolationLevel.Serializable,
            async () =>
            {
                var cartItems = await db.CartItems
            .Where(item => item.UserId == userId)
            .OrderBy(item => item.TicketCategoryId)
            .Include(item => item.TicketCategory)
            .ThenInclude(category => category.Concert)
            .ToListAsync(cancellationToken);
                if (cartItems.Count == 0)
                {
                    throw new InvalidOperationException("Your cart is empty.");
                }

                var now = DateTime.UtcNow;
                var holdMinutes = configuration.GetValue("Checkout:HoldMinutes", 10);
        var serviceFeePercent = configuration.GetValue("Checkout:ServiceFeePercent", 0m);
        var taxPercent = configuration.GetValue("Checkout:TaxPercent", 0m);
        var currencyCode = configuration["Checkout:CurrencyCode"] ?? "USD";
                var subtotal = cartItems.Sum(item => item.TicketCategory.Price * item.Quantity);
        var serviceFee = Round(subtotal * serviceFeePercent);
        var tax = Round((subtotal + serviceFee) * taxPercent);

                var order = new Order
        {
            UserId = userId,
            BuyerName = buyerName.Trim(),
            BuyerEmail = buyerEmail.Trim(),
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(holdMinutes),
            Status = OrderStatus.AwaitingPayment,
            PaymentStatus = PaymentStatus.Pending,
            Subtotal = subtotal,
            ServiceFee = serviceFee,
            Tax = tax,
            Discount = 0m,
            CurrencyCode = currencyCode,
            Total = Round(subtotal + serviceFee + tax),
            Items = cartItems.Select(item => new OrderItem
            {
                TicketCategoryId = item.TicketCategoryId,
                ConcertTitle = item.TicketCategory.Concert.Title,
                Artist = item.TicketCategory.Concert.Artist,
                Venue = item.TicketCategory.Concert.Venue,
                EventDateUtc = item.TicketCategory.Concert.EventDateUtc,
                TicketCategoryName = item.TicketCategory.Name,
                Quantity = item.Quantity,
                UnitPrice = item.TicketCategory.Price
            }).ToList()
        };
                order.StatusHistory.Add(new OrderStatusHistory
        {
            Status = OrderStatus.AwaitingPayment,
            ChangedAtUtc = now,
            Note = "Inventory held for payment."
        });

                foreach (var item in cartItems)
        {
            var category = item.TicketCategory;
            var affected = await db.TicketCategories
                .Where(ticketCategory =>
                    ticketCategory.Id == item.TicketCategoryId &&
                    ticketCategory.AvailableQuantity >= item.Quantity &&
                    ticketCategory.RowVersion == category.RowVersion &&
                    ticketCategory.Concert.Status == ConcertStatus.Upcoming &&
                    ticketCategory.Concert.SalesOpenUtc <= now &&
                    ticketCategory.Concert.SalesCloseUtc >= now &&
                    ticketCategory.Concert.EventDateUtc > now)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        ticketCategory => ticketCategory.AvailableQuantity,
                        ticketCategory => ticketCategory.AvailableQuantity - item.Quantity),
                    cancellationToken);
            if (affected != 1)
            {
                throw new InvalidOperationException(
                    $"There are not enough tickets remaining for {category.Concert.Title}.");
            }
        }

                db.Orders.Add(order);
                db.CartItems.RemoveRange(cartItems);
                await db.SaveChangesAsync(cancellationToken);
                return order.Id;
            },
            cancellationToken);
    }

    public async Task<PaymentGatewayResult> ConfirmAsync(
        int orderId,
        string userId,
        string method,
        string? testCardNumber,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        var order = await db.Orders
            .Include(item => item.Items)
            .ThenInclude(item => item.Tickets)
            .Include(item => item.Payments)
            .Include(item => item.StatusHistory)
            .SingleOrDefaultAsync(item => item.Id == orderId, cancellationToken)
            ?? throw new InvalidOperationException("Order not found.");
        if (order.UserId != userId)
        {
            throw new UnauthorizedAccessException("You cannot access this order.");
        }
        var existing = order.Payments.SingleOrDefault(
            payment => payment.IdempotencyKey == idempotencyKey);
        if (existing is not null)
        {
            return new PaymentGatewayResult(
                existing.Status == PaymentStatus.Confirmed
                    ? SimulatedPaymentOutcome.Succeeded
                    : existing.Status == PaymentStatus.RequiresAction
                        ? SimulatedPaymentOutcome.RequiresAction
                        : SimulatedPaymentOutcome.Failed,
                existing.FailureReason,
                existing.Brand,
                existing.Last4);
        }

        if (order.Status == OrderStatus.AwaitingPayment &&
            order.ExpiresAtUtc.HasValue &&
            order.ExpiresAtUtc.Value <= DateTime.UtcNow)
        {
            await ExpireHoldAsync(order, cancellationToken);
            throw new InvalidOperationException("Your hold expired. Start checkout again.");
        }
        if (order.Status != OrderStatus.AwaitingPayment)
        {
            throw new InvalidOperationException("This order is no longer awaiting payment.");
        }

        var result = await paymentGateway.ProcessAsync(
            method,
            testCardNumber,
            order.Total,
            cancellationToken);
        var payment = new Payment
        {
            OrderId = order.Id,
            Amount = order.Total,
            Status = PaymentStatus.Processing,
            IsSimulated = true,
            Method = method,
            Brand = result.Brand,
            Last4 = result.Last4,
            IdempotencyKey = idempotencyKey,
            FailureReason = result.FailureReason,
            Reference = $"SIM-{order.Reference}-{order.Payments.Count + 1}"
        };
        order.Payments.Add(payment);

        if (result.Outcome == SimulatedPaymentOutcome.Succeeded)
        {
            PaymentStateMachine.Transition(payment, PaymentStatus.Confirmed);
            order.PaymentStatus = PaymentStatus.Confirmed;
            order.Status = OrderStatus.Confirmed;
            var now = DateTime.UtcNow;
            order.StatusHistory.Add(new OrderStatusHistory
            {
                Status = OrderStatus.PaymentConfirmed,
                ChangedAtUtc = now,
                Note = "Simulated payment approved."
            });
            order.StatusHistory.Add(new OrderStatusHistory
            {
                Status = OrderStatus.Confirmed,
                ChangedAtUtc = now.AddMilliseconds(1),
                Note = "Booking confirmed and tickets issued."
            });
            foreach (var item in order.Items)
            {
                for (var index = 0; index < item.Quantity; index++)
                {
                    item.Tickets.Add(new Ticket
                    {
                        Code = Guid.NewGuid().ToString("N").ToUpperInvariant(),
                        IssuedAtUtc = now,
                        HolderName = order.BuyerName
                    });
                }
            }
            if (emailSender is not null)
            {
                await emailSender.SendAsync(
                    order.BuyerEmail,
                    "ConTix order confirmed",
                    $"Your simulated payment for order {order.Reference} was approved.",
                    cancellationToken);
            }
        }
        else if (result.Outcome == SimulatedPaymentOutcome.RequiresAction)
        {
            PaymentStateMachine.Transition(payment, PaymentStatus.RequiresAction);
            order.PaymentStatus = PaymentStatus.RequiresAction;
        }
        else
        {
            PaymentStateMachine.Transition(payment, PaymentStatus.Failed);
            order.PaymentStatus = PaymentStatus.Failed;
            order.StatusHistory.Add(new OrderStatusHistory
            {
                Status = OrderStatus.AwaitingPayment,
                ChangedAtUtc = DateTime.UtcNow,
                Note = result.FailureReason ?? "Simulated payment failed."
            });
            if (emailSender is not null)
            {
                await emailSender.SendAsync(
                    order.BuyerEmail,
                    "ConTix payment failed",
                    $"Your simulated payment for order {order.Reference} failed: "
                    + (result.FailureReason ?? "Please try another method."),
                    cancellationToken);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return result;
    }

    public async Task CompleteRequiresActionAsync(
        int orderId,
        string userId,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        var order = await db.Orders
            .Include(item => item.Items)
            .ThenInclude(item => item.Tickets)
            .Include(item => item.Payments)
            .Include(item => item.StatusHistory)
            .SingleOrDefaultAsync(item => item.Id == orderId, cancellationToken)
            ?? throw new InvalidOperationException("Order not found.");
        if (order.UserId != userId)
        {
            throw new UnauthorizedAccessException("You cannot access this order.");
        }

        var payment = order.Payments.SingleOrDefault(
            item => item.IdempotencyKey == idempotencyKey)
            ?? throw new InvalidOperationException("Payment attempt not found.");
        if (payment.Status != PaymentStatus.RequiresAction)
        {
            throw new InvalidOperationException("This payment does not require action.");
        }

        PaymentStateMachine.Transition(payment, PaymentStatus.Processing);
        PaymentStateMachine.Transition(payment, PaymentStatus.Confirmed);
        order.PaymentStatus = PaymentStatus.Confirmed;
        order.Status = OrderStatus.Confirmed;
        var now = DateTime.UtcNow;
        order.StatusHistory.Add(new OrderStatusHistory
        {
            Status = OrderStatus.PaymentConfirmed,
            ChangedAtUtc = now,
            Note = "Simulated 3-D Secure approval completed."
        });
        order.StatusHistory.Add(new OrderStatusHistory
        {
            Status = OrderStatus.Confirmed,
            ChangedAtUtc = now.AddMilliseconds(1),
            Note = "Booking confirmed and tickets issued."
        });
        foreach (var item in order.Items)
        {
            for (var index = 0; index < item.Quantity; index++)
            {
                item.Tickets.Add(new Ticket
                {
                    Code = Guid.NewGuid().ToString("N").ToUpperInvariant(),
                    IssuedAtUtc = now,
                    HolderName = order.BuyerName
                });
            }
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task ExpireHoldAsync(Order order, CancellationToken cancellationToken = default)
    {
        if (order.Status != OrderStatus.AwaitingPayment)
        {
            return;
        }

        foreach (var group in order.Items.GroupBy(item => item.TicketCategoryId))
        {
            var quantity = group.Sum(item => item.Quantity);
            await db.TicketCategories
                .Where(category => category.Id == group.Key)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        category => category.AvailableQuantity,
                        category => category.AvailableQuantity + quantity),
                    cancellationToken);
        }
        order.Status = OrderStatus.Expired;
        order.PaymentStatus = PaymentStatus.Expired;
        order.StatusHistory.Add(new OrderStatusHistory
        {
            Status = OrderStatus.Expired,
            ChangedAtUtc = DateTime.UtcNow,
            Note = "Inventory hold expired and tickets were returned."
        });
        await db.SaveChangesAsync(cancellationToken);
        if (emailSender is not null)
        {
            await emailSender.SendAsync(
                order.BuyerEmail,
                "ConTix hold expired",
                $"Your inventory hold for order {order.Reference} expired. "
                + "Your cart items are still available to review.",
                cancellationToken);
        }
    }

    private static decimal Round(decimal value) =>
        decimal.Round(value, 2, MidpointRounding.AwayFromZero);
}
