using ConTix.Data;
using ConTix.Models;
using ConTix.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ConTix.Tests;

[TestFixture]
public sealed class TicketServiceTests
{
    private SqliteConnection connection = null!;
    private DbContextOptions<ApplicationDbContext> options = null!;
    private int ticketId;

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
            FullName = "Ticket Customer"
        });
        var concert = new Concert
        {
            Title = "Wallet concert",
            Artist = "Wallet artist",
            Genre = "Rock",
            Venue = "Wallet venue",
            EventDateUtc = DateTime.UtcNow.AddDays(2),
            SalesOpenUtc = DateTime.UtcNow.AddDays(-1),
            SalesCloseUtc = DateTime.UtcNow.AddDays(1),
            Status = ConcertStatus.Upcoming,
            TicketCategories =
            [
                new TicketCategory
                {
                    Name = "General",
                    Price = 50m,
                    Capacity = 10,
                    AvailableQuantity = 9
                }
            ]
        };
        db.Concerts.Add(concert);
        await db.SaveChangesAsync();

        var category = concert.TicketCategories.Single();
        var order = new Order
        {
            UserId = "customer-1",
            BuyerName = "Ticket Customer",
            BuyerEmail = "customer@example.test",
            Reference = "WALLET-ORDER",
            Status = OrderStatus.Confirmed,
            PaymentStatus = PaymentStatus.Confirmed,
            Subtotal = 50m,
            Total = 50m,
            CurrencyCode = "USD"
        };
        var item = new OrderItem
        {
            TicketCategoryId = category.Id,
            ConcertTitle = concert.Title,
            Artist = concert.Artist,
            Venue = concert.Venue,
            EventDateUtc = concert.EventDateUtc,
            TicketCategoryName = category.Name,
            Quantity = 1,
            UnitPrice = 50m
        };
        var ticket = new Ticket
        {
            Code = "TICKET-CODE-123",
            HolderName = "Ticket Customer",
            Status = TicketStatus.Valid
        };
        item.Tickets.Add(ticket);
        order.Items.Add(item);
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        ticketId = ticket.Id;
    }

    [TearDown]
    public async Task TearDownAsync() => await connection.DisposeAsync();

    [Test]
    public async Task WalletReturnsOnlyOwnedTickets()
    {
        await using var db = CreateContext();
        var service = CreateTicketService(db);

        var tickets = await service.GetWalletAsync("customer-1");

        Assert.That(tickets, Has.Count.EqualTo(1));
        Assert.That(tickets[0].Code, Is.EqualTo("TICKET-CODE-123"));
    }

    [Test]
    public async Task CheckInIsAtomicAndIdempotent()
    {
        await using var db = CreateContext();
        var service = CreateTicketService(db);

        var first = await service.CheckInAsync("TICKET-CODE-123", "staff-1");
        var second = await service.CheckInAsync("TICKET-CODE-123", "staff-1");
        db.ChangeTracker.Clear();

        Assert.Multiple(() =>
        {
            Assert.That(first.Outcome, Is.EqualTo(CheckInOutcome.Valid));
            Assert.That(second.Outcome, Is.EqualTo(CheckInOutcome.AlreadyUsed));
            Assert.That(db.Tickets.Single().Status, Is.EqualTo(TicketStatus.Used));
            Assert.That(db.Tickets.Single().CheckedInByUserId, Is.EqualTo("staff-1"));
        });
    }

    [Test]
    public async Task TicketQrPdfAndCalendarAreGeneratedLocally()
    {
        await using var db = CreateContext();
        var service = CreateTicketService(db);

        var qr = await service.GetQrAsync(ticketId, "customer-1");
        var pdf = await service.GetPdfAsync(ticketId, "customer-1");
        var calendar = await service.GetCalendarAsync(ticketId, "customer-1");

        Assert.Multiple(() =>
        {
            Assert.That(qr, Has.Length.GreaterThan(100));
            Assert.That(pdf, Has.Length.GreaterThan(100));
            Assert.That(System.Text.Encoding.ASCII.GetString(pdf[..5]), Is.EqualTo("%PDF-"));
            Assert.That(System.Text.Encoding.UTF8.GetString(calendar),
                Does.Contain("TRIGGER:-PT24H"));
        });
    }

    [Test]
    public async Task TicketOwnershipIsEnforced()
    {
        await using var db = CreateContext();
        var service = CreateTicketService(db);

        Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.GetQrAsync(ticketId, "other-user"));
    }

    private ApplicationDbContext CreateContext() => new(options);

    private static TicketService CreateTicketService(ApplicationDbContext db)
    {
        var qr = new QrCodeService();
        return new TicketService(db, qr, new TicketPdfService(qr), new CalendarService());
    }
}
