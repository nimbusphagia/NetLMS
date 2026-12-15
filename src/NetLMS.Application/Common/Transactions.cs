namespace NetLMS.Application.Common;

public static class Transactions
{
    // For work that saves more than once; without commit it is a dry run that leaves nothing behind
    public static async Task<T> InTransactionAsync<T>(this IAppDbContext db, bool commit, Func<Task<T>> work, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        T result = await work();
        if (commit)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        return result;
    }
}
