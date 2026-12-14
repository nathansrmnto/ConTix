using System.Data;
using ConTix.Data;
using ConTix.Models;
using Microsoft.EntityFrameworkCore;

namespace ConTix.Services;

public enum CheckInOutcome
{
    Valid,
    AlreadyUsed,
    Invalid,
    WrongEvent,
    Expired
}

public sealed record CheckInResult(
    CheckInOutcome Outcome,
    Ticket? Ticket = null,
    DateTime? UsedAtUtc = null);

public sealed class TicketService(
    ApplicationDbContext db,
    QrCodeService qrCodeService,
    TicketPdfService pdfService,
    CalendarService calendarService)
{
    public async Task<IReadOnlyList<Ticket>> GetWalletAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        return await db.Tickets
            .AsNoTracking()
            .Where(ticket => ticket.OrderItem.Order.UserId == userId)
            .Include(ticket => ticket.OrderItem)
            .ThenInclude(item => item.TicketCategory)
            .ThenInclude(category => category.Concert)
            .Include(ticket => ticket.OrderItem.Order)
            .OrderBy(ticket => ticket.OrderItem.EventDateUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<Ticket?> GetForUserAsync(
        int ticketId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        return await db.Tickets
            .AsNoTracking()
            .Where(ticket =>
                ticket.Id == ticketId &&
                ticket.OrderItem.Order.UserId == userId)
            .Include(ticket => ticket.OrderItem)
            .ThenInclude(item => item.TicketCategory)
            .ThenInclude(category => category.Concert)
            .Include(ticket => ticket.OrderItem.Order)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<byte[]> GetQrAsync(
        int ticketId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var ticket = await GetForUserAsync(ticketId, userId, cancellationToken)
            ?? throw new UnauthorizedAccessException("You cannot access this ticket.");
        return qrCodeService.CreatePng(ticket.Code);
    }

    public async Task<byte[]> GetPdfAsync(
        int ticketId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var ticket = await GetForUserAsync(ticketId, userId, cancellationToken)
            ?? throw new UnauthorizedAccessException("You cannot access this ticket.");
        return pdfService.Create(ticket);
    }

    public async Task<byte[]> GetCalendarAsync(
        int ticketId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var ticket = await GetForUserAsync(ticketId, userId, cancellationToken)
            ?? throw new UnauthorizedAccessException("You cannot access this ticket.");
        return calendarService.CreateIcs(ticket);
    }

    public async Task<CheckInResult> CheckInAsync(
        string code,
        string staffUserId,
        int? eventId = null,
        CancellationToken cancellationToken = default)
    {
        return await TransactionRunner.ExecuteAsync(
            db,
            IsolationLevel.Serializable,
            async () =>
            {
                var ticket = await db.Tickets
            .Include(item => item.OrderItem)
            .ThenInclude(item => item.TicketCategory)
            .ThenInclude(category => category.Concert)
            .SingleOrDefaultAsync(item => item.Code == code, cancellationToken);
                if (ticket is null)
                {
                    return new CheckInResult(CheckInOutcome.Invalid);
                }
                if (eventId.HasValue && ticket.OrderItem.TicketCategory.ConcertId != eventId.Value)
                {
                    return new CheckInResult(CheckInOutcome.WrongEvent, ticket);
                }
                if (ticket.Status == TicketStatus.Used)
        {
            return new CheckInResult(
                CheckInOutcome.AlreadyUsed,
                ticket,
                ticket.UsedAtUtc);
        }
                if (ticket.Status != TicketStatus.Valid)
        {
            return new CheckInResult(CheckInOutcome.Invalid, ticket);
        }

                var now = DateTime.UtcNow;
                if (ticket.OrderItem.EventDateUtc < now.AddHours(-12))
        {
            return new CheckInResult(CheckInOutcome.Expired, ticket);
        }

                var affected = await db.Tickets
            .Where(item => item.Id == ticket.Id && item.Status == TicketStatus.Valid)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(item => item.Status, TicketStatus.Used)
                    .SetProperty(item => item.UsedAtUtc, now)
                    .SetProperty(item => item.CheckedInByUserId, staffUserId),
                cancellationToken);
                if (affected != 1)
        {
            return new CheckInResult(CheckInOutcome.AlreadyUsed, ticket);
        }

                return new CheckInResult(CheckInOutcome.Valid, ticket, now);
            },
            cancellationToken);
    }
}
