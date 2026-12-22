using Microsoft.EntityFrameworkCore;
using RapidRepo.Dtos;
using RapidRepo.Entities;
using RapidRepo.EntityFrameworkCore.Internal;
using RapidRepo.Repositories;
using System.Linq.Expressions;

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
public abstract partial class EfReadOnlyRepository<TEntity, TId>(DbContext dbContext)
    : ReadOnlyRepositoryBase<TEntity, TId>, IEfReadOnlyRepository<TEntity, TId>
    where TEntity : BaseEntity<TId>
    where TId : notnull
{
    /// <summary>
    /// Gets the <see cref="DbContext"/> the repository reads from and stages changes in.
    /// </summary>
    protected DbContext DbContext { get; } = dbContext ?? throw new ArgumentNullException(nameof(dbContext));

    /// <inheritdoc />
    public virtual IQueryable<TEntity> Query(EfReadOptions<TEntity>? options = null) =>
        ReadSpecification(null, options);

    // Specification reads and aggregates: the one read pipeline. Override these to change how the repository reads;
    // the id, condition, selector, builder and paged reads inherited from ReadOnlyRepositoryBase are built on them.

    /// <inheritdoc />
    public override bool Any(Specification<TEntity>? specification = null, ReadOptions? options = null) =>
        Aggregated(specification, options).Any();

    /// <inheritdoc />
    public override Task<bool> AnyAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Aggregated(specification, options).AnyAsync(cancellationToken);

    /// <inheritdoc />
    public override long Count(Specification<TEntity>? specification = null, ReadOptions? options = null) =>
        Aggregated(SpecificationEvaluator.EnsureCountable(specification), options).LongCount();

    /// <inheritdoc />
    public override Task<long> CountAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Aggregated(SpecificationEvaluator.EnsureCountable(specification), options).LongCountAsync(cancellationToken);

    /// <inheritdoc />
    public override TValue Max<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Aggregated(specification, options, selector).Max()!;

    /// <inheritdoc />
    public override Task<TValue> MaxAsync<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Aggregated(specification, options, selector).MaxAsync(cancellationToken);

    /// <inheritdoc />
    public override TValue Min<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Aggregated(specification, options, selector).Min()!;

    /// <inheritdoc />
    public override Task<TValue> MinAsync<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Aggregated(specification, options, selector).MinAsync(cancellationToken);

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

    /// <summary>
    /// Builds a queryable for <typeparamref name="TEntity"/> with the standard read pipeline applied: the
    /// specification's criteria, order and window, and the options. Use this in custom repository methods to avoid
    /// duplicating the option handling.
    /// </summary>
    /// <param name="specification">
    /// The criteria, order and window, or <see langword="null"/> for every entity, unordered.
    /// </param>
    /// <param name="options">
    /// The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>. Pass
    /// <see cref="EfReadOptions{TEntity}"/> for includes, tracking and split queries.
    /// </param>
    /// <returns>The query. A <see cref="Specification{TEntity, TResult}"/>'s selector is not applied.</returns>
    /// <remarks>
    /// <see cref="Query"/> and this method build on the same pipeline. <see cref="Query"/> is the public, virtual
    /// entry point of <see cref="IEfReadOnlyRepository{TEntity, TKey}"/> and takes no specification; this one is for
    /// derived repositories and takes one. It doesn't go through an override of <see cref="Query"/>.
    /// </remarks>
    protected IQueryable<TEntity> BuildQuery(Specification<TEntity>? specification, ReadOptions? options = null) =>
        ReadSpecification(specification, options);

    /// <summary>
    /// Builds the query of a specification read: the options, then the specification's criteria, order and window.
    /// </summary>
    /// <param name="specification">The specification, or <see langword="null"/> for every entity.</param>
    /// <param name="options">The read options.</param>
    /// <param name="ordered">
    /// Whether the read depends on the order; see <see cref="SpecificationEvaluator.Apply{TEntity, TKey}"/>.
    /// </param>
    /// <param name="allowTracking"><see langword="false"/> for projections and aggregates.</param>
    private IQueryable<TEntity> ReadSpecification(
        Specification<TEntity>? specification,
        ReadOptions? options,
        bool ordered = true,
        bool allowTracking = true) =>
        SpecificationEvaluator.Apply<TEntity, TId>(Read(options, allowTracking), specification, ordered);

    /// <summary>
    /// Builds the no-tracking, projected query of a specification read.
    /// </summary>
    private IQueryable<TResult> Project<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options,
        bool ordered = true) =>
        SpecificationEvaluator.Project<TEntity, TId, TResult>(Read(options, allowTracking: false), specification, ordered);

    /// <summary>
    /// Builds the no-tracking query of an aggregate, which only uses the order to place a window.
    /// </summary>
    private IQueryable<TEntity> Aggregated(Specification<TEntity>? specification, ReadOptions? options) =>
        ReadSpecification(specification, options, ordered: false, allowTracking: false);

    /// <summary>
    /// Builds the no-tracking query of the values an aggregate such as <c>Max</c> compares.
    /// </summary>
    private IQueryable<TValue> Aggregated<TValue>(
        Specification<TEntity>? specification,
        ReadOptions? options,
        Expression<Func<TEntity, TValue>> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);

        return Aggregated(specification, options).Select(selector);
    }

    /// <summary>
    /// The entity set with the read options applied: filters, tracking and includes.
    /// </summary>
    private IQueryable<TEntity> Read(ReadOptions? options, bool allowTracking) =>
        DbContext.Set<TEntity>().ApplyRead(options: options, allowTracking: allowTracking, context: DbContext);
}
