using RapidRepo.Dtos;
using RapidRepo.Entities;
using RapidRepo.Repositories.Interfaces;
using System.Linq.Expressions;

namespace RapidRepo.Repositories;

/// <summary>
/// The provider-neutral read side of a repository. A provider implements only the specification reads; every other
/// read forwards to them, with the contract's argument rules applied in one place.
/// </summary>
/// <remarks>
/// <para>What each kind of read does:</para>
/// <list type="bullet">
/// <item>
/// <b>Specification reads</b> (abstract). The provider's read pipeline: criteria, order, projection, paging,
/// <see cref="ReadOptions"/>, tracking and query translation. Paging without a sort order must fall back to
/// <see cref="Paging.DefaultOrder{TEntity, TKey}"/>.
/// </item>
/// <item>
/// <b>Id reads</b> (virtual). <c>ExistsById</c> forwards to <c>Any</c>, <c>GetById</c> to <c>GetFirstOrDefault</c>
/// and <c>GetByIds</c> to <c>GetAll</c>, each with an <c>Id</c> criterion. <c>GetByIds</c> with no identifiers
/// returns an empty result without reading. Override them when the store has a cheaper primary-key lookup.
/// </item>
/// <item>
/// <b>Condition and selector reads</b> (virtual). A condition becomes the specification's criteria;
/// <see langword="null"/> reads every entity, except for <c>Any</c>, which requires a condition. A selector becomes
/// a projecting specification without criteria, and must not be <see langword="null"/>.
/// </item>
/// <item>
/// <b>Builder reads</b> (not virtual). The lambda runs exactly once, against a fresh
/// <see cref="SpecificationBuilder{TEntity}"/>, and must return a specification. To change how they read, override
/// the specification read they forward to.
/// </item>
/// </list>
/// <para>The base class adds no behaviour of its own: it only checks arguments and routes calls.</para>
/// </remarks>
/// <typeparam name="TEntity">The type of the entity managed by the repository.</typeparam>
/// <typeparam name="TKey">The type of the entity's identifier.</typeparam>
public abstract class ReadOnlyRepositoryBase<TEntity, TKey> : IReadOnlyRepository<TEntity, TKey>
    where TEntity : BaseEntity<TKey>
    where TKey : notnull
{
    // Id reads: working defaults over the specification reads.

    /// <inheritdoc />
    public virtual bool ExistsById(TKey id, ReadOptions? options = null) =>
        Any(WithId(id), options);

    /// <inheritdoc />
    public virtual Task<bool> ExistsByIdAsync(
        TKey id,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        AnyAsync(WithId(id), options, cancellationToken);

    /// <inheritdoc />
    public virtual TEntity? GetById(TKey id, ReadOptions? options = null) =>
        GetFirstOrDefault(WithId(id), options);

    /// <inheritdoc />
    public virtual TResult? GetById<TResult>(
        TKey id,
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null) =>
        GetFirstOrDefault(WithId(id, selector), options);

    /// <inheritdoc />
    public virtual Task<TEntity?> GetByIdAsync(
        TKey id,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        GetFirstOrDefaultAsync(WithId(id), options, cancellationToken);

    /// <inheritdoc />
    public virtual Task<TResult?> GetByIdAsync<TResult>(
        TKey id,
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        GetFirstOrDefaultAsync(WithId(id, selector), options, cancellationToken);

    /// <inheritdoc />
    public virtual IEnumerable<TEntity> GetByIds(IEnumerable<TKey> ids, ReadOptions? options = null)
    {
        var idList = ToCollection(ids);

        return idList.Count == 0 ? [] : GetAll(WithIds(idList), options);
    }

    /// <inheritdoc />
    public virtual IEnumerable<TResult> GetByIds<TResult>(
        IEnumerable<TKey> ids,
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null)
    {
        var idList = ToCollection(ids);
        ArgumentNullException.ThrowIfNull(selector);

        return idList.Count == 0 ? [] : GetAll(WithIds(idList, selector), options);
    }

    /// <inheritdoc />
    public virtual Task<IEnumerable<TEntity>> GetByIdsAsync(
        IEnumerable<TKey> ids,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var idList = ToCollection(ids);

        return idList.Count == 0 ? NoResults<TEntity>() : GetAllAsync(WithIds(idList), options, cancellationToken);
    }

    /// <inheritdoc />
    public virtual Task<IEnumerable<TResult>> GetByIdsAsync<TResult>(
        IEnumerable<TKey> ids,
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var idList = ToCollection(ids);
        ArgumentNullException.ThrowIfNull(selector);

        return idList.Count == 0
            ? NoResults<TResult>()
            : GetAllAsync(WithIds(idList, selector), options, cancellationToken);
    }

    // Specification reads: the one read pipeline, and all a provider has to implement.

    /// <inheritdoc />
    public abstract bool Any(Specification<TEntity>? specification = null, ReadOptions? options = null);

    /// <inheritdoc />
    public abstract Task<bool> AnyAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc />
    public abstract int Count(Specification<TEntity>? specification = null, ReadOptions? options = null);

    /// <inheritdoc />
    public abstract Task<int> CountAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc />
    public abstract TEntity? GetFirstOrDefault(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null);

    /// <inheritdoc />
    public abstract TResult? GetFirstOrDefault<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null);

    /// <inheritdoc />
    public abstract Task<TEntity?> GetFirstOrDefaultAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc />
    public abstract Task<TResult?> GetFirstOrDefaultAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc />
    public abstract TEntity GetFirst(Specification<TEntity>? specification = null, ReadOptions? options = null);

    /// <inheritdoc />
    public abstract TResult GetFirst<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null);

    /// <inheritdoc />
    public abstract Task<TEntity> GetFirstAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc />
    public abstract Task<TResult> GetFirstAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc />
    public abstract TEntity? GetSingleOrDefault(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null);

    /// <inheritdoc />
    public abstract TResult? GetSingleOrDefault<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null);

    /// <inheritdoc />
    public abstract Task<TEntity?> GetSingleOrDefaultAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc />
    public abstract Task<TResult?> GetSingleOrDefaultAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc />
    public abstract TEntity GetSingle(Specification<TEntity>? specification = null, ReadOptions? options = null);

    /// <inheritdoc />
    public abstract TResult GetSingle<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null);

    /// <inheritdoc />
    public abstract Task<TEntity> GetSingleAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc />
    public abstract Task<TResult> GetSingleAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc />
    public abstract IEnumerable<TEntity> GetAll(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null);

    /// <inheritdoc />
    public abstract IEnumerable<TResult> GetAll<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null);

    /// <inheritdoc />
    public abstract Task<IEnumerable<TEntity>> GetAllAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc />
    public abstract Task<IEnumerable<TResult>> GetAllAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc />
    public abstract Paged<TEntity> GetAllPaged(
        Specification<TEntity>? specification = null,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null);

    /// <inheritdoc />
    public abstract Paged<TResult> GetAllPaged<TResult>(
        Specification<TEntity, TResult> specification,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null);

    /// <inheritdoc />
    public abstract Task<Paged<TEntity>> GetAllPagedAsync(
        Specification<TEntity>? specification = null,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc />
    public abstract Task<Paged<TResult>> GetAllPagedAsync<TResult>(
        Specification<TEntity, TResult> specification,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    // Condition and selector reads: shorthands for a specification with only criteria, or only a projection.

    /// <inheritdoc />
    public virtual bool Any(Expression<Func<TEntity, bool>> condition, ReadOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(condition);

        return Any(Matching(condition), options);
    }

    /// <inheritdoc />
    public virtual Task<bool> AnyAsync(
        Expression<Func<TEntity, bool>> condition,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(condition);

        return AnyAsync(Matching(condition), options, cancellationToken);
    }

    /// <inheritdoc />
    public virtual int Count(Expression<Func<TEntity, bool>>? condition, ReadOptions? options = null) =>
        Count(Matching(condition), options);

    /// <inheritdoc />
    public virtual Task<int> CountAsync(
        Expression<Func<TEntity, bool>>? condition,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        CountAsync(Matching(condition), options, cancellationToken);

    /// <inheritdoc />
    public virtual TEntity? GetFirstOrDefault(
        Expression<Func<TEntity, bool>>? condition,
        ReadOptions? options = null) =>
        GetFirstOrDefault(Matching(condition), options);

    /// <inheritdoc />
    public virtual TResult? GetFirstOrDefault<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null)
        where TResult : class =>
        GetFirstOrDefault(Projecting(selector), options);

    /// <inheritdoc />
    public virtual Task<TEntity?> GetFirstOrDefaultAsync(
        Expression<Func<TEntity, bool>>? condition,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        GetFirstOrDefaultAsync(Matching(condition), options, cancellationToken);

    /// <inheritdoc />
    public virtual Task<TResult?> GetFirstOrDefaultAsync<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : class =>
        GetFirstOrDefaultAsync(Projecting(selector), options, cancellationToken);

    /// <inheritdoc />
    public virtual TEntity GetFirst(Expression<Func<TEntity, bool>>? condition, ReadOptions? options = null) =>
        GetFirst(Matching(condition), options);

    /// <inheritdoc />
    public virtual TResult GetFirst<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null)
        where TResult : class =>
        GetFirst(Projecting(selector), options);

    /// <inheritdoc />
    public virtual Task<TEntity> GetFirstAsync(
        Expression<Func<TEntity, bool>>? condition,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        GetFirstAsync(Matching(condition), options, cancellationToken);

    /// <inheritdoc />
    public virtual Task<TResult> GetFirstAsync<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : class =>
        GetFirstAsync(Projecting(selector), options, cancellationToken);

    /// <inheritdoc />
    public virtual TEntity? GetSingleOrDefault(
        Expression<Func<TEntity, bool>>? condition,
        ReadOptions? options = null) =>
        GetSingleOrDefault(Matching(condition), options);

    /// <inheritdoc />
    public virtual TResult? GetSingleOrDefault<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null)
        where TResult : class =>
        GetSingleOrDefault(Projecting(selector), options);

    /// <inheritdoc />
    public virtual Task<TEntity?> GetSingleOrDefaultAsync(
        Expression<Func<TEntity, bool>>? condition,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        GetSingleOrDefaultAsync(Matching(condition), options, cancellationToken);

    /// <inheritdoc />
    public virtual Task<TResult?> GetSingleOrDefaultAsync<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : class =>
        GetSingleOrDefaultAsync(Projecting(selector), options, cancellationToken);

    /// <inheritdoc />
    public virtual TEntity GetSingle(Expression<Func<TEntity, bool>>? condition, ReadOptions? options = null) =>
        GetSingle(Matching(condition), options);

    /// <inheritdoc />
    public virtual TResult GetSingle<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null)
        where TResult : class =>
        GetSingle(Projecting(selector), options);

    /// <inheritdoc />
    public virtual Task<TEntity> GetSingleAsync(
        Expression<Func<TEntity, bool>>? condition,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        GetSingleAsync(Matching(condition), options, cancellationToken);

    /// <inheritdoc />
    public virtual Task<TResult> GetSingleAsync<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : class =>
        GetSingleAsync(Projecting(selector), options, cancellationToken);

    /// <inheritdoc />
    public virtual IEnumerable<TEntity> GetAll(
        Expression<Func<TEntity, bool>>? condition,
        ReadOptions? options = null) =>
        GetAll(Matching(condition), options);

    /// <inheritdoc />
    public virtual IEnumerable<TResult> GetAll<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null)
        where TResult : class =>
        GetAll(Projecting(selector), options);

    /// <inheritdoc />
    public virtual Task<IEnumerable<TEntity>> GetAllAsync(
        Expression<Func<TEntity, bool>>? condition,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        GetAllAsync(Matching(condition), options, cancellationToken);

    /// <inheritdoc />
    public virtual Task<IEnumerable<TResult>> GetAllAsync<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : class =>
        GetAllAsync(Projecting(selector), options, cancellationToken);

    /// <inheritdoc />
    public virtual Paged<TEntity> GetAllPaged(
        Expression<Func<TEntity, bool>>? condition,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null) =>
        GetAllPaged(Matching(condition), pageIndex, pageSize, options);

    /// <inheritdoc />
    public virtual Paged<TResult> GetAllPaged<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null)
        where TResult : class =>
        GetAllPaged(Projecting(selector), pageIndex, pageSize, options);

    /// <inheritdoc />
    public virtual Task<Paged<TEntity>> GetAllPagedAsync(
        Expression<Func<TEntity, bool>>? condition,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        GetAllPagedAsync(Matching(condition), pageIndex, pageSize, options, cancellationToken);

    /// <inheritdoc />
    /// <remarks>Like the other paged reads, it reports a <see langword="null"/> selector through the task.</remarks>
    public virtual async Task<Paged<TResult>> GetAllPagedAsync<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : class =>
        await GetAllPagedAsync(Projecting(selector), pageIndex, pageSize, options, cancellationToken);

    // Builder reads. They are not virtual: they forward to the specification reads, which subclasses override.

    /// <inheritdoc />
    public bool Any(Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build, ReadOptions? options = null) =>
        Any(Build(build), options);

    /// <inheritdoc />
    public Task<bool> AnyAsync(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        AnyAsync(Build(build), options, cancellationToken);

    /// <inheritdoc />
    public int Count(Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build, ReadOptions? options = null) =>
        Count(Build(build), options);

    /// <inheritdoc />
    public Task<int> CountAsync(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        CountAsync(Build(build), options, cancellationToken);

    /// <inheritdoc />
    public TEntity? GetFirstOrDefault(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        GetFirstOrDefault(Build(build), options);

    /// <inheritdoc />
    public TResult? GetFirstOrDefault<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        ReadOptions? options = null) =>
        GetFirstOrDefault(Build(build), options);

    /// <inheritdoc />
    public Task<TEntity?> GetFirstOrDefaultAsync(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        GetFirstOrDefaultAsync(Build(build), options, cancellationToken);

    /// <inheritdoc />
    public Task<TResult?> GetFirstOrDefaultAsync<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        GetFirstOrDefaultAsync(Build(build), options, cancellationToken);

    /// <inheritdoc />
    public TEntity GetFirst(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        GetFirst(Build(build), options);

    /// <inheritdoc />
    public TResult GetFirst<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        ReadOptions? options = null) =>
        GetFirst(Build(build), options);

    /// <inheritdoc />
    public Task<TEntity> GetFirstAsync(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        GetFirstAsync(Build(build), options, cancellationToken);

    /// <inheritdoc />
    public Task<TResult> GetFirstAsync<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        GetFirstAsync(Build(build), options, cancellationToken);

    /// <inheritdoc />
    public TEntity? GetSingleOrDefault(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        GetSingleOrDefault(Build(build), options);

    /// <inheritdoc />
    public TResult? GetSingleOrDefault<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        ReadOptions? options = null) =>
        GetSingleOrDefault(Build(build), options);

    /// <inheritdoc />
    public Task<TEntity?> GetSingleOrDefaultAsync(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        GetSingleOrDefaultAsync(Build(build), options, cancellationToken);

    /// <inheritdoc />
    public Task<TResult?> GetSingleOrDefaultAsync<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        GetSingleOrDefaultAsync(Build(build), options, cancellationToken);

    /// <inheritdoc />
    public TEntity GetSingle(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        GetSingle(Build(build), options);

    /// <inheritdoc />
    public TResult GetSingle<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        ReadOptions? options = null) =>
        GetSingle(Build(build), options);

    /// <inheritdoc />
    public Task<TEntity> GetSingleAsync(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        GetSingleAsync(Build(build), options, cancellationToken);

    /// <inheritdoc />
    public Task<TResult> GetSingleAsync<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        GetSingleAsync(Build(build), options, cancellationToken);

    /// <inheritdoc />
    public IEnumerable<TEntity> GetAll(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        GetAll(Build(build), options);

    /// <inheritdoc />
    public IEnumerable<TResult> GetAll<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        ReadOptions? options = null) =>
        GetAll(Build(build), options);

    /// <inheritdoc />
    public Task<IEnumerable<TEntity>> GetAllAsync(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        GetAllAsync(Build(build), options, cancellationToken);

    /// <inheritdoc />
    public Task<IEnumerable<TResult>> GetAllAsync<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        GetAllAsync(Build(build), options, cancellationToken);

    /// <inheritdoc />
    public Paged<TEntity> GetAllPaged(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null) =>
        GetAllPaged(Build(build), pageIndex, pageSize, options);

    /// <inheritdoc />
    public Paged<TResult> GetAllPaged<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null) =>
        GetAllPaged(Build(build), pageIndex, pageSize, options);

    /// <inheritdoc />
    public Task<Paged<TEntity>> GetAllPagedAsync(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        GetAllPagedAsync(Build(build), pageIndex, pageSize, options, cancellationToken);

    /// <inheritdoc />
    public Task<Paged<TResult>> GetAllPagedAsync<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        GetAllPagedAsync(Build(build), pageIndex, pageSize, options, cancellationToken);

    // Shared helpers, for providers' own read methods too.

    /// <summary>
    /// The specification of a condition read: the condition as its criteria, or every entity for
    /// <see langword="null"/>.
    /// </summary>
    /// <param name="condition">The condition, or <see langword="null"/> for every entity.</param>
    /// <returns>The specification, without an order.</returns>
    protected static Specification<TEntity> Matching(Expression<Func<TEntity, bool>>? condition) => new(condition);

    /// <summary>
    /// The specification of a selector read: every entity, projected.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="selector">The projection.</param>
    /// <returns>The projecting specification, without criteria or an order.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="selector"/> is null.</exception>
    protected static Specification<TEntity, TResult> Projecting<TResult>(Expression<Func<TEntity, TResult>> selector) =>
        new(selector);

    /// <summary>
    /// Runs the lambda of a builder read once, against a fresh <see cref="SpecificationBuilder{TEntity}"/>.
    /// </summary>
    /// <typeparam name="TSpecification">The type of specification the lambda builds.</typeparam>
    /// <param name="build">The lambda.</param>
    /// <returns>The specification the lambda returned.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="build"/> is null, or returns null.</exception>
    protected static TSpecification Build<TSpecification>(Func<SpecificationBuilder<TEntity>, TSpecification> build)
        where TSpecification : Specification<TEntity>
    {
        ArgumentNullException.ThrowIfNull(build);

        // A null result would otherwise read as "no specification", that is every entity.
        return build(default) ?? throw new ArgumentNullException(
            nameof(build),
            "The specification builder returned null. Return spec.All() to read every entity.");
    }

    /// <summary>
    /// The criterion of an id read: the entity with identifier <paramref name="id"/>.
    /// </summary>
    /// <param name="id">The identifier.</param>
    /// <returns>The criterion.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="id"/> is null.</exception>
    protected static Expression<Func<TEntity, bool>> ById(TKey id)
    {
        ArgumentNullException.ThrowIfNull(id);

        return e => id.Equals(e.Id);
    }

    /// <summary>
    /// The criterion of a multi-id read: the entities whose identifier is in <paramref name="ids"/>. A collection,
    /// so that providers can translate it to <c>IN</c>.
    /// </summary>
    /// <param name="ids">The identifiers.</param>
    /// <returns>The criterion.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="ids"/> is null.</exception>
    protected static Expression<Func<TEntity, bool>> ByIds(ICollection<TKey> ids)
    {
        ArgumentNullException.ThrowIfNull(ids);

        return e => ids.Contains(e.Id);
    }

    private static Specification<TEntity> WithId(TKey id) => new(ById(id));

    private static Specification<TEntity, TResult> WithId<TResult>(TKey id, Expression<Func<TEntity, TResult>> selector) =>
        new(selector, ById(id));

    private static Specification<TEntity> WithIds(ICollection<TKey> ids) => new(ByIds(ids));

    private static Specification<TEntity, TResult> WithIds<TResult>(
        ICollection<TKey> ids,
        Expression<Func<TEntity, TResult>> selector) =>
        new(selector, ByIds(ids));

    /// <summary>
    /// Reads <paramref name="ids"/> once, so a lazy sequence is not enumerated again by the query.
    /// </summary>
    private static ICollection<TKey> ToCollection(IEnumerable<TKey> ids)
    {
        ArgumentNullException.ThrowIfNull(ids);

        return ids as ICollection<TKey> ?? ids.ToList();
    }

    private static Task<IEnumerable<T>> NoResults<T>() => Task.FromResult<IEnumerable<T>>([]);
}
