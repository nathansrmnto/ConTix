using System.ComponentModel.DataAnnotations;

namespace ConTix.Models;

public class Registration
{
    public int Id { get; set; }

    [Required, StringLength(16)]
    public string ConfirmationCode { get; set; } = string.Empty;

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public int TicketCategoryId { get; set; }
    public TicketCategory TicketCategory { get; set; } = null!;

    [Range(1, 10)]
    public int Quantity { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}
