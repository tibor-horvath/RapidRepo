using RapidRepo.Concurrency;
using RapidRepo.Entities;
using RapidRepo.Entities.Interfaces;
using RapidRepo.Repositories;
using RapidRepo.Tenancy;
using RapidRepo.Testing.Internal;
using RapidRepo.UnitOfWork;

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
    private readonly List<TenantExpectation> _tenantExpectations = [];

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
        List<object> rows;

        using (Store.Lock.Enter())
            rows = [.. View.Rows(typeof(TEntity)).Where(visible)];

        // Stored rows are never changed in place, so they can be copied after the lock is released.
        return [.. rows.Select(row => (TEntity)Cloner.Clone(row))];
    }

    /// <summary>A copy of the stored row with <paramref name="key"/>, whatever its tenant or deletion state.</summary>
    internal object? FindStored(RowKey key)
    {
        object? row;

        using (Store.Lock.Enter())
            row = View.Find(key);

        return row is null ? null : Cloner.Clone(row);
    }

    /// <summary>
    /// Records the tenant a commit's tenant rules saw on a stored row, so the write checks, under the lock, that the
    /// row still belongs to it.
    /// </summary>
    internal void ExpectTenant(RowKey key, object? tenant, object entity) =>
        _tenantExpectations.Add(new TenantExpectation(key, tenant, entity));

    /// <summary>Forgets the tenants recorded for an earlier commit, before a commit's tenant rules run.</summary>
    internal void ClearTenantExpectations() => _tenantExpectations.Clear();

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
        using (await Store.Lock.EnterAsync(cancellationToken).ConfigureAwait(false))
            Write(changes);

        Tracker.AcceptChanges();
    }

    /// <summary>
    /// Runs a bulk update against the stored rows at once, in the open transaction, if any. Tracked entities are left
    /// as they are, as in a database.
    /// </summary>
    internal int ExecuteUpdate<TEntity>(BulkUpdatePlan<TEntity> plan)
        where TEntity : class
    {
        var (matches, set) = PrepareUpdate(plan);

        using (Store.Lock.Enter())
            return Update(matches, set);
    }

    internal async Task<int> ExecuteUpdateAsync<TEntity>(BulkUpdatePlan<TEntity> plan, CancellationToken cancellationToken)
        where TEntity : class
    {
        var (matches, set) = PrepareUpdate(plan);

        using (await Store.Lock.EnterAsync(cancellationToken).ConfigureAwait(false))
            return Update(matches, set);
    }

    /// <summary>
    /// Runs a bulk delete against the stored rows at once, in the open transaction, if any. Tracked entities are left
    /// as they are, as in a database.
    /// </summary>
    internal int ExecuteDelete<TEntity>(BulkDeletePlan<TEntity> plan)
        where TEntity : class
    {
        var matches = PrepareDelete(plan);

        using (Store.Lock.Enter())
            return Delete(matches);
    }

    internal async Task<int> ExecuteDeleteAsync<TEntity>(BulkDeletePlan<TEntity> plan, CancellationToken cancellationToken)
        where TEntity : class
    {
        var matches = PrepareDelete(plan);

        using (await Store.Lock.EnterAsync(cancellationToken).ConfigureAwait(false))
            return Delete(matches);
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

        using (await Store.Lock.EnterAsync(cancellationToken).ConfigureAwait(false))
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
    /// Checks every change against the rows this session sees and prepares every row to write, then writes them all:
    /// a failed check, or a key or copy that can't be made, writes nothing. Called under the store's lock.
    /// </summary>
    private void Write(IReadOnlyList<InMemoryStagedChange> changes)
    {
        var view = View;
        CheckConflicts(view, changes);
        CheckTenants(view);

        List<(RowKey Key, object? Row)> writes =
        [
            .. Store.PrepareInserts(
                view,
                [.. changes.Where(c => c.State == UnitOfWork.StagedChangeState.Added).Select(c => (c.Entry.Table, c.Entry.Entity))])
                .Select(insert => (insert.Key, (object?)insert.Row)),
        ];

        foreach (var change in changes)
        {
            if (change.State == UnitOfWork.StagedChangeState.Modified)
                writes.Add((change.Entry.Key!.Value, UpdatedRow(view.Find(change.Entry.Key!.Value)!, change.Entry)));
            else if (change.State == UnitOfWork.StagedChangeState.Deleted)
                writes.Add((change.Entry.Key!.Value, null));
        }

        foreach (var expectation in _tenantExpectations)
            Transaction?.ExpectTenant(expectation.Key, expectation.Tenant, expectation.Entity);

        _tenantExpectations.Clear();

        foreach (var (key, row) in writes)
        {
            if (row is null)
                view.Remove(key);
            else
                view.Put(key, row);
        }
    }

    /// <exception cref="ConcurrencyException">
    /// An updated or removed row doesn't exist, or a versioned one no longer has the version the entity was read at.
    /// </exception>
    private static void CheckConflicts(IRowSet view, IReadOnlyList<InMemoryStagedChange> changes)
    {
        var conflicts = new List<object>();

        foreach (var change in changes)
        {
            if (change.State == UnitOfWork.StagedChangeState.Added)
                continue;

            // An update or delete affects no row when the row is gone, or has moved on to another version.
            var entry = change.Entry;
            var stored = entry.Key is { } existing ? view.Find(existing) : null;

            if (stored is null || (change.ExpectedVersion is { } version && ((IVersionedEntity)stored).Version != version))
                conflicts.Add(entry.Entity);
        }

        if (conflicts.Count > 0)
            throw new ConcurrencyException(conflicts);
    }

    /// <summary>
    /// Checks that every row whose tenant the commit's tenant rules checked still belongs to that tenant: another unit
    /// of work may have written it between the check and this write.
    /// </summary>
    /// <exception cref="ConcurrencyException">A row now belongs to another tenant.</exception>
    private void CheckTenants(IRowSet view)
    {
        var conflicts = _tenantExpectations
            .Where(e => view.Find(e.Key) is { } row && !Equals(TenantTraits.GetTenantId(row), e.Tenant))
            .Select(e => e.Entity)
            .ToList();

        if (conflicts.Count > 0)
            throw new ConcurrencyException(conflicts);
    }

    private (Func<TEntity, bool> Matches, Action<TEntity, TEntity> Set) PrepareUpdate<TEntity>(BulkUpdatePlan<TEntity> plan)
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull(plan);

        Rules.CheckBulkWrite(plan);
        return (BulkWrites.Predicate(plan), BulkWrites.Setters(plan));
    }

    private Func<TEntity, bool> PrepareDelete<TEntity>(BulkDeletePlan<TEntity> plan)
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull(plan);

        Rules.CheckBulkWrite(plan);
        return BulkWrites.Predicate(plan);
    }

    /// <summary>
    /// Replaces each matching row with an updated copy: stored rows are never changed in place. Every copy is made
    /// before any is written, so a value that fails to compute writes nothing, as one statement would.
    /// </summary>
    private int Update<TEntity>(Func<TEntity, bool> matches, Action<TEntity, TEntity> set)
        where TEntity : class
    {
        var view = View;
        var writes = new List<(RowKey Key, TEntity Row)>();

        foreach (var row in Matching(view, matches))
        {
            var updated = (TEntity)Store.CloneRow(row);
            set(row, updated);
            writes.Add((KeyOf(row), updated));
        }

        foreach (var (key, row) in writes)
            view.Put(key, row);

        return writes.Count;
    }

    private int Delete<TEntity>(Func<TEntity, bool> matches)
        where TEntity : class
    {
        var view = View;
        var rows = Matching(view, matches);

        foreach (var row in rows)
            view.Remove(KeyOf(row));

        return rows.Count;
    }

    private static List<TEntity> Matching<TEntity>(IRowSet view, Func<TEntity, bool> matches)
        where TEntity : class =>
        [.. view.Rows(typeof(TEntity)).Cast<TEntity>().Where(matches)];

    private static RowKey KeyOf<TEntity>(TEntity row)
        where TEntity : class =>
        new(typeof(TEntity), EntityKeys.Get(row)!);

    /// <summary>
    /// The row an update writes: the whole entity for an explicit update, or the stored row with only the fields the
    /// application changed for a tracked entity, as a change-tracking provider writes only the changed columns.
    /// </summary>
    private object UpdatedRow(object stored, TrackedEntry entry)
    {
        if (!entry.Partial || entry.Original is null)
            return Store.CloneRow(entry.Entity);

        var row = Store.CloneRow(stored);
        RowComparer.CopyChanges(entry.Original, Store.CloneRow(entry.Entity), row);
        return row;
    }

    /// <summary>A tenant a commit's tenant rules saw on a stored row.</summary>
    /// <param name="Key">The row.</param>
    /// <param name="Tenant">Its tenant when checked.</param>
    /// <param name="Entity">The entity the commit writes, for the conflict.</param>
    internal sealed record TenantExpectation(RowKey Key, object? Tenant, object Entity);
}
