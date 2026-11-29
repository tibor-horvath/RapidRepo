using RapidRepo.Auditing;
using RapidRepo.Dtos;
using RapidRepo.Entities;
using RapidRepo.Entities.Interfaces;
using RapidRepo.Repositories;
using RapidRepo.Repositories.Interfaces;
using RapidRepo.UnitOfWork;
using System.Linq.Expressions;

namespace RapidRepo.Tests.Conformance;

/// <summary>
/// The repository of <see cref="LinqConformanceStore"/>. Its read side implements only the specification reads of
/// <see cref="ReadOnlyRepositoryBase{TEntity, TKey}"/>, over LINQ to objects; its write side is a
/// <see cref="WriteRepositoryBase{TEntity, TKey}"/> it delegates to.
/// </summary>
internal sealed class LinqRepository<TEntity, TKey>(LinqUnitOfWork unitOfWork)
    : ReadOnlyRepositoryBase<TEntity, TKey>, IRepository<TEntity, TKey>
    where TEntity : BaseEntity<TKey>
    where TKey : notnull
{
    private static readonly SortOrder<TEntity> PageOrder = Paging.DefaultOrder<TEntity, TKey>();

    private readonly LinqWriteRepository<TEntity, TKey> _writes = new(unitOfWork);

    // Specification reads.

    public override bool Any(Specification<TEntity>? specification = null, ReadOptions? options = null) =>
        Read(specification, options, ordered: false).Any();

    public override Task<bool> AnyAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Any(specification, options));

    public override int Count(Specification<TEntity>? specification = null, ReadOptions? options = null) =>
        Read(specification, options, ordered: false).Count();

    public override Task<int> CountAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Count(specification, options));

    public override TEntity? GetFirstOrDefault(Specification<TEntity>? specification = null, ReadOptions? options = null) =>
        Read(specification, options).FirstOrDefault();

    public override TResult? GetFirstOrDefault<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null)
        where TResult : default =>
        Project(specification, options).FirstOrDefault();

    public override Task<TEntity?> GetFirstOrDefaultAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => GetFirstOrDefault(specification, options));

    public override Task<TResult?> GetFirstOrDefaultAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : default =>
        Async(() => GetFirstOrDefault(specification, options));

    public override TEntity GetFirst(Specification<TEntity>? specification = null, ReadOptions? options = null) =>
        Read(specification, options).First();

    public override TResult GetFirst<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null) =>
        Project(specification, options).First();

    public override Task<TEntity> GetFirstAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => GetFirst(specification, options));

    public override Task<TResult> GetFirstAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => GetFirst(specification, options));

    public override TEntity? GetSingleOrDefault(Specification<TEntity>? specification = null, ReadOptions? options = null) =>
        Read(specification, options, ordered: false).SingleOrDefault();

    public override TResult? GetSingleOrDefault<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null)
        where TResult : default =>
        Project(specification, options, ordered: false).SingleOrDefault();

    public override Task<TEntity?> GetSingleOrDefaultAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => GetSingleOrDefault(specification, options));

    public override Task<TResult?> GetSingleOrDefaultAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : default =>
        Async(() => GetSingleOrDefault(specification, options));

    public override TEntity GetSingle(Specification<TEntity>? specification = null, ReadOptions? options = null) =>
        Read(specification, options, ordered: false).Single();

    public override TResult GetSingle<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null) =>
        Project(specification, options, ordered: false).Single();

    public override Task<TEntity> GetSingleAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => GetSingle(specification, options));

    public override Task<TResult> GetSingleAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => GetSingle(specification, options));

    public override IEnumerable<TEntity> GetAll(Specification<TEntity>? specification = null, ReadOptions? options = null) =>
        Read(specification, options).ToList();

    public override IEnumerable<TResult> GetAll<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null) =>
        Project(specification, options).ToList();

    public override Task<IEnumerable<TEntity>> GetAllAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => GetAll(specification, options));

    public override Task<IEnumerable<TResult>> GetAllAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => GetAll(specification, options));

    public override Paged<TEntity> GetAllPaged(
        Specification<TEntity>? specification = null,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null) =>
        ToPage(() => Read(specification, options, fallbackOrder: PageOrder), pageIndex, pageSize);

    public override Paged<TResult> GetAllPaged<TResult>(
        Specification<TEntity, TResult> specification,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null) =>
        ToPage(() => Project(specification, options, fallbackOrder: PageOrder), pageIndex, pageSize);

    public override Task<Paged<TEntity>> GetAllPagedAsync(
        Specification<TEntity>? specification = null,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => GetAllPaged(specification, pageIndex, pageSize, options));

    public override Task<Paged<TResult>> GetAllPagedAsync<TResult>(
        Specification<TEntity, TResult> specification,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => GetAllPaged(specification, pageIndex, pageSize, options));

    // Writes, delegated: C# has no multiple inheritance from the two abstract bases.

    public void Add(TEntity entity) => _writes.Add(entity);

    public void AddRange(IEnumerable<TEntity> entities) => _writes.AddRange(entities);

    public Task AddAsync(TEntity entity, CancellationToken cancellationToken = default) =>
        _writes.AddAsync(entity, cancellationToken);

    public Task AddRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default) =>
        _writes.AddRangeAsync(entities, cancellationToken);

    public void Update(TEntity entity) => _writes.Update(entity);

    public void UpdateRange(IEnumerable<TEntity> entities) => _writes.UpdateRange(entities);

    public void Delete(TEntity entity) => _writes.Delete(entity);

    public void DeleteRange(IEnumerable<TEntity> entities) => _writes.DeleteRange(entities);

    public void DeleteById(TKey id) => _writes.DeleteById(id);

    public Task DeleteByIdAsync(TKey id, CancellationToken cancellationToken = default) =>
        _writes.DeleteByIdAsync(id, cancellationToken);

    public void Restore(TEntity entity) => _writes.Restore(entity);

    public void RestoreRange(IEnumerable<TEntity> entities) => _writes.RestoreRange(entities);

    public void RestoreById(TKey id, bool includeDeleted = true) => _writes.RestoreById(id, includeDeleted);

    public Task RestoreByIdAsync(TKey id, bool includeDeleted = true, CancellationToken cancellationToken = default) =>
        _writes.RestoreByIdAsync(id, includeDeleted, cancellationToken);

    public void HardDelete(TEntity entity) => _writes.HardDelete(entity);

    public void HardDeleteRange(IEnumerable<TEntity> entities) => _writes.HardDeleteRange(entities);

    public void HardDeleteById(TKey id, bool includeDeleted = false) => _writes.HardDeleteById(id, includeDeleted);

    public Task HardDeleteByIdAsync(TKey id, bool includeDeleted = false, CancellationToken cancellationToken = default) =>
        _writes.HardDeleteByIdAsync(id, includeDeleted, cancellationToken);

    /// <summary>
    /// The committed rows, filtered by soft delete, the specification's criteria and, for reads that depend on it,
    /// its order.
    /// </summary>
    private IQueryable<TEntity> Read(
        Specification<TEntity>? specification,
        ReadOptions? options,
        bool ordered = true,
        SortOrder<TEntity>? fallbackOrder = null)
    {
        var rows = unitOfWork.Store.Rows<TEntity, TKey>().AsQueryable();

        if (EntityTraits<TEntity>.SupportsSoftDelete && !(options ?? ReadOptions.Default).IncludeDeleted)
            rows = rows.Where(e => ((IDeletableEntity)e).DeletedAt == null);

        if (specification?.Criteria is { } criteria)
            rows = rows.Where(criteria);

        var order = ordered ? specification?.Order ?? fallbackOrder : null;

        return order is null ? rows : Sort(rows, order);
    }

    private IQueryable<TResult> Project<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options,
        bool ordered = true,
        SortOrder<TEntity>? fallbackOrder = null)
    {
        ArgumentNullException.ThrowIfNull(specification);

        return Read(specification, options, ordered, fallbackOrder).Select(specification.Selector);
    }

    private static IQueryable<TEntity> Sort(IQueryable<TEntity> rows, SortOrder<TEntity> order)
    {
        var expression = rows.Expression;

        for (var i = 0; i < order.Keys.Count; i++)
        {
            var (key, descending) = order.Keys[i];
            var method = (i == 0, descending) switch
            {
                (true, false) => nameof(Queryable.OrderBy),
                (true, true) => nameof(Queryable.OrderByDescending),
                (false, false) => nameof(Queryable.ThenBy),
                (false, true) => nameof(Queryable.ThenByDescending),
            };

            expression = Expression.Call(
                typeof(Queryable),
                method,
                [typeof(TEntity), key.ReturnType],
                expression,
                Expression.Quote(key));
        }

        return rows.Provider.CreateQuery<TEntity>(expression);
    }

    /// <summary>Validates the page before the query is built, as the contract requires.</summary>
    private static Paged<T> ToPage<T>(Func<IQueryable<T>> buildQuery, int pageIndex, int pageSize)
    {
        Paging.EnsureValid(pageIndex, pageSize);

        var query = buildQuery();
        var results = query.Skip(Paging.Offset(pageIndex, pageSize)).Take(pageSize).ToList();

        return Paging.ToPage(query.LongCount(), results, pageIndex, pageSize);
    }

    /// <summary>Runs a read synchronously, reporting any failure through the task.</summary>
    private static Task<T> Async<T>(Func<T> read)
    {
        try
        {
            return Task.FromResult(read());
        }
        catch (Exception exception)
        {
            return Task.FromException<T>(exception);
        }
    }
}

