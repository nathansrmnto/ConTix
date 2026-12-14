using ConTix.Models;

namespace ConTix.Services;

public sealed class CalendarService
{
    public byte[] CreateIcs(Ticket ticket)
    {
        var orderItem = ticket.OrderItem;
        var start = orderItem.EventDateUtc.ToUniversalTime();
        var end = start.AddHours(2);
        var uid = $"{ticket.Code}@contix.local";
        var description = $"Ticket {ticket.Code} for {orderItem.ConcertTitle}.";
        var content =
            "BEGIN:VCALENDAR\r\n"
            + "VERSION:2.0\r\n"
            + "PRODID:-//ConTix//Ticket Calendar//EN\r\n"
            + "CALSCALE:GREGORIAN\r\n"
            + "METHOD:PUBLISH\r\n"
            + "BEGIN:VEVENT\r\n"
            + $"UID:{uid}\r\n"
            + $"DTSTAMP:{DateTime.UtcNow:yyyyMMdd'T'HHmmss'Z'}\r\n"
            + $"DTSTART:{start:yyyyMMdd'T'HHmmss'Z'}\r\n"
            + $"DTEND:{end:yyyyMMdd'T'HHmmss'Z'}\r\n"
            + $"SUMMARY:{Escape(orderItem.ConcertTitle)}\r\n"
            + $"DESCRIPTION:{Escape(description)}\r\n"
            + $"LOCATION:{Escape(orderItem.Venue)}\r\n"
            + "BEGIN:VALARM\r\n"
            + "TRIGGER:-PT24H\r\n"
            + "ACTION:DISPLAY\r\n"
            + "DESCRIPTION:ConTix event reminder\r\n"
            + "END:VALARM\r\n"
            + "END:VEVENT\r\n"
            + "END:VCALENDAR\r\n";
        return System.Text.Encoding.UTF8.GetBytes(content);
    }

    private static string Escape(string value)
    {
        return value
            .Replace("\\", "\\\\")
            .Replace(",", "\\,")
            .Replace(";", "\\;")
            .Replace("\r", string.Empty)
            .Replace("\n", "\\n");
    }
}
