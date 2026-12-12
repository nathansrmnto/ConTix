using ConTix.Data;
using ConTix.Models;
using ConTix.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ConTix.Tests;

[TestFixture]
public sealed class CheckoutServiceTests
{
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
            Id = "customer-1",
            UserName = "customer@example.test",
            Email = "customer@example.test",
            FullName = "Test Customer"
        });
        db.Concerts.Add(new Concert
        {
            Title = "Test concert",
            Artist = "Test artist",
            Genre = "Rock",
            Venue = "Test venue",
            EventDateUtc = DateTime.UtcNow.AddDays(10),
            SalesOpenUtc = DateTime.UtcNow.AddDays(-1),
            SalesCloseUtc = DateTime.UtcNow.AddDays(9),
            Status = ConcertStatus.Upcoming,
            TicketCategories =
            [
                new TicketCategory
                {
                    Name = "General",
                    Price = 50m,
                    Capacity = 2,
                    AvailableQuantity = 2
                }
            ]
        });
        await db.SaveChangesAsync();
    }

    [TearDown]
    public async Task TearDownAsync() => await connection.DisposeAsync();

    [Test]
    public async Task CreateHoldDecrementsStockAndExpiresSafely()
    {
        await using (var db = CreateContext())
        {
            var category = await db.TicketCategories.SingleAsync();
            db.CartItems.Add(new CartItem
            {
                UserId = "customer-1",
                TicketCategoryId = category.Id,
                Quantity = 1
            });
            await db.SaveChangesAsync();

            var service = CreateCheckoutService(db);
            var orderId = await service.CreateHoldAsync(
                "customer-1",
                "Test Customer",
                "customer@example.test");

            var order = await db.Orders.Include(item => item.Items).SingleAsync(
                item => item.Id == orderId);
            Assert.Multiple(() =>
            {
                Assert.That(order.Status, Is.EqualTo(OrderStatus.AwaitingPayment));
                Assert.That(order.ExpiresAtUtc, Is.Not.Null);
                Assert.That(order.Subtotal, Is.EqualTo(50m));
                Assert.That(order.Total, Is.EqualTo(50m));
            });
            await service.ExpireHoldAsync(order);
        }

        await using var verification = CreateContext();
        Assert.Multiple(() =>
        {
            Assert.That(verification.TicketCategories.Single().AvailableQuantity, Is.EqualTo(2));
            Assert.That(verification.Orders.Single().Status, Is.EqualTo(OrderStatus.Expired));
        });
    }

    [Test]
    public async Task ConfirmIsIdempotentForTheSameAttempt()
    {
        await using var db = CreateContext();
        var category = await db.TicketCategories.SingleAsync();
        db.CartItems.Add(new CartItem
        {
            UserId = "customer-1",
            TicketCategoryId = category.Id,
            Quantity = 1
        });
        await db.SaveChangesAsync();
        var service = CreateCheckoutService(db);
        var orderId = await service.CreateHoldAsync(
            "customer-1",
            "Test Customer",
            "customer@example.test");

        var first = await service.ConfirmAsync(
            orderId,
            "customer-1",
            "Test card",
            "4242424242424242",
            "attempt-1");
        var second = await service.ConfirmAsync(
            orderId,
            "customer-1",
            "Test card",
            "4242424242424242",
            "attempt-1");

        Assert.Multiple(() =>
        {
            Assert.That(first.Outcome, Is.EqualTo(SimulatedPaymentOutcome.Succeeded));
            Assert.That(second.Outcome, Is.EqualTo(SimulatedPaymentOutcome.Succeeded));
            Assert.That(db.Payments.Count(), Is.EqualTo(1));
            Assert.That(db.Tickets.Count(), Is.EqualTo(1));
        });
    }

    private ApplicationDbContext CreateContext() =>
        new(options);

    private static CheckoutService CreateCheckoutService(ApplicationDbContext db)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Checkout:HoldMinutes"] = "10",
                ["Checkout:ServiceFeePercent"] = "0",
                ["Checkout:TaxPercent"] = "0",
                ["Checkout:CurrencyCode"] = "USD"
            })
            .Build();
        return new CheckoutService(db, new SimulatedPaymentGateway(), configuration);
    }
}
