using System.ComponentModel.DataAnnotations;

namespace ConTix.Models;

public class Payment
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public decimal Amount { get; set; }

    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    public bool IsSimulated { get; set; } = true;

    [StringLength(32)]
    public string? Method { get; set; }

    [StringLength(32)]
    public string? Brand { get; set; }

    [StringLength(4)]
    public string? Last4 { get; set; }

    [StringLength(64)]
    public string? IdempotencyKey { get; set; }

    [StringLength(200)]
    public string? FailureReason { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? CompletedAtUtc { get; set; }

    public string? Reference { get; set; }
}
