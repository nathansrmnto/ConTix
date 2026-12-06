using System.Data;
using ConTix.Data;
using ConTix.Models;
using Microsoft.EntityFrameworkCore;

namespace ConTix.Services;

public enum RegistrationAttemptStatus
{
    Registered,
    InvalidQuantity,
    CategoryNotFound,
    ConcertUnavailable,
    NotEnoughCapacity
}

public sealed record RegistrationAttempt(
    RegistrationAttemptStatus Status,
    Registration? Registration = null);

public class TicketRegistrationService(ApplicationDbContext db)
{
    public async Task<RegistrationAttempt> RegisterAsync(
        string userId,
        int ticketCategoryId,
        int quantity)
    {
        if (quantity is < 1 or > 10)
        {
            return new RegistrationAttempt(RegistrationAttemptStatus.InvalidQuantity);
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var category = await db.TicketCategories
            .Include(item => item.Concert)
            .SingleOrDefaultAsync(item => item.Id == ticketCategoryId);
        if (category is null)
        {
            return new RegistrationAttempt(RegistrationAttemptStatus.CategoryNotFound);
        }

        if (category.Concert.Status != ConcertStatus.Upcoming ||
            category.Concert.EventDateUtc <= DateTime.UtcNow)
        {
            return new RegistrationAttempt(RegistrationAttemptStatus.ConcertUnavailable);
        }

        if (category.AvailableQuantity < quantity)
        {
            return new RegistrationAttempt(RegistrationAttemptStatus.NotEnoughCapacity);
        }

        category.AvailableQuantity -= quantity;
        var registration = new Registration
        {
            ConfirmationCode = Guid.NewGuid().ToString("N")[..12].ToUpperInvariant(),
            UserId = userId,
            TicketCategory = category,
            Quantity = quantity,
            CreatedAtUtc = DateTime.UtcNow
        };
        db.Registrations.Add(registration);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return new RegistrationAttempt(RegistrationAttemptStatus.Registered, registration);
    }
}
