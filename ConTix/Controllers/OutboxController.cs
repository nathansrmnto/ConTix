using ConTix.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConTix.Controllers;

[Authorize(Roles = "Administrator")]
public sealed class OutboxController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var messages = await db.OutboxMessages
            .AsNoTracking()
            .OrderByDescending(message => message.CreatedAtUtc)
            .Take(100)
            .ToListAsync(cancellationToken);
        return View(messages);
    }
}
