using RapidRepo.Auditing;
using RapidRepo.Concurrency;
using RapidRepo.Entities;
using RapidRepo.Entities.Interfaces;
using RapidRepo.Internal;
using RapidRepo.Repositories;
using RapidRepo.Repositories.Interfaces;
using RapidRepo.Tenancy;
using System.Data;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;

namespace RapidRepo.UnitOfWork;

/// <summary>
/// The provider-neutral base of a unit of work: commit entry points, the commit sequence (tenant rules, audit
/// stamping, optimistic concurrency), and the repository accessors that <c>[GenerateUnitOfWork]</c> emits code
/// against.
/// </summary>
/// <remarks>
/// Providers derive from this class, for example <c>EfUnitOfWork&lt;TUserKey&gt;</c> in
/// RapidRepo.EntityFrameworkCore. A provider supplies its staged changes as <see cref="StagedChange"/>s and
/// persists them; the order of the steps in between lives here (see <see cref="CommitCore"/>).
/// </remarks>
/// <typeparam name="TUserKey">The type of the user key recorded in audit fields.</typeparam>
public abstract class UnitOfWorkBase<TUserKey> : IUnitOfWork<TUserKey>
    where TUserKey : struct
{
    private readonly UnitOfWorkDependencies<TUserKey> _dependencies;
    private readonly AuditUserResolver<TUserKey> _auditUser;
    private readonly BulkWritePlanner<TUserKey> _bulkWrites;

    /// <summary>
    /// Initializes a new instance of the <see cref="UnitOfWorkBase{TUserKey}"/> class.
    /// </summary>
    /// <param name="dependencies">
    /// The default audit user, the clock, the current-user provider and the services the unit of work resolves
    /// custom repositories and tenant providers from. <c>AddRapidRepo</c> registers them, so a unit of work takes
    /// them as a constructor parameter.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="dependencies"/> is <see langword="null"/>.</exception>
    protected UnitOfWorkBase(UnitOfWorkDependencies<TUserKey> dependencies)
    {
        ArgumentNullException.ThrowIfNull(dependencies);

        _dependencies = dependencies;
        _auditUser = new AuditUserResolver<TUserKey>(dependencies);

        // Strict mode is checked where a user field is stamped, so a commit that stamps none never needs a user.
        // Through the virtual RequireCurrentUser, so a derived unit of work's override applies.
        Auditor = new AuditStamper<TUserKey>(
            dependencies.DefaultUserKey,
            dependencies.TimeProvider,
            onMissingUser: () => RequireCurrentUser ? _auditUser.MissingUserException() : null);

        _bulkWrites = new BulkWritePlanner<TUserKey>(Auditor, CreateTenantGuard);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="UnitOfWorkBase{TUserKey}"/> class.
    /// </summary>
    /// <param name="defaultUserKey">The user recorded in audit fields when a commit names none.</param>
    /// <param name="serviceProvider">
    /// The service provider that <see cref="ResolveRepository{TRepo}"/> resolves custom repositories from, or
    /// <see langword="null"/> when none are needed. An <see cref="ICurrentUserProvider{TUserKey}"/> and
    /// <see cref="CurrentUserOptions"/> registered in it are used too.
    /// </param>
    /// <param name="timeProvider">The clock for audit timestamps, or <see langword="null"/> for <see cref="TimeProvider.System"/>.</param>
    // Wins over the dependencies constructor when both apply, as for base(default), which kept choosing this one.
    [OverloadResolutionPriority(1)]
    [Obsolete(ObsoleteConstructorMessage)]
    protected UnitOfWorkBase(TUserKey defaultUserKey, IServiceProvider? serviceProvider = null, TimeProvider? timeProvider = null)
        : this(UnitOfWorkArguments.ToDependencies(defaultUserKey, serviceProvider, timeProvider, currentUserProvider: null))
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="UnitOfWorkBase{TUserKey}"/> class with a provider for the
    /// current user.
    /// </summary>
    /// <param name="defaultUserKey">The user recorded in audit fields when neither the commit nor the current-user provider names one.</param>
    /// <param name="serviceProvider">
    /// The service provider that <see cref="ResolveRepository{TRepo}"/> resolves custom repositories from, or
    /// <see langword="null"/> when none are needed. <see cref="CurrentUserOptions"/> registered in it are used too.
    /// </param>
    /// <param name="timeProvider">The clock for audit timestamps, or <see langword="null"/> for <see cref="TimeProvider.System"/>.</param>
    /// <param name="currentUserProvider">
    /// Supplies the audit user when a commit names none, or <see langword="null"/> to resolve one from
    /// <paramref name="serviceProvider"/>, if any.
    /// </param>
    [Obsolete(ObsoleteConstructorMessage)]
    protected UnitOfWorkBase(
        TUserKey defaultUserKey,
        IServiceProvider? serviceProvider,
        TimeProvider? timeProvider,
        ICurrentUserProvider<TUserKey>? currentUserProvider)
        : this(UnitOfWorkArguments.ToDependencies(defaultUserKey, serviceProvider, timeProvider, currentUserProvider))
    {
    }

    /// <summary>
    /// Gets the audit stamper the provider applies to each changed entity at commit time.
    /// </summary>
    protected AuditStamper<TUserKey> Auditor { get; }

    /// <summary>
    /// Gets the provider asked for the audit user when a commit names none, or <see langword="null"/> when there
    /// is none: <see cref="UnitOfWorkDependencies{TUserKey}.CurrentUserProvider"/>.
    /// </summary>
    protected ICurrentUserProvider<TUserKey>? CurrentUserProvider => _auditUser.CurrentUserProvider;

    /// <summary>
    /// Gets a value indicating whether a commit without a user throws instead of stamping the default user key into
    /// a user field (<c>CreatedBy</c>, <c>ModifiedBy</c>, <c>DeletedBy</c>). A commit that stamps no user field,
    /// for example one that changes only entities without user audit fields, does not need a user. By default it
    /// comes from <see cref="UnitOfWorkDependencies{TUserKey}.CurrentUserOptions"/>.
    /// </summary>
    protected virtual bool RequireCurrentUser => _auditUser.RequireCurrentUser;

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    /// <see cref="RequireCurrentUser"/> is set, a user field is to be stamped, and neither <paramref name="userId"/>
    /// nor the current-user provider supplies a user. Nothing is persisted.
    /// </exception>
    public void Commit(TUserKey? userId = null) => CommitCore(_auditUser.Resolve(userId));

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    /// <see cref="RequireCurrentUser"/> is set, a user field is to be stamped, and neither <paramref name="userId"/>
    /// nor the current-user provider supplies a user. Nothing is persisted.
    /// </exception>
    public Task CommitAsync(TUserKey? userId = null, CancellationToken cancellationToken = default) =>
        CommitCoreAsync(_auditUser.Resolve(userId), cancellationToken);

    /// <inheritdoc />
    public Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        IsolationLevel? isolationLevel = null,
        CancellationToken cancellationToken = default) =>
        ExecuteInTransactionAsync(TransactionOperations.WithoutResult(operation), isolationLevel, cancellationToken);

    /// <inheritdoc />
    public Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        IsolationLevel? isolationLevel = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);
        return ExecuteInTransactionCoreAsync(operation, isolationLevel, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IUnitOfWorkTransaction> BeginTransactionAsync(
        IsolationLevel? isolationLevel = null,
        CancellationToken cancellationToken = default) =>
        BeginTransactionCoreAsync(isolationLevel, cancellationToken);

    /// <inheritdoc />
    public Task<int> ExecuteUpdateAsync<TEntity>(
        Expression<Func<TEntity, bool>> condition,
        Action<UpdateSetters<TEntity>> setters,
        TUserKey? userId = null,
        CancellationToken cancellationToken = default)
        where TEntity : class =>
        ExecuteBulkUpdateCoreAsync(PlanUpdate(condition, setters, userId), cancellationToken);

    /// <inheritdoc />
    public int ExecuteUpdate<TEntity>(
        Expression<Func<TEntity, bool>> condition,
        Action<UpdateSetters<TEntity>> setters,
        TUserKey? userId = null)
        where TEntity : class =>
        ExecuteBulkUpdateCore(PlanUpdate(condition, setters, userId));

    /// <inheritdoc />
    public Task<int> ExecuteDeleteAsync<TEntity>(
        Expression<Func<TEntity, bool>> condition,
        TUserKey? userId = null,
        CancellationToken cancellationToken = default)
        where TEntity : class =>
        ExecuteBulkWriteAsync(PlanDelete(condition, userId), cancellationToken);

    /// <inheritdoc />
    public int ExecuteDelete<TEntity>(Expression<Func<TEntity, bool>> condition, TUserKey? userId = null)
        where TEntity : class =>
        ExecuteBulkWrite(PlanDelete(condition, userId));

    /// <inheritdoc />
    public Task<int> ExecuteHardDeleteAsync<TEntity>(
        Expression<Func<TEntity, bool>> condition,
        bool includeDeleted = false,
        CancellationToken cancellationToken = default)
        where TEntity : class =>
        ExecuteBulkDeleteCoreAsync(PlanHardDelete(condition, includeDeleted), cancellationToken);

    /// <inheritdoc />
    public int ExecuteHardDelete<TEntity>(Expression<Func<TEntity, bool>> condition, bool includeDeleted = false)
        where TEntity : class =>
        ExecuteBulkDeleteCore(PlanHardDelete(condition, includeDeleted));

    /// <inheritdoc />
    public Task<int> ExecuteRestoreAsync<TEntity>(
        Expression<Func<TEntity, bool>> condition,
        TUserKey? userId = null,
        CancellationToken cancellationToken = default)
        where TEntity : class =>
        ExecuteBulkUpdateCoreAsync(PlanRestore(condition, userId), cancellationToken);

    /// <inheritdoc />
    public int ExecuteRestore<TEntity>(Expression<Func<TEntity, bool>> condition, TUserKey? userId = null)
        where TEntity : class =>
        ExecuteBulkUpdateCore(PlanRestore(condition, userId));

    /// <summary>
    /// Runs a set-based update in one statement and returns the number of rows it changed. <paramref name="plan"/>
    /// already holds every rule (see <see cref="BulkWritePlan{TEntity}"/>); the provider only translates it, joining
    /// its open transaction, if any.
    /// </summary>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    /// <param name="plan">The update.</param>
    /// <returns>The number of rows updated.</returns>
    /// <exception cref="NotSupportedException">Always, unless overridden.</exception>
    protected virtual int ExecuteBulkUpdateCore<TEntity>(BulkUpdatePlan<TEntity> plan)
        where TEntity : class =>
        throw BulkWriteErrors.NotSupported(GetType());

    /// <summary>
    /// Asynchronously runs a set-based update (see <see cref="ExecuteBulkUpdateCore{TEntity}"/>). By default it runs
    /// <see cref="ExecuteBulkUpdateCore{TEntity}"/>.
    /// </summary>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    /// <param name="plan">The update.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The number of rows updated.</returns>
    protected virtual Task<int> ExecuteBulkUpdateCoreAsync<TEntity>(BulkUpdatePlan<TEntity> plan, CancellationToken cancellationToken)
        where TEntity : class =>
        Task.FromResult(ExecuteBulkUpdateCore(plan));

    /// <summary>
    /// Runs a set-based physical delete in one statement and returns the number of rows it removed.
    /// <paramref name="plan"/> already holds every rule (see <see cref="BulkWritePlan{TEntity}"/>); the provider only
    /// translates it, joining its open transaction, if any.
    /// </summary>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    /// <param name="plan">The delete.</param>
    /// <returns>The number of rows removed.</returns>
    /// <exception cref="NotSupportedException">Always, unless overridden.</exception>
    protected virtual int ExecuteBulkDeleteCore<TEntity>(BulkDeletePlan<TEntity> plan)
        where TEntity : class =>
        throw BulkWriteErrors.NotSupported(GetType());

    /// <summary>
    /// Asynchronously runs a set-based physical delete (see <see cref="ExecuteBulkDeleteCore{TEntity}"/>). By default
    /// it runs <see cref="ExecuteBulkDeleteCore{TEntity}"/>.
    /// </summary>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    /// <param name="plan">The delete.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The number of rows removed.</returns>
    protected virtual Task<int> ExecuteBulkDeleteCoreAsync<TEntity>(BulkDeletePlan<TEntity> plan, CancellationToken cancellationToken)
        where TEntity : class =>
        Task.FromResult(ExecuteBulkDeleteCore(plan));

    private BulkUpdatePlan<TEntity> PlanUpdate<TEntity>(
        Expression<Func<TEntity, bool>> condition,
        Action<UpdateSetters<TEntity>> setters,
        TUserKey? userId)
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull(condition);
        ArgumentNullException.ThrowIfNull(setters);

        var built = new UpdateSetters<TEntity>();
        setters(built);
        return _bulkWrites.Update(condition, built, _auditUser.Resolve(userId));
    }

    private BulkWritePlan<TEntity> PlanDelete<TEntity>(Expression<Func<TEntity, bool>> condition, TUserKey? userId)
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull(condition);
        return _bulkWrites.Delete(condition, _auditUser.Resolve(userId));
    }

    private BulkDeletePlan<TEntity> PlanHardDelete<TEntity>(Expression<Func<TEntity, bool>> condition, bool includeDeleted)
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull(condition);
        return _bulkWrites.HardDelete(condition, includeDeleted);
    }

    private BulkUpdatePlan<TEntity> PlanRestore<TEntity>(Expression<Func<TEntity, bool>> condition, TUserKey? userId)
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull(condition);
        return _bulkWrites.Restore(condition, _auditUser.Resolve(userId));
    }

    private int ExecuteBulkWrite<TEntity>(BulkWritePlan<TEntity> plan)
        where TEntity : class =>
        plan is BulkUpdatePlan<TEntity> update ? ExecuteBulkUpdateCore(update) : ExecuteBulkDeleteCore((BulkDeletePlan<TEntity>)plan);

    private Task<int> ExecuteBulkWriteAsync<TEntity>(BulkWritePlan<TEntity> plan, CancellationToken cancellationToken)
        where TEntity : class =>
        plan is BulkUpdatePlan<TEntity> update
            ? ExecuteBulkUpdateCoreAsync(update, cancellationToken)
            : ExecuteBulkDeleteCoreAsync((BulkDeletePlan<TEntity>)plan, cancellationToken);

    /// <summary>
    /// Creates the guard that applies the tenant rules to one commit. A provider calls it at most once per commit,
    /// and only when the commit stages tenant entities, then runs every staged tenant entity through it before
    /// writing anything.
    /// </summary>
    /// <remarks>
    /// The current tenant is resolved lazily, per tenant key type: from the innermost
    /// <see cref="ITenantScope{TTenantKey}.Override"/>, otherwise from <see cref="GetCurrentTenantId"/>. Inside a
    /// host scope the guard skips the tenant rules.
    /// </remarks>
    /// <returns>The guard.</returns>
    protected TenantCommitGuard CreateTenantGuard() =>
        new(AmbientTenant.IsHostScope, keyType =>
            AmbientTenant.ResolveCurrentTenant(keyType, () => GetCurrentTenantId(keyType), GetTenantSourceName(keyType)));

    /// <summary>
    /// Gets the current tenant for <paramref name="tenantKeyType"/>, when no tenant override is open. By default it
    /// asks the <see cref="ICurrentTenantProvider{TTenantKey}"/> registered in
    /// <see cref="UnitOfWorkDependencies{TUserKey}.Services"/>. Providers override it to use their own source, for
    /// example the EF Core context, together with <see cref="GetTenantSourceName"/>.
    /// </summary>
    /// <remarks>
    /// Return the source's answer as it is: the caller applies the overrides and normalizes it.
    /// </remarks>
    /// <param name="tenantKeyType">The tenant key type of the entities being committed.</param>
    /// <returns>
    /// The current tenant, boxed, or <see langword="null"/> (or a default value) when there is none.
    /// </returns>
    protected virtual object? GetCurrentTenantId(Type tenantKeyType)
    {
        ArgumentNullException.ThrowIfNull(tenantKeyType);
        return _dependencies.GetCurrentTenantId(tenantKeyType);
    }

    /// <summary>
    /// Names the source <see cref="GetCurrentTenantId"/> reads, for the error raised when it returns an empty string.
    /// Override it together with <see cref="GetCurrentTenantId"/>.
    /// </summary>
    /// <remarks>
    /// It is called whether or not a tenant override applies, so it must not read the tenant itself: asking the
    /// provider here would run it inside overrides, where it may have nothing to answer.
    /// </remarks>
    /// <param name="tenantKeyType">The tenant key type of the entities being committed.</param>
    /// <returns>The name of the tenant source.</returns>
    protected virtual string GetTenantSourceName(Type tenantKeyType) =>
        ServiceProviderTenantSource.SourceName(tenantKeyType);

    /// <summary>
    /// Gets a generic repository for <typeparamref name="TEntity"/> that shares this unit of work's changes.
    /// </summary>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    /// <typeparam name="TKey">The type of the entity's identifier.</typeparam>
    /// <returns>The repository.</returns>
    protected IRepository<TEntity, TKey> GetRepository<TEntity, TKey>()
        where TEntity : BaseEntity<TKey>
        where TKey : notnull
        => CreateRepository<TEntity, TKey>();

    /// <summary>
    /// Resolves a custom repository from <see cref="UnitOfWorkDependencies{TUserKey}.Services"/>.
    /// </summary>
    /// <typeparam name="TRepo">The repository type, usually a custom repository interface.</typeparam>
    /// <returns>The repository.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the unit of work has no services, or <typeparamref name="TRepo"/> is not registered.
    /// </exception>
    protected TRepo ResolveRepository<TRepo>() where TRepo : class
    {
        if (_dependencies.Services is not { } services)
        {
            throw new InvalidOperationException(
                $"ResolveRepository<{typeof(TRepo).Name}>() requires an IServiceProvider. Pass the " +
                $"{nameof(UnitOfWorkDependencies<TUserKey>)}<{typeof(TUserKey).Name}> registered by AddRapidRepo to the " +
                "unit of work constructor, or create them with the container's IServiceProvider.");
        }

        return (TRepo?)services.GetService(typeof(TRepo))
            ?? throw new InvalidOperationException(
                $"No service of type '{typeof(TRepo).Name}' is registered.");
    }

    /// <summary>
    /// Creates the provider's generic repository for <typeparamref name="TEntity"/>, bound to this unit of work.
    /// </summary>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    /// <typeparam name="TKey">The type of the entity's identifier.</typeparam>
    /// <returns>The repository.</returns>
    protected abstract IRepository<TEntity, TKey> CreateRepository<TEntity, TKey>()
        where TEntity : BaseEntity<TKey>
        where TKey : notnull;

    /// <summary>
    /// Applies the commit rules to every staged change and persists them.
    /// </summary>
    /// <remarks>
    /// <para>The commit sequence every provider shares, in this order:</para>
    /// <list type="number">
    /// <item><see cref="EnforceTenantRules"/>: the tenant rules, before anything is stamped or written.</item>
    /// <item><see cref="GetStagedChanges"/>: the changes to commit.</item>
    /// <item>Audit fields, with one timestamp for the whole commit (see <see cref="Auditor"/>).</item>
    /// <item>
    /// Versions: each modified <see cref="Entities.Interfaces.IVersionedEntity"/> is incremented, and
    /// <see cref="StagedChange.ExpectVersion"/> is called for every modified or deleted one.
    /// </item>
    /// <item><see cref="PersistStagedChanges"/>.</item>
    /// <item>
    /// On any failure: the versions are restored, and <see cref="TranslateCommitFailure"/> may replace the
    /// exception, for example with a <see cref="Concurrency.ConcurrencyException"/>.
    /// </item>
    /// </list>
    /// <para>
    /// A provider implements the hooks rather than this method. A unit of work that overrides it, as every one did
    /// before the sequence moved here, takes over the whole commit.
    /// </para>
    /// </remarks>
    /// <param name="userId">
    /// The user making the changes, already resolved from the commit's argument and the current-user provider, or
    /// <see langword="null"/> for the default user.
    /// </param>
    protected virtual void CommitCore(TUserKey? userId) =>
        // Synchronous all the way down: async: false makes the task complete before it is returned.
        RunCommitSequenceAsync(userId, async: false, CancellationToken.None).GetAwaiter().GetResult();

    /// <summary>
    /// Asynchronously applies the commit rules to every staged change and persists them, in the order described on
    /// <see cref="CommitCore"/>.
    /// </summary>
    /// <param name="userId">
    /// The user making the changes, already resolved from the commit's argument and the current-user provider, or
    /// <see langword="null"/> for the default user.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    protected virtual Task CommitCoreAsync(TUserKey? userId, CancellationToken cancellationToken) =>
        RunCommitSequenceAsync(userId, async: true, cancellationToken);

    /// <summary>
    /// Applies the tenant rules to the staged changes before anything is stamped or written: stamps the tenant of
    /// added tenant entities, and refuses writes to, or references to, another tenant's rows. Called first by the
    /// commit sequence (see <see cref="CommitCore"/>); a provider builds it on <see cref="CreateTenantGuard"/>.
    /// </summary>
    /// <remarks>
    /// The rules for updates and deletes need the tenant stored in each row, which only the provider can read. So by
    /// default this refuses any staged tenant entity rather than write one unchecked.
    /// </remarks>
    /// <exception cref="NotSupportedException">A tenant entity is staged and the provider does not override this method.</exception>
    protected virtual void EnforceTenantRules()
    {
        foreach (var change in GetStagedChanges())
        {
            if (TenantTraits.IsTenantEntity(change.Entity.GetType()))
            {
                throw new NotSupportedException(
                    $"'{change.Entity.GetType().Name}' is a tenant entity, but '{GetType().Name}' does not enforce " +
                    $"the tenant rules. The provider must override {nameof(EnforceTenantRules)} and " +
                    $"{nameof(EnforceTenantRulesAsync)} to support multi-tenancy.");
            }
        }
    }

    /// <summary>
    /// Asynchronously applies the tenant rules (see <see cref="EnforceTenantRules"/>). By default it runs
    /// <see cref="EnforceTenantRules"/>.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    protected virtual Task EnforceTenantRulesAsync(CancellationToken cancellationToken)
    {
        EnforceTenantRules();
        return Task.CompletedTask;
    }

    /// <summary>
    /// Gets the changes the next commit writes: every entity to insert, update or remove.
    /// </summary>
    /// <remarks>Called after <see cref="EnforceTenantRules"/>, so it sees any change that step made.</remarks>
    /// <returns>The staged changes.</returns>
    /// <exception cref="NotSupportedException">Always, unless overridden.</exception>
    protected virtual IReadOnlyList<StagedChange> GetStagedChanges() =>
        throw CommitSequenceNotImplemented(nameof(GetStagedChanges));

    /// <summary>
    /// Writes the staged changes to the store, after the commit sequence stamped them. A version conflict must make
    /// it throw, and nothing of the commit may be persisted when it does.
    /// </summary>
    /// <exception cref="NotSupportedException">Always, unless overridden.</exception>
    protected virtual void PersistStagedChanges() =>
        throw CommitSequenceNotImplemented(nameof(PersistStagedChanges));

    /// <summary>
    /// Asynchronously writes the staged changes to the store (see <see cref="PersistStagedChanges"/>). By default it
    /// runs <see cref="PersistStagedChanges"/>.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    protected virtual Task PersistStagedChangesAsync(CancellationToken cancellationToken)
    {
        PersistStagedChanges();
        return Task.CompletedTask;
    }

    /// <summary>
    /// Gets the exception to throw in place of one a commit failed with, for example a
    /// <see cref="Concurrency.ConcurrencyException"/> for the provider's own conflict error, or
    /// <see langword="null"/> to rethrow it. By the time it is called, the versions are already restored.
    /// </summary>
    /// <param name="exception">The exception the commit failed with.</param>
    /// <returns>The replacement, or <see langword="null"/>.</returns>
    protected virtual Exception? TranslateCommitFailure(Exception exception) => null;

    /// <summary>
    /// The commit sequence of <see cref="CommitCore"/> and <see cref="CommitCoreAsync"/>. With
    /// <paramref name="async"/> off it calls only the synchronous hooks, so the task it returns has completed.
    /// </summary>
    private async Task RunCommitSequenceAsync(TUserKey? userId, bool async, CancellationToken cancellationToken)
    {
        var expected = new List<(StagedChange Change, long Version)>();

        try
        {
            if (async)
                await EnforceTenantRulesAsync(cancellationToken);
            else
                EnforceTenantRules();

            Stamp(GetStagedChanges(), userId, expected);

            if (async)
                await PersistStagedChangesAsync(cancellationToken);
            else
                PersistStagedChanges();
        }
        catch (Exception exception)
        {
            if (OnCommitFailed(exception, expected) is { } replacement)
                throw replacement;

            throw;
        }
    }

    /// <summary>
    /// Stamps audit fields on every change with one timestamp, then sets up the version check of every versioned
    /// one, recording each expected version so a failed commit can undo it.
    /// </summary>
    private void Stamp(IReadOnlyList<StagedChange> changes, TUserKey? userId, List<(StagedChange Change, long Version)> expected)
    {
        var utcNow = Auditor.UtcNow;

        foreach (var change in changes)
        {
            if (change.GetAuditKind() is { } kind)
                Auditor.Stamp(change.Entity, kind, userId, utcNow);
        }

        foreach (var change in changes)
        {
            if (change.Entity is not IVersionedEntity versioned)
                continue;

            switch (change.State)
            {
                case StagedChangeState.Modified:
                    // Recorded before the store check is set up, so a failure there still restores the version.
                    expected.Add((change, VersionStamper.Stamp(versioned)));
                    change.ExpectVersion(expected[^1].Version);
                    break;

                case StagedChangeState.Deleted:
                    expected.Add((change, versioned.Version));
                    change.ExpectVersion(versioned.Version);
                    break;
            }
        }
    }

    /// <summary>
    /// Restores every version stamped by the failed commit, so the entities carry the version they were read at and
    /// a retried commit checks against it again, and returns the exception to throw instead, if any.
    /// </summary>
    /// <remarks>
    /// Undone in reverse order: a provider that stages an entity more than once stamps it more than once, and only
    /// the first expected version is the one it was read at.
    /// </remarks>
    private Exception? OnCommitFailed(Exception exception, List<(StagedChange Change, long Version)> expected)
    {
        for (var i = expected.Count - 1; i >= 0; i--)
        {
            var (change, version) = expected[i];
            VersionStamper.Revert((IVersionedEntity)change.Entity, version);
            change.RevertExpectedVersion();
        }

        return TranslateCommitFailure(exception);
    }

    private const string ObsoleteConstructorMessage =
        "Pass a UnitOfWorkDependencies<TUserKey> instead: AddRapidRepo registers one, so the unit of work can take it " +
        "as a constructor parameter. This constructor is removed in 11.0.";

    private NotSupportedException CommitSequenceNotImplemented(string hook) => new(
        $"'{GetType().Name}' implements neither {nameof(CommitCore)} nor {hook}. A provider's unit of work " +
        $"overrides {nameof(GetStagedChanges)} and {nameof(PersistStagedChanges)} (and their async variants where " +
        $"it has them), or {nameof(CommitCore)} and {nameof(CommitCoreAsync)} to take over the whole commit.");

    /// <summary>
    /// Opens a transaction, or returns <see cref="JoinedTransaction.Instance"/> when one is already open. Override it
    /// to support transactions; both <c>BeginTransactionAsync</c> and <c>ExecuteInTransactionAsync</c> build on it.
    /// </summary>
    /// <param name="isolationLevel">The isolation level, or <see langword="null"/> for the database's default.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The transaction.</returns>
    /// <exception cref="NotSupportedException">Always, unless overridden.</exception>
    protected virtual Task<IUnitOfWorkTransaction> BeginTransactionCoreAsync(
        IsolationLevel? isolationLevel,
        CancellationToken cancellationToken) =>
        throw TransactionErrors.NotSupported(GetType());

    /// <summary>
    /// Runs <paramref name="operation"/> in a transaction from <see cref="BeginTransactionCoreAsync"/>. Override it
    /// to add what the provider needs around the transaction, such as retries on transient failures.
    /// </summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="operation">The work to run in the transaction.</param>
    /// <param name="isolationLevel">The isolation level, or <see langword="null"/> for the database's default.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The result of <paramref name="operation"/>.</returns>
    protected virtual async Task<TResult> ExecuteInTransactionCoreAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        IsolationLevel? isolationLevel,
        CancellationToken cancellationToken)
    {
        await using var transaction = await BeginTransactionCoreAsync(isolationLevel, cancellationToken);
        return await RunInTransactionAsync(transaction, operation, cancellationToken);
    }

    /// <summary>
    /// Runs <paramref name="operation"/> and commits <paramref name="transaction"/> when it completes. When it
    /// throws, the transaction is left uncommitted, so disposing it rolls it back.
    /// </summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="transaction">The open transaction. The caller disposes it.</param>
    /// <param name="operation">The work to run in the transaction.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The result of <paramref name="operation"/>.</returns>
    protected static async Task<TResult> RunInTransactionAsync<TResult>(
        IUnitOfWorkTransaction transaction,
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        ArgumentNullException.ThrowIfNull(operation);

        var result = await operation(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}
