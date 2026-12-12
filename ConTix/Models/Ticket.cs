using System.ComponentModel.DataAnnotations;

namespace ConTix.Models;

public class Ticket
{
    public int Id { get; set; }

    public int OrderItemId { get; set; }
    public OrderItem OrderItem { get; set; } = null!;

    [Required, StringLength(32)]
    public string Code { get; set; } = Guid.NewGuid().ToString("N").ToUpperInvariant();

    public DateTime IssuedAtUtc { get; set; } = DateTime.UtcNow;

    [StringLength(120)]
    public string? HolderName { get; set; }
}
