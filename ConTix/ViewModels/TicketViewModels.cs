using ConTix.Models;
using ConTix.Services;

namespace ConTix.ViewModels;

public sealed class TicketWalletViewModel
{
    public IReadOnlyList<Ticket> Upcoming { get; init; } = [];
    public IReadOnlyList<Ticket> Past { get; init; } = [];
}

public sealed class CheckInViewModel
{
    public string? Code { get; set; }
    public int? EventId { get; set; }
    public CheckInResult? Result { get; set; }
}
