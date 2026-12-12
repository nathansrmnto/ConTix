using System.ComponentModel.DataAnnotations;

namespace ConTix.Models;

public class Order
{
    public int Id { get; set; }

    [Required, StringLength(32)]
    public string Reference { get; set; } = Guid.NewGuid().ToString("N").ToUpperInvariant();

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public decimal Total { get; set; }

    [Required, StringLength(120)]
    public string BuyerName { get; set; } = string.Empty;

    [Required, StringLength(256)]
    public string BuyerEmail { get; set; } = string.Empty;

    public decimal Subtotal { get; set; }
    public decimal ServiceFee { get; set; }
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }

    [Required, StringLength(3)]
    public string CurrencyCode { get; set; } = "USD";

    public DateTime? ExpiresAtUtc { get; set; }

    [StringLength(64)]
    public string? IdempotencyKey { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;

    public byte[] RowVersion { get; set; } = [];

    public ICollection<OrderItem> Items { get; set; } = [];
    public ICollection<OrderStatusHistory> StatusHistory { get; set; } = [];
    public ICollection<Payment> Payments { get; set; } = [];
}

public enum OrderStatus
{
    Pending,
    AwaitingPayment,
    PaymentConfirmed,
    Confirmed,
    Cancelled,
    Refunded,
    Completed,
    Expired
}

public enum PaymentStatus
{
    Pending,
    Confirmed,
    Failed,
    Refunded,
    Processing,
    RequiresAction,
    Expired,
    PartiallyRefunded
}
