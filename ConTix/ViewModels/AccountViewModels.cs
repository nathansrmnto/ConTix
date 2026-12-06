using System.ComponentModel.DataAnnotations;
using ConTix.Models;

namespace ConTix.ViewModels;

public class RegisterViewModel
{
    [Required, StringLength(120)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    [Compare(nameof(Password))]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class LoginViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

public class ProfileViewModel
{
    [Required, StringLength(120)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Phone]
    [Display(Name = "Phone number")]
    public string? PhoneNumber { get; set; }
}

public class ChangePasswordViewModel
{
    [Required, DataType(DataType.Password)]
    [Display(Name = "Current password")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8)]
    [Display(Name = "New password")]
    public string NewPassword { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    [Compare(nameof(NewPassword))]
    [Display(Name = "Confirm new password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class CustomerDashboardViewModel
{
    public IReadOnlyList<Concert> UpcomingConcerts { get; init; } = [];
    public IReadOnlyList<Order> RecentOrders { get; init; } = [];
    public int PendingOrders { get; init; }
    public int ConfirmedOrders { get; init; }
    public int IssuedTickets { get; init; }
}

public class AdminCustomerViewModel
{
    public string UserId { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public int OrderCount { get; init; }
    public bool IsBlocked { get; init; }
}

public class OrdersIndexViewModel
{
    public IReadOnlyList<Order> Orders { get; init; } = [];
    public bool IsAdministrator { get; init; }
    public string? Search { get; init; }
    public OrderStatus? Status { get; init; }
    public PaymentStatus? PaymentStatus { get; init; }
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
    public string Sort { get; init; } = "newest";
    public int Page { get; init; }
    public int TotalPages { get; init; }
}

public class ConcertFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required, StringLength(160)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(160)]
    public string Artist { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Required, StringLength(80)]
    public string Genre { get; set; } = string.Empty;

    [Required, StringLength(160)]
    public string Venue { get; set; } = string.Empty;

    [StringLength(500)]
    [Url]
    [Display(Name = "Poster image URL")]
    public string? PosterUrl { get; set; }

    [Display(Name = "Event date and time (UTC)")]
    public DateTime EventDateUtc { get; set; }

    [Display(Name = "Ticket sales open (UTC)")]
    public DateTime SalesOpenUtc { get; set; }

    [Display(Name = "Ticket sales close (UTC)")]
    public DateTime SalesCloseUtc { get; set; }

    public ConcertStatus Status { get; set; } = ConcertStatus.Upcoming;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SalesOpenUtc >= SalesCloseUtc)
        {
            yield return new ValidationResult(
                "Ticket sales must close after they open.",
                [nameof(SalesCloseUtc)]);
        }

        if (EventDateUtc <= SalesCloseUtc)
        {
            yield return new ValidationResult(
                "The event must take place after ticket sales close.",
                [nameof(EventDateUtc)]);
        }
    }

    public Concert ToConcert() => new()
    {
        Title = Title.Trim(),
        Artist = Artist.Trim(),
        Description = Description?.Trim(),
        Genre = Genre.Trim(),
        Venue = Venue.Trim(),
        PosterUrl = PosterUrl?.Trim(),
        EventDateUtc = DateTime.SpecifyKind(EventDateUtc, DateTimeKind.Utc),
        SalesOpenUtc = DateTime.SpecifyKind(SalesOpenUtc, DateTimeKind.Utc),
        SalesCloseUtc = DateTime.SpecifyKind(SalesCloseUtc, DateTimeKind.Utc),
        Status = Status
    };

    public static ConcertFormViewModel FromConcert(Concert concert) => new()
    {
        Id = concert.Id,
        Title = concert.Title,
        Artist = concert.Artist,
        Description = concert.Description,
        Genre = concert.Genre,
        Venue = concert.Venue,
        PosterUrl = concert.PosterUrl,
        EventDateUtc = concert.EventDateUtc,
        SalesOpenUtc = concert.SalesOpenUtc,
        SalesCloseUtc = concert.SalesCloseUtc,
        Status = concert.Status
    };
}
