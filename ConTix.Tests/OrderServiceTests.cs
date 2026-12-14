using System.ComponentModel.DataAnnotations;
using ConTix.Data;
using ConTix.Models;
using ConTix.Services;
using ConTix.ViewModels;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ConTix.Tests;

[TestFixture]
public sealed class OrderServiceTests
{
    private const string CustomerId = "customer-1";
    private SqliteConnection connection = null!;
    private DbContextOptions<ApplicationDbContext> options = null!;

    [SetUp]
    public async Task SetUpAsync()
    {
        connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var db = CreateContext();
        await db.Database.EnsureCreatedAsync();
        db.Users.Add(new ApplicationUser
        {
            Id = CustomerId,
            UserName = "customer@example.test",
            NormalizedUserName = "CUSTOMER@EXAMPLE.TEST",
            Email = "customer@example.test",
            NormalizedEmail = "CUSTOMER@EXAMPLE.TEST",
            FullName = "Test Customer"
        });
        db.Concerts.Add(CreateConcert(capacity: 5));
        await db.SaveChangesAsync();
    }

    [TearDown]
    public async Task TearDownAsync() => await connection.DisposeAsync();

    [Test]
    public async Task CheckoutConsumesInventoryIssuesTicketsAndClearsCart()
    {
        int orderId;
        await using (var db = CreateContext())
        {
            var category = await db.TicketCategories.Include(item => item.Concert).SingleAsync();
            db.CartItems.Add(new CartItem
            {
                UserId = CustomerId,
                TicketCategoryId = category.Id,
                Quantity = 2
            });
            await db.SaveChangesAsync();

            orderId = await new OrderService(db).CheckoutAsync(CustomerId);
        }

        await using var verification = CreateContext();
        var order = await verification.Orders
            .Include(item => item.Items)
                .ThenInclude(item => item.Tickets)
            .Include(item => item.Payments)
            .Include(item => item.StatusHistory)
            .SingleAsync(item => item.Id == orderId);
        var ticketCategory = await verification.TicketCategories.SingleAsync();

        Assert.Multiple(() =>
        {
            Assert.That(ticketCategory.AvailableQuantity, Is.EqualTo(3));
            Assert.That(order.Status, Is.EqualTo(OrderStatus.Confirmed));
            Assert.That(order.PaymentStatus, Is.EqualTo(PaymentStatus.Confirmed));
            Assert.That(order.Total, Is.EqualTo(90m));
            Assert.That(order.Items.Single().Tickets, Has.Count.EqualTo(2));
            Assert.That(order.Payments.Single().IsSimulated, Is.True);
            Assert.That(order.StatusHistory, Has.Count.EqualTo(3));
        });
        Assert.That(await verification.CartItems.CountAsync(), Is.Zero);
    }

    [Test]
    public async Task CheckoutWithInsufficientInventoryKeepsCartAndStockUnchanged()
    {
        await using (var db = CreateContext())
        {
            var category = await db.TicketCategories.SingleAsync();
            category.AvailableQuantity = 1;
            db.CartItems.Add(new CartItem
            {
                UserId = CustomerId,
                TicketCategoryId = category.Id,
                Quantity = 2
            });
            await db.SaveChangesAsync();

            var service = new OrderService(db);
            Assert.ThrowsAsync<InvalidOperationException>(() => service.CheckoutAsync(CustomerId));
        }

        await using var verification = CreateContext();
        Assert.Multiple(() =>
        {
            Assert.That(verification.TicketCategories.Single().AvailableQuantity, Is.EqualTo(1));
            Assert.That(verification.CartItems.Count(), Is.EqualTo(1));
            Assert.That(verification.Orders.Count(), Is.Zero);
        });
    }

    [Test]
    public async Task CheckoutFailureOnLaterCategoryRollsBackEarlierInventoryUpdates()
    {
        await using (var db = CreateContext())
        {
            var firstCategory = await db.TicketCategories.SingleAsync();
            var secondCategory = new TicketCategory
            {
                ConcertId = firstCategory.ConcertId,
                Name = "VIP",
                Price = 150m,
                Capacity = 2,
                AvailableQuantity = 1
            };
            db.TicketCategories.Add(secondCategory);
            await db.SaveChangesAsync();
            db.CartItems.AddRange(
                new CartItem
                {
                    UserId = CustomerId,
                    TicketCategoryId = firstCategory.Id,
                    Quantity = 1
                },
                new CartItem
                {
                    UserId = CustomerId,
                    TicketCategoryId = secondCategory.Id,
                    Quantity = 2
                });
            await db.SaveChangesAsync();

            var service = new OrderService(db);
            Assert.ThrowsAsync<InvalidOperationException>(() => service.CheckoutAsync(CustomerId));
        }

        await using var verification = CreateContext();
        var categories = await verification.TicketCategories.OrderBy(item => item.Id).ToListAsync();
        Assert.Multiple(() =>
        {
            Assert.That(categories[0].AvailableQuantity, Is.EqualTo(5));
            Assert.That(categories[1].AvailableQuantity, Is.EqualTo(1));
            Assert.That(verification.CartItems.Count(), Is.EqualTo(2));
            Assert.That(verification.Orders.Count(), Is.Zero);
        });
    }

