using ConTix.Models;

namespace ConTix.Startup;

public static class DemoConcertFactory
{
    public static Concert Create(DateTime utcNow)
    {
        var eventDateUtc = utcNow.AddDays(60).Date.AddHours(19).AddMinutes(30);
        return new Concert
        {
            Title = "The Midnight Signals — Live in XX City",
            Artist = "The Midnight Signals",
            Genre = "Indie Rock",
            Venue = "XX City, XX Province/State/Prefecture, XX Country",
            Description = "A sample concert for trying the ConTix ticket checkout flow.",
            EventDateUtc = eventDateUtc,
            SalesOpenUtc = utcNow,
            SalesCloseUtc = utcNow.AddDays(59),
            Status = ConcertStatus.Upcoming,
            TicketCategories =
            [
                new TicketCategory
                {
                    Name = "General Admission",
                    Description = "Standard entry.",
                    Price = 45m,
                    Capacity = 50,
                    AvailableQuantity = 50
                },
                new TicketCategory
                {
                    Name = "VIP Experience",
                    Description = "Premium entry near the stage with priority admission.",
                    Price = 150m,
                    Capacity = 10,
                    AvailableQuantity = 10
                },
                new TicketCategory
                {
                    Name = "Balcony",
                    Description = "Balcony-level entry with an elevated view.",
                    Price = 85m,
                    Capacity = 25,
                    AvailableQuantity = 25
                }
            ]
        };
    }
}
