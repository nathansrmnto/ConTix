using System.ComponentModel.DataAnnotations;

namespace ConTix.Models;

public class CartItem
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public int TicketCategoryId { get; set; }
    public TicketCategory TicketCategory { get; set; } = null!;

    [Range(1, 10)]
    public int Quantity { get; set; }
}
