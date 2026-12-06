using System.ComponentModel.DataAnnotations;

namespace ConTix.Models;

public class Concert
{
    public int Id { get; set; }

    [Required, StringLength(160)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(160)]
    public string Artist { get; set; } = string.Empty;

    [Required, StringLength(80)]
    public string Genre { get; set; } = string.Empty;

    [Required, StringLength(160)]
    public string Venue { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [StringLength(500)]
    [Url]
    public string? PosterUrl { get; set; }

    public DateTime EventDateUtc { get; set; }

    public DateTime SalesOpenUtc { get; set; }

    public DateTime SalesCloseUtc { get; set; }

    public ConcertStatus Status { get; set; } = ConcertStatus.Upcoming;

    public ICollection<TicketCategory> TicketCategories { get; set; } = [];
}

public enum ConcertStatus
{
    Upcoming = 0,
    Completed = 1,
    Cancelled = 2,
    Ongoing = 3
}
