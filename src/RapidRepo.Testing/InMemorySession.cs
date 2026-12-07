using RapidRepo.Concurrency;
using RapidRepo.Entities;
using RapidRepo.Entities.Interfaces;
using RapidRepo.Repositories;
using RapidRepo.Tenancy;
using RapidRepo.Testing.Internal;

namespace RapidRepo.Testing;

/// <summary>
/// The state one <see cref="InMemoryUnitOfWork{TUserKey}"/> shares with its repositories: the entities it tracks, the
/// changes it has staged, and its open transaction. It plays the part a <c>DbContext</c> plays for the EF Core
/// provider.
/// </summary>
/// <remarks>
/// Get it from <see cref="InMemoryUnitOfWork{TUserKey}.Session"/> to create a custom repository derived from
/// <see cref="InMemoryRepository{TEntity, TKey}"/>. It has no public members of its own.
/// </remarks>
public sealed class InMemorySession
{
    private readonly Func<Type, object> _requireReadTenant;

    internal InMemorySession(InMemoryStore store, TimeProvider clock, Func<Type, object> requireReadTenant)
    {
        Store = store;
        Clock = clock;
        _requireReadTenant = requireReadTenant;
        Tracker = new ChangeTracker(store.Options.Cloner);
        Rules = new QueryRules(store.Options);
    }

    internal InMemoryStore Store { get; }

    /// <summary>The clock for the provisional <c>DeletedAt</c> a soft delete sets before the commit stamps it.</summary>
    internal TimeProvider Clock { get; }

    internal ChangeTracker Tracker { get; }

    internal QueryRules Rules { get; }

    /// <summary>The open transaction's writes, or <see langword="null"/> outside a transaction.</summary>
    internal TransactionOverlay? Transaction { get; private set; }

    /// <summary>The rows this session sees: its transaction's writes over the committed rows.</summary>
    private IRowSet View => (IRowSet?)Transaction ?? Store.Committed;

    private IEntityCloner Cloner => Store.Options.Cloner;

    /// <summary>
    /// Copies of the rows of <typeparamref name="TEntity"/> a read may see: without soft-deleted rows unless the
    /// options include them, and only the current tenant's rows.
    /// </summary>
    /// <exception cref="TenantViolationException">The entity is a tenant entity and there is no current tenant.</exception>
    internal List<TEntity> ReadRows<TEntity>(ReadOptions? options)
        where TEntity : class
    {
        // Resolved before taking the lock: it may call the application's tenant provider.
        var visible = Visibility<TEntity>(options);

        using var held = Store.Lock.Enter();
        return [.. View.Rows(typeof(TEntity)).Where(visible).Select(row => (TEntity)Cloner.Clone(row))];
    }

    /// <summary>A copy of the stored row with <paramref name="key"/>, whatever its tenant or deletion state.</summary>
    internal object? FindStored(RowKey key)
    {
        using var held = Store.Lock.Enter();
        return View.Find(key) is { } row ? Cloner.Clone(row) : null;
    }

    /// <summary>Writes the staged changes, or nothing when any of them can't be written.</summary>
    internal void Persist(IReadOnlyList<InMemoryStagedChange> changes)
    {
        using (Store.Lock.Enter())
            Write(changes);

        Tracker.AcceptChanges();
    }

    /// <inheritdoc cref="Persist" />
    internal async Task PersistAsync(IReadOnlyList<InMemoryStagedChange> changes, CancellationToken cancellationToken)
    {
        using (await Store.Lock.EnterAsync(cancellationToken))
            Write(changes);

        Tracker.AcceptChanges();
    }

    /// <summary>Opens a transaction: the session's commits write to a new overlay until it ends.</summary>
    internal TransactionOverlay BeginTransaction() => Transaction = new TransactionOverlay(Store.Committed);

