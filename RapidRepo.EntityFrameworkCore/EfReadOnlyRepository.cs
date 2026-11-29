using Microsoft.EntityFrameworkCore;
using RapidRepo.Dtos;
using RapidRepo.Entities;
using RapidRepo.EntityFrameworkCore.Internal;
using RapidRepo.Repositories;

namespace RapidRepo.EntityFrameworkCore;

/// <summary>
/// An EF Core implementation of the read side of the repository contract.
/// </summary>
/// <remarks>
/// Every read accepts <see cref="EfReadOptions{TEntity}"/> in place of <see cref="ReadOptions"/> for includes,
/// tracking, split queries and query filters. Entities are tracked unless the options say otherwise; projections,
/// counts and existence checks are never tracked.
/// </remarks>
/// <typeparam name="TEntity">The type of the entity managed by the repository.</typeparam>
/// <typeparam name="TId">The type of the entity's identifier.</typeparam>
/// <param name="dbContext">The <see cref="DbContext"/> used for data access operations.</param>
public abstract class EfReadOnlyRepository<TEntity, TId>(DbContext dbContext)
    : ReadOnlyRepositoryBase<TEntity, TId>, IEfReadOnlyRepository<TEntity, TId>
    where TEntity : BaseEntity<TId>
    where TId : notnull
{
    /// <summary>
    /// The order paging falls back to without a sort order, so pages are stable.
    /// </summary>
    private static readonly SortOrder<TEntity> PageOrder = Paging.DefaultOrder<TEntity, TId>();

    /// <summary>
    /// Gets the <see cref="DbContext"/> the repository reads from and stages changes in.
    /// </summary>
    protected DbContext DbContext { get; } = dbContext ?? throw new ArgumentNullException(nameof(dbContext));

    /// <inheritdoc />
    public virtual IQueryable<TEntity> Query(EfReadOptions<TEntity>? options = null) =>
        ReadSpecification(null, options);

    // Specification reads: the one read pipeline. Override these to change how the repository reads; the id,
    // condition, selector and builder reads inherited from ReadOnlyRepositoryBase forward to them.

    /// <inheritdoc />
    public override bool Any(Specification<TEntity>? specification = null, ReadOptions? options = null) =>
        ReadSpecification(specification, options, ordered: false, allowTracking: false).Any();

    /// <inheritdoc />
    public override Task<bool> AnyAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ReadSpecification(specification, options, ordered: false, allowTracking: false).AnyAsync(cancellationToken);

    /// <inheritdoc />
    public override int Count(Specification<TEntity>? specification = null, ReadOptions? options = null) =>
        ReadSpecification(specification, options, ordered: false, allowTracking: false).Count();

    /// <inheritdoc />
    public override Task<int> CountAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ReadSpecification(specification, options, ordered: false, allowTracking: false).CountAsync(cancellationToken);

    /// <inheritdoc />
    public override TEntity? GetFirstOrDefault(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        ReadSpecification(specification, options).FirstOrDefault();

    /// <inheritdoc />
    public override TResult? GetFirstOrDefault<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null)
        where TResult : default =>
        Project(specification, options).FirstOrDefault();

    /// <inheritdoc />
    public override Task<TEntity?> GetFirstOrDefaultAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ReadSpecification(specification, options).FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public override Task<TResult?> GetFirstOrDefaultAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : default =>
        Project(specification, options).FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public override TEntity GetFirst(Specification<TEntity>? specification = null, ReadOptions? options = null) =>
        ReadSpecification(specification, options).First();

    /// <inheritdoc />
    public override TResult GetFirst<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null) =>
        Project(specification, options).First();

    /// <inheritdoc />
    public override Task<TEntity> GetFirstAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ReadSpecification(specification, options).FirstAsync(cancellationToken);

    /// <inheritdoc />
    public override Task<TResult> GetFirstAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Project(specification, options).FirstAsync(cancellationToken);

    /// <inheritdoc />
    public override TEntity? GetSingleOrDefault(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        ReadSpecification(specification, options, ordered: false).SingleOrDefault();

    /// <inheritdoc />
    public override TResult? GetSingleOrDefault<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null)
        where TResult : default =>
        Project(specification, options, ordered: false).SingleOrDefault();

    /// <inheritdoc />
    public override Task<TEntity?> GetSingleOrDefaultAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ReadSpecification(specification, options, ordered: false).SingleOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public override Task<TResult?> GetSingleOrDefaultAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : default =>
        Project(specification, options, ordered: false).SingleOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public override TEntity GetSingle(Specification<TEntity>? specification = null, ReadOptions? options = null) =>
        ReadSpecification(specification, options, ordered: false).Single();

    /// <inheritdoc />
    public override TResult GetSingle<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null) =>
        Project(specification, options, ordered: false).Single();

    /// <inheritdoc />
    public override Task<TEntity> GetSingleAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ReadSpecification(specification, options, ordered: false).SingleAsync(cancellationToken);

    /// <inheritdoc />
    public override Task<TResult> GetSingleAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Project(specification, options, ordered: false).SingleAsync(cancellationToken);

    /// <inheritdoc />
    public override IEnumerable<TEntity> GetAll(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        ReadSpecification(specification, options).ToList();

    /// <inheritdoc />
    public override IEnumerable<TResult> GetAll<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null) =>
        Project(specification, options).ToList();

    /// <inheritdoc />
    public override async Task<IEnumerable<TEntity>> GetAllAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        await ReadSpecification(specification, options).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public override async Task<IEnumerable<TResult>> GetAllAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        await Project(specification, options).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public override Paged<TEntity> GetAllPaged(
        Specification<TEntity>? specification = null,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null) =>
        ToPage(() => ReadSpecification(specification, options, fallbackOrder: PageOrder), pageIndex, pageSize);

    /// <inheritdoc />
    public override Paged<TResult> GetAllPaged<TResult>(
        Specification<TEntity, TResult> specification,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null) =>
        ToPage(() => Project(specification, options, fallbackOrder: PageOrder), pageIndex, pageSize);

    /// <inheritdoc />
    public override Task<Paged<TEntity>> GetAllPagedAsync(
        Specification<TEntity>? specification = null,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ToPageAsync(
            () => ReadSpecification(specification, options, fallbackOrder: PageOrder),
            pageIndex,
            pageSize,
            cancellationToken);

    /// <inheritdoc />
    public override Task<Paged<TResult>> GetAllPagedAsync<TResult>(
        Specification<TEntity, TResult> specification,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ToPageAsync(
            () => Project(specification, options, fallbackOrder: PageOrder),
            pageIndex,
            pageSize,
            cancellationToken);

    /// <summary>
    /// Builds a queryable for <typeparamref name="TEntity"/> with the standard read pipeline applied: the
    /// specification's criteria and order, and the options. Use this in custom repository methods to avoid
    /// duplicating the option handling.
    /// </summary>
    /// <param name="specification">The criteria and order, or <see langword="null"/> for every entity, unordered.</param>
    /// <param name="options">
    /// The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>. Pass
    /// <see cref="EfReadOptions{TEntity}"/> for includes, tracking and split queries.
    /// </param>
    /// <returns>The query. A <see cref="Specification{TEntity, TResult}"/>'s selector is not applied.</returns>
    protected IQueryable<TEntity> BuildQuery(Specification<TEntity>? specification, ReadOptions? options = null) =>
        ReadSpecification(specification, options);


    /// <summary>
    /// Builds the query of a specification read.
    /// </summary>
    /// <param name="specification">The specification, or <see langword="null"/> for every entity.</param>
    /// <param name="options">The read options.</param>
    /// <param name="ordered">Whether the read depends on the order; counts, existence checks and single reads do not.</param>
    /// <param name="allowTracking"><see langword="false"/> for projections and aggregates.</param>
    /// <param name="fallbackOrder">The order to use when the specification gives none.</param>
    private IQueryable<TEntity> ReadSpecification(
        Specification<TEntity>? specification,
        ReadOptions? options,
        bool ordered = true,
        bool allowTracking = true,
        SortOrder<TEntity>? fallbackOrder = null)
    {
        var order = ordered ? specification?.Order ?? fallbackOrder : null;

        return DbContext.Set<TEntity>()
            .ApplyRead(specification?.Criteria, order, options, allowTracking, DbContext);
    }

    /// <summary>
    /// Builds the no-tracking, projected query of a specification read.
    /// </summary>
    private IQueryable<TResult> Project<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options,
        bool ordered = true,
        SortOrder<TEntity>? fallbackOrder = null)
    {
        ArgumentNullException.ThrowIfNull(specification);

        return ReadSpecification(specification, options, ordered, allowTracking: false, fallbackOrder)
            .Select(specification.Selector);
    }

    /// <summary>
    /// Reads one page of an ordered query, with the number of rows across all pages. The page is validated before
    /// <paramref name="buildQuery"/> runs, so an invalid page fails the same way whatever the query would check.
    /// </summary>
    private static Paged<T> ToPage<T>(Func<IQueryable<T>> buildQuery, int pageIndex, int pageSize)
    {
        Paging.EnsureValid(pageIndex, pageSize);

        var query = buildQuery();

        return Paging.ToPage(query.LongCount(), Page(query, pageIndex, pageSize).ToList(), pageIndex, pageSize);
    }

    /// <inheritdoc cref="ToPage{T}"/>
    /// <remarks>Every failure, including one while building the query, is reported through the task.</remarks>
    private static async Task<Paged<T>> ToPageAsync<T>(
        Func<IQueryable<T>> buildQuery,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken)
    {
        Paging.EnsureValid(pageIndex, pageSize);

        var query = buildQuery();
        var totalCount = await query.LongCountAsync(cancellationToken);
        var results = await Page(query, pageIndex, pageSize).ToListAsync(cancellationToken);

        return Paging.ToPage(totalCount, results, pageIndex, pageSize);
    }

    private static IQueryable<T> Page<T>(IQueryable<T> query, int pageIndex, int pageSize) =>
        query.Skip(Paging.Offset(pageIndex, pageSize)).Take(pageSize);
}
