using ConTix.Data;
using ConTix.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ConTix.Tests;

[TestFixture]
public sealed class OutboxEmailSenderTests
{
    [Test]
    public async Task SendsToOutboxWithoutExternalService()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var sender = new OutboxEmailSender(db);

        await sender.SendAsync(
            "customer@example.test",
            "ConTix test",
            "Simulated message");

        var message = db.OutboxMessages.Single();
        Assert.Multiple(() =>
        {
            Assert.That(message.Recipient, Is.EqualTo("customer@example.test"));
            Assert.That(message.Subject, Is.EqualTo("ConTix test"));
            Assert.That(message.Body, Is.EqualTo("Simulated message"));
        });
    }
}