    /// <summary>
    /// Merges <paramref name="transaction"/>'s writes into the committed rows. The transaction is over either way.
    /// </summary>
    internal async Task CommitTransactionAsync(TransactionOverlay transaction, CancellationToken cancellationToken)
    {
        if (Transaction != transaction)
            throw new InvalidOperationException("The transaction is not the unit of work's open transaction.");

        Transaction = null;

        using (await Store.Lock.EnterAsync(cancellationToken))
            transaction.MergeInto(Store.Committed);
    }

    /// <summary>Discards <paramref name="transaction"/>'s writes, if it is still the open transaction.</summary>
    internal void RollbackTransaction(TransactionOverlay transaction)
    {
        if (Transaction == transaction)
            Transaction = null;
    }

    private Func<object, bool> Visibility<TEntity>(ReadOptions? options)
        where TEntity : class
    {
        var hideDeleted = EntityTraits<TEntity>.SupportsSoftDelete && !(options ?? ReadOptions.Default).IncludeDeleted;

        // In a host scope every tenant's rows are visible; otherwise only the current tenant's, and none without one.
        var tenant = TenantTraits.IsTenantEntity(typeof(TEntity)) && !AmbientTenant.IsHostScope
            ? _requireReadTenant(typeof(TEntity))
            : null;

        return row =>
            (!hideDeleted || ((IDeletableEntity)row).DeletedAt is null)
            && (tenant is null || Equals(TenantTraits.GetTenantId(row), tenant));
    }

    /// <summary>
    /// Checks every change against the rows this session sees, then writes them all: two phases, so a failed check
    /// writes nothing. Called under the store's lock.
    /// </summary>
    private void Write(IReadOnlyList<InMemoryStagedChange> changes)
    {
        var view = View;
        Check(view, changes);

        foreach (var change in changes)
        {
            var entry = change.Entry;

            switch (change.State)
            {
                case UnitOfWork.StagedChangeState.Added:
                    var key = Store.AssignKey(entry.Table, entry.Entity);
                    view.Put(new RowKey(entry.Table, key), Cloner.Clone(entry.Entity));
                    break;

                case UnitOfWork.StagedChangeState.Modified:
                    view.Put(entry.Key!.Value, UpdatedRow(view.Find(entry.Key!.Value)!, entry));
                    break;

                case UnitOfWork.StagedChangeState.Deleted:
                    view.Remove(entry.Key!.Value);
                    break;
            }
        }
    }

    /// <exception cref="InvalidOperationException">An insert's key is already used, or can't be generated.</exception>
    /// <exception cref="ConcurrencyException">
    /// An updated or removed row doesn't exist, or a versioned one no longer has the version the entity was read at.
    /// </exception>
    private void Check(IRowSet view, IReadOnlyList<InMemoryStagedChange> changes)
    {
        var inserted = new HashSet<RowKey>();
        var conflicts = new List<object>();

        foreach (var change in changes)
        {
            var entry = change.Entry;

            if (change.State == UnitOfWork.StagedChangeState.Added)
            {
                if (entry.Key is not { } key)
                    Store.EnsureGenerated(entry.Table);
                else if (view.Find(key) is not null || !inserted.Add(key))
                    throw InMemoryStore.DuplicateKey(entry.Table, key.Key);

                continue;
            }

            // An update or delete affects no row when the row is gone, or has moved on to another version.
            var stored = entry.Key is { } existing ? view.Find(existing) : null;

            if (stored is null || (change.ExpectedVersion is { } version && ((IVersionedEntity)stored).Version != version))
                conflicts.Add(entry.Entity);
        }

        if (conflicts.Count > 0)
            throw new ConcurrencyException(conflicts);
    }

    /// <summary>
    /// The row an update writes: the whole entity for an explicit update, or the stored row with only the fields the
    /// application changed for a tracked entity, as a change-tracking provider writes only the changed columns.
    /// </summary>
    private object UpdatedRow(object stored, TrackedEntry entry)
    {
        if (!entry.Partial || entry.Original is null)
            return Cloner.Clone(entry.Entity);

        var row = Cloner.Clone(stored);
        RowComparer.CopyChanges(entry.Original, Cloner.Clone(entry.Entity), row);
        return row;
    }
}