    [Test]
    public async Task CancellingConfirmedOrderRestoresInventoryOnlyOnce()
    {
        int orderId;
        await using (var db = CreateContext())
        {
            var category = await db.TicketCategories.Include(item => item.Concert).SingleAsync();
            category.AvailableQuantity = 3;
            var order = new Order
            {
                UserId = CustomerId,
                Total = 90m,
                Status = OrderStatus.Confirmed,
                PaymentStatus = PaymentStatus.Confirmed,
                Items =
                [
                    new OrderItem
                    {
                        TicketCategoryId = category.Id,
                        ConcertTitle = category.Concert.Title,
                        Artist = category.Concert.Artist,
                        Venue = category.Concert.Venue,
                        EventDateUtc = category.Concert.EventDateUtc,
                        TicketCategoryName = category.Name,
                        Quantity = 2,
                        UnitPrice = 45m,
                        Tickets =
                        [
                            new Ticket
                            {
                                Code = "CANCELLED-TICKET",
                                Status = TicketStatus.Valid
                            }
                        ]
                    }
                ],
                Payments = [new Payment { Amount = 90m, Status = PaymentStatus.Confirmed }]
            };
            db.Orders.Add(order);
            await db.SaveChangesAsync();
            orderId = order.Id;

            await new OrderService(db).ChangeStatusAsync(orderId, OrderStatus.Cancelled, "admin-1");
        }

        await using (var verification = CreateContext())
        {
            var order = await verification.Orders
                .Include(item => item.Payments)
                .Include(item => item.Items)
                .ThenInclude(item => item.Tickets)
                .SingleAsync();
            Assert.That(verification.TicketCategories.Single().AvailableQuantity, Is.EqualTo(5));
            Assert.That(order.Status, Is.EqualTo(OrderStatus.Cancelled));
            Assert.That(order.PaymentStatus, Is.EqualTo(PaymentStatus.Refunded));
            Assert.That(order.Payments.Single().Status, Is.EqualTo(PaymentStatus.Refunded));
            Assert.That(order.Items.Single().Tickets.Single().Status,
                Is.EqualTo(TicketStatus.Cancelled));
        }

        await using (var db = CreateContext())
        {
            var service = new OrderService(db);
            Assert.ThrowsAsync<InvalidOperationException>(
                () => service.ChangeStatusAsync(orderId, OrderStatus.Refunded, "admin-1"));
        }

        await using var finalVerification = CreateContext();
        Assert.That(finalVerification.TicketCategories.Single().AvailableQuantity, Is.EqualTo(5));
    }

    [Test]
    public void ConcertFormRejectsSalesClosingAfterEventDate()
    {
        var now = DateTime.UtcNow;
        var model = new ConcertFormViewModel
        {
            Title = "Test concert",
            Artist = "Test artist",
            Genre = "Rock",
            Venue = "Test venue",
            EventDateUtc = now.AddDays(1),
            SalesOpenUtc = now,
            SalesCloseUtc = now.AddDays(2)
        };
        var results = model.Validate(new ValidationContext(model)).ToList();

        Assert.That(results, Has.Some.Matches<ValidationResult>(
            result => result.MemberNames.Contains(nameof(model.EventDateUtc))));
    }

    private ApplicationDbContext CreateContext() => new(options);

    private static Concert CreateConcert(int capacity)
    {
        var now = DateTime.UtcNow;
        return new Concert
        {
            Title = "Test concert",
            Artist = "Test artist",
            Genre = "Rock",
            Venue = "Test venue",
            EventDateUtc = now.AddDays(3),
            SalesOpenUtc = now.AddDays(-1),
            SalesCloseUtc = now.AddDays(2),
            Status = ConcertStatus.Upcoming,
            TicketCategories =
            [
                new TicketCategory
                {
                    Name = "General Admission",
                    Price = 45m,
                    Capacity = capacity,
                    AvailableQuantity = capacity
                }
            ]
        };
    }
}
