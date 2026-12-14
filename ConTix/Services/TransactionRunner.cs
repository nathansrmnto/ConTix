using System.Data;
using ConTix.Data;
using Microsoft.EntityFrameworkCore;

namespace ConTix.Services;

public static class TransactionRunner
{
    public static Task<TResult> ExecuteAsync<TResult>(
        ApplicationDbContext db,
        IsolationLevel isolationLevel,
        Func<Task<TResult>> operation,
        CancellationToken cancellationToken = default)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(async () =>
        {
            await using var transaction =
                await db.Database.BeginTransactionAsync(isolationLevel, cancellationToken);
            var result = await operation();
            await transaction.CommitAsync(cancellationToken);
            return result;
        });
    }
}
