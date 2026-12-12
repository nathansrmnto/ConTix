using ConTix.Startup;

namespace ConTix.Tests;

[TestFixture]
public sealed class DemoConcertFactoryTests
{
    [Test]
    public void CreateUsesUtcPmTimeAndPlaceholderLocation()
    {
        var now = new DateTime(2026, 12, 12, 6, 45, 0, DateTimeKind.Utc);

        var concert = DemoConcertFactory.Create(now);

        Assert.Multiple(() =>
        {
            Assert.That(concert.EventDateUtc, Is.EqualTo(
                new DateTime(2027, 2, 10, 19, 30, 0, DateTimeKind.Utc)));
            Assert.That(concert.EventDateUtc.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(concert.Venue,
                Is.EqualTo("XX City, XX Province/State/Prefecture, XX Country"));
            Assert.That(concert.Title, Is.EqualTo("The Midnight Signals — Live in XX City"));
        });
    }
}
