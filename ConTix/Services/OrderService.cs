using System.Data;
using ConTix.Data;
using ConTix.Models;
using Microsoft.EntityFrameworkCore;

namespace ConTix.Services;

public class OrderService(
    ApplicationDbContext db,
    IEmailSender? emailSender = null)
{
    public async Task<int> CheckoutAsync(string userId, CancellationToken cancellationToken = default)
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
                foreach (var item in cartItems)
        {
            if (item.Quantity is < 1 or > 10 || !item.TicketCategory.IsAvailable(now))
            {
                throw new InvalidOperationException(
                    $"Tickets for {item.TicketCategory.Concert.Title} are no longer available for sale.");
            }
        }

                var order = new Order
        {
            UserId = userId,
            Reference = Guid.NewGuid().ToString("N").ToUpperInvariant(),
            CreatedAtUtc = now,
            Status = OrderStatus.Confirmed,
            PaymentStatus = PaymentStatus.Confirmed,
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
        order.Total = order.Items.Sum(item => item.UnitPrice * item.Quantity);
                order.StatusHistory.Add(new OrderStatusHistory
        {
            Status = OrderStatus.AwaitingPayment,
            ChangedAtUtc = now,
            Note = "Order placed; simulated payment started."
        });
        order.StatusHistory.Add(new OrderStatusHistory
        {
            Status = OrderStatus.PaymentConfirmed,
            ChangedAtUtc = now,
            Note = "Simulated payment approved."
        });
        order.StatusHistory.Add(new OrderStatusHistory
        {
            Status = OrderStatus.Confirmed,
            ChangedAtUtc = now,
            Note = "Booking confirmed and tickets issued."
        });
        order.Payments.Add(new Payment
        {
            Amount = order.Total,
            Status = PaymentStatus.Confirmed,
            IsSimulated = true,
            CreatedAtUtc = now,
            CompletedAtUtc = now,
            Reference = $"SIM-{order.Reference}"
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
                    $"There are not enough tickets remaining for {category.Concert.Title}. Please update your cart.");
            }
        }

                foreach (var orderItem in order.Items)
        {
            for (var index = 0; index < orderItem.Quantity; index++)
            {
                orderItem.Tickets.Add(new Ticket
                {
                    Code = Guid.NewGuid().ToString("N").ToUpperInvariant(),
                    IssuedAtUtc = now
                });
            }
        }

                db.Orders.Add(order);
                db.CartItems.RemoveRange(cartItems);
                await db.SaveChangesAsync(cancellationToken);
                return order.Id;
            },
            cancellationToken);
    }

    public async Task ChangeStatusAsync(
        int orderId,
        OrderStatus targetStatus,
        string changedByUserId,
        CancellationToken cancellationToken = default)
    {
        var order = await TransactionRunner.ExecuteAsync(
            db,
            IsolationLevel.Serializable,
            async () =>
            {
                var order = await db.Orders
            .Include(item => item.Items)
                .ThenInclude(item => item.Tickets)
            .Include(item => item.Payments)
            .SingleOrDefaultAsync(item => item.Id == orderId, cancellationToken)
            ?? throw new InvalidOperationException("Order not found.");

                if (!IsAllowedTransition(order.Status, targetStatus))
                {
                    throw new InvalidOperationException(
                        $"An order cannot move from {order.Status} to {targetStatus}.");
                }

                if (targetStatus == OrderStatus.Completed &&
                    order.Items.Any(item => item.EventDateUtc > DateTime.UtcNow))
                {
                    throw new InvalidOperationException(
                        "An order cannot be completed before all its concert dates have passed.");
                }

                if (targetStatus is OrderStatus.Cancelled or OrderStatus.Refunded)
                {
                    foreach (var categoryGroup in order.Items.GroupBy(item => item.TicketCategoryId))
                    {
                        var quantity = categoryGroup.Sum(item => item.Quantity);
                        var affected = await db.TicketCategories
                            .Where(category =>
                                category.Id == categoryGroup.Key &&
                                category.AvailableQuantity + quantity <= category.Capacity)
                            .ExecuteUpdateAsync(
                                setters => setters.SetProperty(
                                    category => category.AvailableQuantity,
                                    category => category.AvailableQuantity + quantity),
                                cancellationToken);
                        if (affected != 1)
                        {
                            throw new InvalidOperationException(
                                "Ticket inventory could not be restored safely. The order status was not changed.");
                        }
                    }

                    order.PaymentStatus = PaymentStatus.Refunded;
                    foreach (var payment in order.Payments)
                    {
                        payment.Status = PaymentStatus.Refunded;
                    }

                    var ticketStatus = targetStatus == OrderStatus.Cancelled
                        ? TicketStatus.Cancelled
                        : TicketStatus.Refunded;
                    foreach (var ticket in order.Items.SelectMany(item => item.Tickets))
                    {
                        ticket.Status = ticketStatus;
                    }
                }

                order.Status = targetStatus;
                order.StatusHistory.Add(new OrderStatusHistory
                {
                    Status = targetStatus,
                    ChangedAtUtc = DateTime.UtcNow,
                    ChangedByUserId = changedByUserId,
                    Note = $"Status changed to {targetStatus} by an administrator."
                });

                try
                {
                    await db.SaveChangesAsync(cancellationToken);
                }
                catch (DbUpdateConcurrencyException)
                {
                    throw new InvalidOperationException(
                        "This order was updated by another administrator. Reload and try again.");
                }
                return order;
            },
            cancellationToken);
        if (emailSender is not null)
        {
            await emailSender.SendAsync(
                order.BuyerEmail,
                $"ConTix order {targetStatus.ToString().ToLowerInvariant()}",
                $"Order {order.Reference} was changed to {targetStatus}.",
                cancellationToken);
        }
    }

    private static bool IsAllowedTransition(OrderStatus current, OrderStatus target) =>
        (current, target) switch
        {
            (OrderStatus.Confirmed, OrderStatus.Completed) => true,
            (OrderStatus.Confirmed, OrderStatus.Cancelled) => true,
            (OrderStatus.Confirmed, OrderStatus.Refunded) => true,
            _ => false
        };
}
