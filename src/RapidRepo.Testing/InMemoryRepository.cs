using RapidRepo.Auditing;
using RapidRepo.Entities;
using RapidRepo.Internal;
using RapidRepo.Repositories;
using RapidRepo.Repositories.Interfaces;
using RapidRepo.Testing.Internal;
using System.Linq.Expressions;

namespace RapidRepo.Testing;

/// <summary>
/// The repository of the in-memory provider. Derive from it for a custom repository in tests, the way you would from
/// <c>EfRepository&lt;TEntity, TId&gt;</c>.
/// </summary>
/// <remarks>
/// <para>
/// Reads run over copies of the rows the unit of work can see, through <see cref="SpecificationEvaluator"/>, so
/// ordering, paging, windows and keyset slices match the other providers. Tracked reads (the default) return the unit
/// of work's own instance of each row, and changes to it are saved at the next commit. Expressions are checked
/// against the store's strict modes first (see <see cref="InMemoryStoreOptions"/>).
/// </para>
/// <para>
/// Writes follow the provider-neutral rules of <see cref="WriteRepositoryBase{TEntity, TKey}"/> and are staged until
/// the unit of work commits. The write operations that call one another go through this class's virtual members, so
/// an override of <c>HardDelete</c> sees every hard delete.
/// </para>
/// </remarks>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
/// <typeparam name="TKey">The type of the entity's identifier.</typeparam>
public partial class InMemoryRepository<TEntity, TKey> : ReadOnlyRepositoryBase<TEntity, TKey>, IRepository<TEntity, TKey>
    where TEntity : BaseEntity<TKey>
    where TKey : notnull
{
    private static readonly ReadOptions IncludingDeleted = new() { IncludeDeleted = true };

    private readonly WriteRepository _writes;

    /// <summary>
    /// Initializes a new instance of the <see cref="InMemoryRepository{TEntity, TKey}"/> class.
    /// </summary>
    /// <param name="session">The session of the unit of work whose changes the repository stages.</param>
    /// <exception cref="ArgumentNullException"><paramref name="session"/> is <see langword="null"/>.</exception>
    public InMemoryRepository(InMemorySession session)
    {
        Session = session ?? throw new ArgumentNullException(nameof(session));
        _writes = new WriteRepository(this);
    }

    /// <summary>Gets the session of the unit of work whose changes the repository stages.</summary>
    protected InMemorySession Session { get; }

    // ── Specification reads and aggregates. Everything else comes from ReadOnlyRepositoryBase. ──────────────────

    /// <inheritdoc />
    public override bool Any(Specification<TEntity>? specification = null, ReadOptions? options = null) =>
        Rows(specification, options, ordered: false).Any();

    /// <inheritdoc />
    public override Task<bool> AnyAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Any(specification, options), cancellationToken);

    /// <inheritdoc />
    public override long Count(Specification<TEntity>? specification = null, ReadOptions? options = null) =>
        Rows(SpecificationEvaluator.EnsureCountable(specification), options, ordered: false).LongCount();

    /// <inheritdoc />
    public override Task<long> CountAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Count(specification, options), cancellationToken);

    /// <inheritdoc />
    public override TValue Max<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Values(selector, specification, options).Max()!;

    /// <inheritdoc />
    public override Task<TValue> MaxAsync<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Max(selector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override TValue Min<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Values(selector, specification, options).Min()!;

    /// <inheritdoc />
    public override Task<TValue> MinAsync<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Min(selector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override TEntity? GetFirstOrDefault(Specification<TEntity>? specification = null, ReadOptions? options = null) =>
        Tracked(Rows(specification, options).FirstOrDefault(), options);

    /// <inheritdoc />
    public override TResult? GetFirstOrDefault<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null)
        where TResult : default =>
        Projection(specification, options).FirstOrDefault();

    /// <inheritdoc />
    public override Task<TEntity?> GetFirstOrDefaultAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => GetFirstOrDefault(specification, options), cancellationToken);

    /// <inheritdoc />
    public override Task<TResult?> GetFirstOrDefaultAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : default =>
        Async(() => GetFirstOrDefault(specification, options), cancellationToken);

    /// <inheritdoc />
    public override TEntity GetFirst(Specification<TEntity>? specification = null, ReadOptions? options = null) =>
        Tracked(Rows(specification, options).First(), options)!;

    /// <inheritdoc />
    public override TResult GetFirst<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null) =>
        Projection(specification, options).First();

    /// <inheritdoc />
    public override Task<TEntity> GetFirstAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => GetFirst(specification, options), cancellationToken);

    /// <inheritdoc />
    public override Task<TResult> GetFirstAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => GetFirst(specification, options), cancellationToken);

    /// <inheritdoc />
    public override TEntity? GetSingleOrDefault(Specification<TEntity>? specification = null, ReadOptions? options = null) =>
        Tracked(Rows(specification, options, ordered: false).SingleOrDefault(), options);

    /// <inheritdoc />
    public override TResult? GetSingleOrDefault<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null)
        where TResult : default =>
        Projection(specification, options, ordered: false).SingleOrDefault();

    /// <inheritdoc />
    public override Task<TEntity?> GetSingleOrDefaultAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => GetSingleOrDefault(specification, options), cancellationToken);

    /// <inheritdoc />
    public override Task<TResult?> GetSingleOrDefaultAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : default =>
        Async(() => GetSingleOrDefault(specification, options), cancellationToken);

    /// <inheritdoc />
    public override TEntity GetSingle(Specification<TEntity>? specification = null, ReadOptions? options = null) =>
        Tracked(Rows(specification, options, ordered: false).Single(), options)!;

    /// <inheritdoc />
    public override TResult GetSingle<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null) =>
        Projection(specification, options, ordered: false).Single();

    /// <inheritdoc />
    public override Task<TEntity> GetSingleAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => GetSingle(specification, options), cancellationToken);

    /// <inheritdoc />
    public override Task<TResult> GetSingleAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => GetSingle(specification, options), cancellationToken);

    /// <inheritdoc />
    public override IEnumerable<TEntity> GetAll(Specification<TEntity>? specification = null, ReadOptions? options = null) =>
        [.. Rows(specification, options).AsEnumerable().Select(e => Tracked(e, options)!)];

    /// <inheritdoc />
    public override IEnumerable<TResult> GetAll<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null) =>
        [.. Projection(specification, options)];

    /// <inheritdoc />
    public override Task<IEnumerable<TEntity>> GetAllAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => GetAll(specification, options), cancellationToken);

    /// <inheritdoc />
    public override Task<IEnumerable<TResult>> GetAllAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => GetAll(specification, options), cancellationToken);

    // ── Writes, delegated: C# has no multiple inheritance from the two abstract bases. ─────────────────────────────

    /// <inheritdoc />
    public virtual void Add(TEntity entity) => _writes.Add(entity);

    /// <inheritdoc />
    public virtual void AddRange(IEnumerable<TEntity> entities) => _writes.AddRange(entities);

    /// <inheritdoc />
    public virtual Task AddAsync(TEntity entity, CancellationToken cancellationToken = default) =>
        _writes.AddAsync(entity, cancellationToken);

    /// <inheritdoc />
    public virtual Task AddRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default) =>
        _writes.AddRangeAsync(entities, cancellationToken);

    /// <inheritdoc />
    public virtual void Update(TEntity entity) => _writes.Update(entity);

    /// <inheritdoc />
    public virtual void UpdateRange(IEnumerable<TEntity> entities) => _writes.UpdateRange(entities);

    /// <inheritdoc />
    public virtual void Delete(TEntity entity) => _writes.BaseDelete(entity);

    /// <inheritdoc />
    public virtual void DeleteRange(IEnumerable<TEntity> entities) => _writes.DeleteRange(entities);

    /// <inheritdoc />
    public virtual void DeleteById(TKey id) => _writes.DeleteById(id);

    /// <inheritdoc />
    public virtual Task DeleteByIdAsync(TKey id, CancellationToken cancellationToken = default) =>
        _writes.DeleteByIdAsync(id, cancellationToken);

    /// <inheritdoc />
    public virtual void Restore(TEntity entity) => _writes.BaseRestore(entity);

    /// <inheritdoc />
    public virtual void RestoreRange(IEnumerable<TEntity> entities) => _writes.RestoreRange(entities);

    /// <inheritdoc />
    public virtual void RestoreById(TKey id, bool includeDeleted = true) => _writes.RestoreById(id, includeDeleted);

    /// <inheritdoc />
    public virtual Task RestoreByIdAsync(TKey id, bool includeDeleted = true, CancellationToken cancellationToken = default) =>
        _writes.RestoreByIdAsync(id, includeDeleted, cancellationToken);

    /// <inheritdoc />
    public virtual void HardDelete(TEntity entity) => _writes.BaseHardDelete(entity);

    /// <inheritdoc />
    public virtual void HardDeleteRange(IEnumerable<TEntity> entities) => _writes.BaseHardDeleteRange(entities);

    /// <inheritdoc />
    public virtual void HardDeleteById(TKey id, bool includeDeleted = false) => _writes.HardDeleteById(id, includeDeleted);

    /// <inheritdoc />
    public virtual Task HardDeleteByIdAsync(TKey id, bool includeDeleted = false, CancellationToken cancellationToken = default) =>
        _writes.HardDeleteByIdAsync(id, includeDeleted, cancellationToken);

    // ── The read pipeline ──────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// The rows a read sees, with the specification's criteria, order and window applied, after the strict checks.
    /// </summary>
    private IQueryable<TEntity> Rows(Specification<TEntity>? specification, ReadOptions? options, bool ordered = true)
    {
        Session.Rules.CheckRead(specification, options);
        return Runnable(SpecificationEvaluator.Apply<TEntity, TKey>(Source(options), specification, ordered));
    }

    private IQueryable<TResult> Projection<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options, bool ordered = true)
    {
        ArgumentNullException.ThrowIfNull(specification);

        Session.Rules.CheckRead(specification, options);
        Session.Rules.CheckSelector(specification.Selector);
        return Runnable(SpecificationEvaluator.Project<TEntity, TKey, TResult>(Source(options), specification, ordered));
    }

    /// <summary>The values an aggregate such as <c>Max</c> compares.</summary>
    private IQueryable<TValue> Values<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Specification<TEntity>? specification,
        ReadOptions? options)
    {
        ArgumentNullException.ThrowIfNull(selector);

        Session.Rules.CheckRead(specification, options);
        Session.Rules.CheckSelector(selector);
        return Runnable(SpecificationEvaluator.Apply<TEntity, TKey>(Source(options), specification, ordered: false).Select(selector));
    }

    private IQueryable<TEntity> Source(ReadOptions? options) => Session.ReadRows<TEntity>(options).AsQueryable();

    /// <summary>
    /// The query as a database would run it: captured values evaluated once, and string matches that never match
    /// <see langword="null"/>.
    /// </summary>
    private static IQueryable<T> Runnable<T>(IQueryable<T> query) =>
        query.Provider.CreateQuery<T>(NullSafeStrings.Rewrite(CapturedValues.Evaluate(query.Expression)));

    /// <summary>
    /// The unit of work's instance of a row just read, unless the read doesn't track. Options typed for another
    /// entity type say nothing about tracking this one.
    /// </summary>
    private TEntity? Tracked(TEntity? row, ReadOptions? options) =>
        row is not null && (options is null || options.Track || ReadOptionsTarget.IsForOtherEntity(options, typeof(TEntity)))
            ? (TEntity)Session.Tracker.Track(typeof(TEntity), row)
            : row;

    /// <summary>
    /// Runs a read synchronously, reporting cancellation and any failure through the task, as an asynchronous read
    /// would.
    /// </summary>
    private static Task<T> Async<T>(Func<T> read, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<T>(cancellationToken);

        try
        {
            return Task.FromResult(read());
        }
        catch (Exception exception)
        {
            return Task.FromException<T>(exception);
        }
    }

    /// <summary>
    /// The write side: stages changes in the session's tracker. Overrides route the operations the write rules call
    /// from one another back through the owner's virtual members.
    /// </summary>
    private sealed class WriteRepository(InMemoryRepository<TEntity, TKey> owner) : WriteRepositoryBase<TEntity, TKey>
    {
        private ChangeTracker Tracker => owner.Session.Tracker;

        protected override TimeProvider TimeProvider => owner.Session.Clock;

        public override void Delete(TEntity entity) => owner.Delete(entity);

        public override void Restore(TEntity entity) => owner.Restore(entity);

        public override void HardDelete(TEntity entity) => owner.HardDelete(entity);

        public override void HardDeleteRange(IEnumerable<TEntity> entities) => owner.HardDeleteRange(entities);

        internal void BaseDelete(TEntity entity) => base.Delete(entity);

        internal void BaseRestore(TEntity entity) => base.Restore(entity);

        internal void BaseHardDelete(TEntity entity) => base.HardDelete(entity);

        internal void BaseHardDeleteRange(IEnumerable<TEntity> entities) => base.HardDeleteRange(entities);

        protected override void StageInsert(TEntity entity) => Tracker.Add(typeof(TEntity), entity);

        protected override ValueTask StageInsertAsync(TEntity entity, CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
                return ValueTask.FromCanceled(cancellationToken);

            StageInsert(entity);
            return ValueTask.CompletedTask;
        }

        protected override void StageUpdate(TEntity entity) => Tracker.Update(typeof(TEntity), entity, () => Stored(entity));

        protected override void StageRemove(TEntity entity) => Tracker.Remove(typeof(TEntity), entity, () => Stored(entity));

        protected override void StageDeletionChange(TEntity entity, EntityChangeKind kind, Action applyChange)
        {
            // Tracked first, with its values before the change, so the commit detects and classifies it.
            Tracker.Attach(typeof(TEntity), entity);
            applyChange();
        }

        protected override TEntity? FindForWrite(TKey id, bool includeDeleted) =>
            Tracker.FindAdded(new RowKey(typeof(TEntity), id)) as TEntity
            ?? owner.GetById(id, includeDeleted ? IncludingDeleted : ReadOptions.Default);

        protected override ValueTask<TEntity?> FindForWriteAsync(TKey id, bool includeDeleted, CancellationToken cancellationToken) =>
            cancellationToken.IsCancellationRequested
                ? ValueTask.FromCanceled<TEntity?>(cancellationToken)
                : ValueTask.FromResult(FindForWrite(id, includeDeleted));

        /// <summary>A copy of the stored row of <paramref name="entity"/>, as the original of an untracked update.</summary>
        private object? Stored(TEntity entity) =>
            EntityKeys.IsUnset(entity.Id) ? null : owner.Session.FindStored(new RowKey(typeof(TEntity), entity.Id));
    }
}
