using System.ComponentModel.DataAnnotations;

namespace ConTix.Models;

public class OutboxMessage
{
    public int Id { get; set; }

    [Required, StringLength(256)]
    public string Recipient { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    public string Body { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
