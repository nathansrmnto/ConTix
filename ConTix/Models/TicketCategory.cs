using System.ComponentModel.DataAnnotations;

namespace ConTix.Models;

public class TicketCategory
{
    public int Id { get; set; }

    public int ConcertId { get; set; }
    public Concert Concert { get; set; } = null!;

    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(0.01, 1000000)]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue)]
    public int Capacity { get; set; }

    [Range(0, int.MaxValue)]
    public int AvailableQuantity { get; set; }

    public ICollection<Registration> Registrations { get; set; } = [];
}
