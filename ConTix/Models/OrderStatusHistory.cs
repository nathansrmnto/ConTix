using System.ComponentModel.DataAnnotations;

namespace ConTix.Models;

public class OrderStatusHistory
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public OrderStatus Status { get; set; }

    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;

    [StringLength(200)]
    public string? Note { get; set; }

    public string? ChangedByUserId { get; set; }
}
