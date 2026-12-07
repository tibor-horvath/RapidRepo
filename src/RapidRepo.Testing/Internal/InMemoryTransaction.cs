using RapidRepo.UnitOfWork;

namespace RapidRepo.Testing.Internal;

/// <summary>
/// A transaction of the in-memory provider: the unit of work's commits go to <paramref name="overlay"/> until it
/// commits, which merges them into the store atomically, or ends otherwise, which discards them.
/// </summary>
internal sealed class InMemoryTransaction(InMemorySession session, TransactionOverlay overlay) : IUnitOfWorkTransaction
{
    private bool _completed;

    /// <exception cref="Concurrency.ConcurrencyException">
    /// Another unit of work changed or removed a row this transaction updated or removed. Nothing is written.
    /// </exception>
    public Task CommitAsync(CancellationToken cancellationToken = default)
    {
        if (_completed)
            throw new InvalidOperationException("The transaction has already been committed or rolled back.");

        _completed = true;
        return session.CommitTransactionAsync(overlay, cancellationToken);
    }

    public Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        Rollback();
        return Task.CompletedTask;
    }

    public void Dispose() => Rollback();

    public ValueTask DisposeAsync()
    {
        Rollback();
        return ValueTask.CompletedTask;
    }

    private void Rollback()
    {
        if (_completed)
            return;

        _completed = true;
        session.RollbackTransaction(overlay);
    }
}