/// <summary>The write side of <see cref="LinqRepository{TEntity, TKey}"/>: stages changes in the unit of work.</summary>
internal sealed class LinqWriteRepository<TEntity, TKey>(LinqUnitOfWork unitOfWork) : WriteRepositoryBase<TEntity, TKey>
    where TEntity : BaseEntity<TKey>
    where TKey : notnull
{
    protected override TimeProvider TimeProvider => unitOfWork.Clock;

    protected override void StageInsert(TEntity entity) => Stage(entity, StagedChangeState.Added);

    protected override ValueTask StageInsertAsync(TEntity entity, CancellationToken cancellationToken)
    {
        StageInsert(entity);
        return ValueTask.CompletedTask;
    }

    protected override void StageUpdate(TEntity entity) => Stage(entity, StagedChangeState.Modified, Stored(entity));

    protected override void StageRemove(TEntity entity) => Stage(entity, StagedChangeState.Deleted);

    protected override void StageDeletionChange(TEntity entity, EntityChangeKind kind, Action applyChange)
    {
        // The stored row keeps the deletion marks from before the change, so the commit can classify it.
        var original = Stored(entity);
        applyChange();
        Stage(entity, StagedChangeState.Modified, original);
    }

    protected override TEntity? FindForWrite(TKey id, bool includeDeleted)
    {
        var entity = unitOfWork.FindStaged<TEntity, TKey>(id) ?? unitOfWork.Store.Find<TEntity, TKey>(id);

        return includeDeleted || entity is not IDeletableEntity { DeletedAt: not null } ? entity : null;
    }

    protected override ValueTask<TEntity?> FindForWriteAsync(TKey id, bool includeDeleted, CancellationToken cancellationToken) =>
        ValueTask.FromResult(FindForWrite(id, includeDeleted));

    private void Stage(TEntity entity, StagedChangeState state, IDeletableEntity? original = null) =>
        unitOfWork.Stage(new LinqStagedChange<TEntity, TKey>(entity, state, original));

    /// <summary>The committed row of <paramref name="entity"/>, as the original of a soft-deletable entity's update.</summary>
    private IDeletableEntity? Stored(TEntity entity) => unitOfWork.Store.Find<TEntity, TKey>(entity.Id) as IDeletableEntity;
}
