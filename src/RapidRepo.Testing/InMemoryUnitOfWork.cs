using RapidRepo.Auditing;
using RapidRepo.Internal;
using RapidRepo.Repositories.Interfaces;
using RapidRepo.Tenancy;
using RapidRepo.Testing.Internal;
using RapidRepo.UnitOfWork;
using System.Data;

namespace RapidRepo.Testing;

/// <summary>
/// A unit of work over an <see cref="InMemoryStore"/>, for unit tests. It applies the same commit rules as every
/// provider (audit stamping, soft delete, optimistic concurrency, tenant rules) through
/// <see cref="UnitOfWorkBase{TUserKey}"/>, and supports transactions.
/// </summary>
/// <remarks>
/// <para>
/// Each unit of work is like one request: it sees what other units of work committed, never what they staged. Use a
/// fresh one to assert what a service committed.
/// </para>
/// <para>
/// Derive from it and add <c>[GenerateUnitOfWork]</c> to get the repository properties of your own unit-of-work
/// interface: <c>[GenerateUnitOfWork] public partial class TestShopUnitOfWork(InMemoryStore store)
/// : InMemoryUnitOfWork&lt;Guid&gt;(store, Guid.Empty), IShopUnitOfWork;</c>
/// </para>
/// </remarks>
/// <example>
/// <code>
/// var store = new InMemoryStore();
/// using var unitOfWork = new InMemoryUnitOfWork&lt;Guid&gt;(store, defaultUserKey: Guid.Empty, timeProvider: clock);
///
/// unitOfWork.Repository&lt;Product, long&gt;().Add(new Product { Name = "Widget" });
/// unitOfWork.Commit(userId);
/// </code>
/// </example>
/// <typeparam name="TUserKey">The type of the user key recorded in audit fields.</typeparam>
public class InMemoryUnitOfWork<TUserKey> : UnitOfWorkBase<TUserKey>, IDisposable
    where TUserKey : struct
{
    /// <summary>
    /// Initializes a new instance of the <see cref="InMemoryUnitOfWork{TUserKey}"/> class.
    /// </summary>
    /// <param name="store">The store the unit of work reads and commits to.</param>
    /// <param name="defaultUserKey">The user recorded in audit fields when neither the commit nor the current-user provider names one.</param>
    /// <param name="serviceProvider">
    /// Resolves custom repositories, and the <see cref="ICurrentUserProvider{TUserKey}"/>,
    /// <see cref="ICurrentTenantProvider{TTenantKey}"/> and <see cref="CurrentUserOptions"/> registered in it, or
    /// <see langword="null"/> for none.
    /// </param>
    /// <param name="timeProvider">The clock for audit timestamps, or <see langword="null"/> for <see cref="TimeProvider.System"/>.</param>
    /// <param name="currentUserProvider">Supplies the audit user when a commit names none, or <see langword="null"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="store"/> is <see langword="null"/>.</exception>
    public InMemoryUnitOfWork(
        InMemoryStore store,
        TUserKey defaultUserKey,
        IServiceProvider? serviceProvider = null,
        TimeProvider? timeProvider = null,
        ICurrentUserProvider<TUserKey>? currentUserProvider = null)
        : base(UnitOfWorkArguments.ToDependencies(defaultUserKey, serviceProvider, timeProvider, currentUserProvider))
    {
        ArgumentNullException.ThrowIfNull(store);
        Session = new InMemorySession(store, timeProvider ?? TimeProvider.System, RequireReadTenant);
    }

    /// <summary>
    /// Gets the state this unit of work shares with its repositories. Pass it to a custom repository derived from
    /// <see cref="InMemoryRepository{TEntity, TKey}"/>.
    /// </summary>
    public InMemorySession Session { get; }

    /// <summary>
    /// Gets a repository for <typeparamref name="TEntity"/> whose writes are staged in this unit of work, without
    /// declaring a unit-of-work class.
    /// </summary>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    /// <typeparam name="TKey">The type of the entity's identifier.</typeparam>
    /// <returns>The repository.</returns>
    public IRepository<TEntity, TKey> Repository<TEntity, TKey>()
        where TEntity : Entities.BaseEntity<TKey>
        where TKey : notnull
        => GetRepository<TEntity, TKey>();

    /// <summary>Rolls back the open transaction, if any.</summary>
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Rolls back the open transaction, if any.</summary>
    /// <param name="disposing">Whether the call comes from <see cref="Dispose()"/>.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing && Session.Transaction is { } transaction)
            Session.RollbackTransaction(transaction);
    }

    /// <inheritdoc />
    protected override IRepository<TEntity, TKey> CreateRepository<TEntity, TKey>() =>
        new InMemoryRepository<TEntity, TKey>(Session);

    /// <inheritdoc />
    protected override void EnforceTenantRules() =>
        new TenantRules(Session).Enforce(Session.Tracker.DetectChanges(), CreateTenantGuard);

    /// <inheritdoc />
    /// <remarks>Detects changes to tracked entities first, so a tracked entity changed in place is committed.</remarks>
    protected override IReadOnlyList<StagedChange> GetStagedChanges() => Session.Tracker.DetectChanges();

    /// <inheritdoc />
    protected override void PersistStagedChanges() => Session.Persist(Session.Tracker.DetectChanges());

    /// <inheritdoc />
    protected override Task PersistStagedChangesAsync(CancellationToken cancellationToken) =>
        Session.PersistAsync(Session.Tracker.DetectChanges(), cancellationToken);

    /// <inheritdoc />
    protected override int ExecuteBulkUpdateCore<TEntity>(BulkUpdatePlan<TEntity> plan)
    {
        new TenantRules(Session).CheckBulkReferences(plan, CreateTenantGuard);
        return Session.ExecuteUpdate(plan);
    }

    /// <inheritdoc />
    protected override Task<int> ExecuteBulkUpdateCoreAsync<TEntity>(BulkUpdatePlan<TEntity> plan, CancellationToken cancellationToken)
    {
        new TenantRules(Session).CheckBulkReferences(plan, CreateTenantGuard);
        return Session.ExecuteUpdateAsync(plan, cancellationToken);
    }

    /// <inheritdoc />
    protected override int ExecuteBulkDeleteCore<TEntity>(BulkDeletePlan<TEntity> plan) => Session.ExecuteDelete(plan);

    /// <inheritdoc />
    protected override Task<int> ExecuteBulkDeleteCoreAsync<TEntity>(BulkDeletePlan<TEntity> plan, CancellationToken cancellationToken) =>
        Session.ExecuteDeleteAsync(plan, cancellationToken);

    /// <summary>
    /// Opens a transaction, or joins the open one (<see cref="JoinedTransaction"/>). The isolation level is ignored:
    /// a transaction sees its own writes and other units of work's commits, and its commit fails when another unit of
    /// work changed a row it wrote.
    /// </summary>
    /// <inheritdoc />
    protected override Task<IUnitOfWorkTransaction> BeginTransactionCoreAsync(
        IsolationLevel? isolationLevel,
        CancellationToken cancellationToken)
    {
        if (Session.Transaction is not null)
            return Task.FromResult<IUnitOfWorkTransaction>(JoinedTransaction.Instance);

        return Task.FromResult<IUnitOfWorkTransaction>(new InMemoryTransaction(Session, Session.BeginTransaction()));
    }

    /// <summary>The current tenant for a read of a tenant entity, from a tenant override or this unit of work's source.</summary>
    /// <exception cref="TenantViolationException">There is no current tenant.</exception>
    private object RequireReadTenant(Type entityType)
    {
        var keyType = TenantTraits.GetTenantKeyType(entityType)!;

        return AmbientTenant.ResolveCurrentTenant(keyType, () => GetCurrentTenantId(keyType), GetTenantSourceName(keyType))
            ?? throw TenantViolationException.MissingTenant(entityType, "read");
    }
}
