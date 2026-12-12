using System.ComponentModel.DataAnnotations;
using ConTix.Models;

namespace ConTix.ViewModels;

public sealed class CheckoutDetailsViewModel
{
    [Required, StringLength(120)]
    [Display(Name = "Buyer name")]
    public string BuyerName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    [Display(Name = "Email")]
    public string BuyerEmail { get; set; } = string.Empty;

    public IReadOnlyList<CartItem> Items { get; set; } = [];
    public decimal Subtotal { get; set; }
    public decimal ServiceFee { get; set; }
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }
    public decimal Total { get; set; }
    public string CurrencyCode { get; set; } = "USD";
}

public sealed class PaymentViewModel
{
    public int OrderId { get; init; }
    public string Reference { get; init; } = string.Empty;
    public decimal Total { get; init; }
    public DateTime ExpiresAtUtc { get; init; }
    public string CurrencyCode { get; init; } = "USD";
    public string IdempotencyKey { get; init; } = Guid.NewGuid().ToString("N");
}

public sealed class ConfirmationViewModel
{
    public Order Order { get; init; } = null!;
}

public sealed class ChallengeViewModel
{
    public int OrderId { get; init; }
    public string IdempotencyKey { get; init; } = string.Empty;
}
