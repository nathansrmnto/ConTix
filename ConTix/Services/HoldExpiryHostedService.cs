using ConTix.Data;
using ConTix.Models;
using Microsoft.EntityFrameworkCore;

namespace ConTix.Services;

public sealed class HoldExpiryHostedService(
    IServiceScopeFactory scopeFactory,
    ILogger<HoldExpiryHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ExpireBatchAsync(stoppingToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Expired hold cleanup failed.");
            }

            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }

    private async Task ExpireBatchAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var now = DateTime.UtcNow;
        var orders = await db.Orders
            .Where(order =>
                order.Status == OrderStatus.AwaitingPayment &&
                order.ExpiresAtUtc.HasValue &&
                order.ExpiresAtUtc.Value <= now)
            .Include(order => order.Items)
            .Take(100)
            .ToListAsync(cancellationToken);
        var checkoutService = scope.ServiceProvider.GetRequiredService<CheckoutService>();
        foreach (var order in orders)
        {
            await checkoutService.ExpireHoldAsync(order, cancellationToken);
        }
    }
}
