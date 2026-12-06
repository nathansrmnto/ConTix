using System.ComponentModel.DataAnnotations;

namespace ConTix.Models;

public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public int TicketCategoryId { get; set; }
    public TicketCategory TicketCategory { get; set; } = null!;

    [Required, StringLength(160)]
    public string ConcertTitle { get; set; } = string.Empty;

    [Required, StringLength(160)]
    public string Artist { get; set; } = string.Empty;

    [Required, StringLength(160)]
    public string Venue { get; set; } = string.Empty;

    public DateTime EventDateUtc { get; set; }

    [Required, StringLength(80)]
    public string TicketCategoryName { get; set; } = string.Empty;

    [Range(1, 10)]
    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal Subtotal => UnitPrice * Quantity;

    public ICollection<Ticket> Tickets { get; set; } = [];
}
