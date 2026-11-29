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
public abstract class EfReadOnlyRepository<TEntity, TId>(DbContext dbContext) : IEfReadOnlyRepository<TEntity, TId>
    where TEntity : BaseEntity<TId>
    where TId : notnull
{
    /// <summary>
    /// The order paging falls back to without a sort order, so pages are stable. <see cref="EfReadOptions{TEntity}.OrderBy"/>
    /// still takes precedence over it.
    /// </summary>
    private static readonly SortOrder<TEntity> PageOrder = Paging.DefaultOrder<TEntity, TId>();

    /// <summary>
    /// Gets the <see cref="DbContext"/> the repository reads from and stages changes in.
    /// </summary>
    protected DbContext DbContext { get; } = dbContext ?? throw new ArgumentNullException(nameof(dbContext));

    /// <inheritdoc />
    public virtual IQueryable<TEntity> Query(EfReadOptions<TEntity>? options = null) => Read(options: options);

    /// <inheritdoc />
    public virtual bool ExistsById(TId id, ReadOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(id);

        return Untracked(options: options).Any(ById(id));
    }

    /// <inheritdoc />
    public virtual Task<bool> ExistsByIdAsync(
        TId id,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(id);

        return Untracked(options: options).AnyAsync(ById(id), cancellationToken);
    }

    /// <inheritdoc />
    public virtual bool Any(Expression<Func<TEntity, bool>> condition, ReadOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(condition);

        return Untracked(options: options).Any(condition);
    }

    /// <inheritdoc />
    public virtual Task<bool> AnyAsync(
        Expression<Func<TEntity, bool>> condition,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(condition);

        return Untracked(options: options).AnyAsync(condition, cancellationToken);
    }

    /// <inheritdoc />
    public virtual int Count(Expression<Func<TEntity, bool>>? condition = null, ReadOptions? options = null) =>
        Untracked(condition, options: options).Count();

    /// <inheritdoc />
    public virtual Task<int> CountAsync(
        Expression<Func<TEntity, bool>>? condition = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Untracked(condition, options: options).CountAsync(cancellationToken);

    /// <inheritdoc />
    public virtual TEntity? GetById(TId id, ReadOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(id);

        return Read(options: options).FirstOrDefault(ById(id));
    }

    /// <inheritdoc />
    public virtual TResult? GetById<TResult>(
        TId id,
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(selector);

        return Untracked(ById(id), options: options).Select(selector).FirstOrDefault();
    }

    /// <inheritdoc />
    public virtual Task<TEntity?> GetByIdAsync(
        TId id,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(id);

        return Read(options: options).FirstOrDefaultAsync(ById(id), cancellationToken);
    }

    /// <inheritdoc />
    public virtual Task<TResult?> GetByIdAsync<TResult>(
        TId id,
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(selector);

        return Untracked(ById(id), options: options).Select(selector).FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public virtual IEnumerable<TEntity> GetByIds(IEnumerable<TId> ids, ReadOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(ids);

        var idList = ids as ICollection<TId> ?? ids.ToList();
        if (idList.Count == 0) return [];

        return Read(ByIds(idList), options: options).ToList();
    }

    /// <inheritdoc />
    public virtual IEnumerable<TResult> GetByIds<TResult>(
        IEnumerable<TId> ids,
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(ids);
        ArgumentNullException.ThrowIfNull(selector);

        var idList = ids as ICollection<TId> ?? ids.ToList();
        if (idList.Count == 0) return [];

        return Untracked(ByIds(idList), options: options).Select(selector).ToList();
    }

    /// <inheritdoc />
    public virtual async Task<IEnumerable<TEntity>> GetByIdsAsync(
        IEnumerable<TId> ids,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);

        var idList = ids as ICollection<TId> ?? ids.ToList();
        if (idList.Count == 0) return [];

        return await Read(ByIds(idList), options: options).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public virtual async Task<IEnumerable<TResult>> GetByIdsAsync<TResult>(
        IEnumerable<TId> ids,
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        ArgumentNullException.ThrowIfNull(selector);

        var idList = ids as ICollection<TId> ?? ids.ToList();
        if (idList.Count == 0) return [];

        return await Untracked(ByIds(idList), options: options).Select(selector).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public virtual TEntity? GetFirstOrDefault(
        Expression<Func<TEntity, bool>>? condition = null,
        SortOrder<TEntity>? orderBy = null,
        ReadOptions? options = null) =>
        Read(condition, orderBy, options).FirstOrDefault();

    /// <inheritdoc />
    public virtual TResult? GetFirstOrDefault<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        Expression<Func<TEntity, bool>>? condition = null,
        SortOrder<TEntity>? orderBy = null,
        ReadOptions? options = null)
        where TResult : class
    {
        ArgumentNullException.ThrowIfNull(selector);

        return Untracked(condition, orderBy, options).Select(selector).FirstOrDefault();
    }

    /// <inheritdoc />
    public virtual Task<TEntity?> GetFirstOrDefaultAsync(
        Expression<Func<TEntity, bool>>? condition = null,
        SortOrder<TEntity>? orderBy = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Read(condition, orderBy, options).FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public virtual Task<TResult?> GetFirstOrDefaultAsync<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        Expression<Func<TEntity, bool>>? condition = null,
        SortOrder<TEntity>? orderBy = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : class
    {
        ArgumentNullException.ThrowIfNull(selector);

        return Untracked(condition, orderBy, options).Select(selector).FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public virtual TEntity GetFirst(
        Expression<Func<TEntity, bool>>? condition = null,
        SortOrder<TEntity>? orderBy = null,
        ReadOptions? options = null) =>
        Read(condition, orderBy, options).First();

    /// <inheritdoc />
    public virtual TResult GetFirst<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        Expression<Func<TEntity, bool>>? condition = null,
        SortOrder<TEntity>? orderBy = null,
        ReadOptions? options = null)
        where TResult : class
    {
        ArgumentNullException.ThrowIfNull(selector);

        return Untracked(condition, orderBy, options).Select(selector).First();
    }

    /// <inheritdoc />
    public virtual Task<TEntity> GetFirstAsync(
        Expression<Func<TEntity, bool>>? condition = null,
        SortOrder<TEntity>? orderBy = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Read(condition, orderBy, options).FirstAsync(cancellationToken);

    /// <inheritdoc />
    public virtual Task<TResult> GetFirstAsync<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        Expression<Func<TEntity, bool>>? condition = null,
        SortOrder<TEntity>? orderBy = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : class
    {
        ArgumentNullException.ThrowIfNull(selector);

        return Untracked(condition, orderBy, options).Select(selector).FirstAsync(cancellationToken);
    }

    /// <inheritdoc />
    public virtual TEntity? GetSingleOrDefault(
        Expression<Func<TEntity, bool>>? condition = null,
        ReadOptions? options = null) =>
        Read(condition, options: options).SingleOrDefault();

    /// <inheritdoc />
    public virtual TResult? GetSingleOrDefault<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        Expression<Func<TEntity, bool>>? condition = null,
        ReadOptions? options = null)
        where TResult : class
    {
        ArgumentNullException.ThrowIfNull(selector);

        return Untracked(condition, options: options).Select(selector).SingleOrDefault();
    }

    /// <inheritdoc />
    public virtual Task<TEntity?> GetSingleOrDefaultAsync(
        Expression<Func<TEntity, bool>>? condition = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Read(condition, options: options).SingleOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public virtual Task<TResult?> GetSingleOrDefaultAsync<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        Expression<Func<TEntity, bool>>? condition = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : class
    {
        ArgumentNullException.ThrowIfNull(selector);

        return Untracked(condition, options: options).Select(selector).SingleOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public virtual TEntity GetSingle(
        Expression<Func<TEntity, bool>>? condition = null,
        ReadOptions? options = null) =>
        Read(condition, options: options).Single();

    /// <inheritdoc />
    public virtual TResult GetSingle<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        Expression<Func<TEntity, bool>>? condition = null,
        ReadOptions? options = null)
        where TResult : class
    {
        ArgumentNullException.ThrowIfNull(selector);

        return Untracked(condition, options: options).Select(selector).Single();
    }

    /// <inheritdoc />
    public virtual Task<TEntity> GetSingleAsync(
        Expression<Func<TEntity, bool>>? condition = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Read(condition, options: options).SingleAsync(cancellationToken);

    /// <inheritdoc />
    public virtual Task<TResult> GetSingleAsync<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        Expression<Func<TEntity, bool>>? condition = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : class
    {
        ArgumentNullException.ThrowIfNull(selector);

        return Untracked(condition, options: options).Select(selector).SingleAsync(cancellationToken);
    }

    /// <inheritdoc />
    public virtual IEnumerable<TEntity> GetAll(
        Expression<Func<TEntity, bool>>? condition = null,
        SortOrder<TEntity>? orderBy = null,
        ReadOptions? options = null) =>
        Read(condition, orderBy, options).ToList();

    /// <inheritdoc />
    public virtual IEnumerable<TResult> GetAll<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        Expression<Func<TEntity, bool>>? condition = null,
        SortOrder<TEntity>? orderBy = null,
        ReadOptions? options = null)
        where TResult : class
    {
        ArgumentNullException.ThrowIfNull(selector);

        return Untracked(condition, orderBy, options).Select(selector).ToList();
    }

    /// <inheritdoc />
    public virtual async Task<IEnumerable<TEntity>> GetAllAsync(
        Expression<Func<TEntity, bool>>? condition = null,
        SortOrder<TEntity>? orderBy = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        await Read(condition, orderBy, options).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public virtual async Task<IEnumerable<TResult>> GetAllAsync<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        Expression<Func<TEntity, bool>>? condition = null,
        SortOrder<TEntity>? orderBy = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : class
    {
        ArgumentNullException.ThrowIfNull(selector);

        return await Untracked(condition, orderBy, options).Select(selector).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public virtual Paged<TEntity> GetAllPaged(
        Expression<Func<TEntity, bool>>? condition = null,
        SortOrder<TEntity>? orderBy = null,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null)
    {
        Paging.EnsureValid(pageIndex, pageSize);

        var query = Read(condition, orderBy ?? PageOrder, options);

        return Paging.ToPage(query.Count(), Page(query, pageIndex, pageSize).ToList(), pageIndex, pageSize);
    }

    /// <inheritdoc />
    public virtual Paged<TResult> GetAllPaged<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        Expression<Func<TEntity, bool>>? condition = null,
        SortOrder<TEntity>? orderBy = null,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null)
        where TResult : class
    {
        ArgumentNullException.ThrowIfNull(selector);
        Paging.EnsureValid(pageIndex, pageSize);

        var query = Untracked(condition, orderBy ?? PageOrder, options);

        return Paging.ToPage(query.Count(), Page(query.Select(selector), pageIndex, pageSize).ToList(), pageIndex, pageSize);
    }

    /// <inheritdoc />
    public virtual async Task<Paged<TEntity>> GetAllPagedAsync(
        Expression<Func<TEntity, bool>>? condition = null,
        SortOrder<TEntity>? orderBy = null,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Paging.EnsureValid(pageIndex, pageSize);

        var query = Read(condition, orderBy ?? PageOrder, options);
        var totalCount = await query.CountAsync(cancellationToken);
        var results = await Page(query, pageIndex, pageSize).ToListAsync(cancellationToken);

        return Paging.ToPage(totalCount, results, pageIndex, pageSize);
    }

    /// <inheritdoc />
    public virtual async Task<Paged<TResult>> GetAllPagedAsync<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        Expression<Func<TEntity, bool>>? condition = null,
        SortOrder<TEntity>? orderBy = null,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : class
    {
        ArgumentNullException.ThrowIfNull(selector);
        Paging.EnsureValid(pageIndex, pageSize);

        var query = Untracked(condition, orderBy ?? PageOrder, options);
        var totalCount = await query.CountAsync(cancellationToken);
        var results = await Page(query.Select(selector), pageIndex, pageSize).ToListAsync(cancellationToken);

        return Paging.ToPage(totalCount, results, pageIndex, pageSize);
    }

    /// <inheritdoc />
    public virtual bool Any(Specification<TEntity> specification, ReadOptions? options = null) =>
        ReadSpecification(specification, options, ordered: false, allowTracking: false).Any();

    /// <inheritdoc />
    public virtual Task<bool> AnyAsync(
        Specification<TEntity> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ReadSpecification(specification, options, ordered: false, allowTracking: false).AnyAsync(cancellationToken);

    /// <inheritdoc />
    public virtual int Count(Specification<TEntity> specification, ReadOptions? options = null) =>
        ReadSpecification(specification, options, ordered: false, allowTracking: false).Count();

    /// <inheritdoc />
    public virtual Task<int> CountAsync(
        Specification<TEntity> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ReadSpecification(specification, options, ordered: false, allowTracking: false).CountAsync(cancellationToken);

    /// <inheritdoc />
    public virtual TEntity? GetFirstOrDefault(Specification<TEntity> specification, ReadOptions? options = null) =>
        ReadSpecification(specification, options).FirstOrDefault();

    /// <inheritdoc />
    public virtual TResult? GetFirstOrDefault<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null)
        where TResult : class =>
        Project(specification, options).FirstOrDefault();

    /// <inheritdoc />
    public virtual Task<TEntity?> GetFirstOrDefaultAsync(
        Specification<TEntity> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ReadSpecification(specification, options).FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public virtual Task<TResult?> GetFirstOrDefaultAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : class =>
        Project(specification, options).FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public virtual TEntity GetFirst(Specification<TEntity> specification, ReadOptions? options = null) =>
        ReadSpecification(specification, options).First();

    /// <inheritdoc />
    public virtual TResult GetFirst<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null)
        where TResult : class =>
        Project(specification, options).First();

    /// <inheritdoc />
    public virtual Task<TEntity> GetFirstAsync(
        Specification<TEntity> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ReadSpecification(specification, options).FirstAsync(cancellationToken);

    /// <inheritdoc />
    public virtual Task<TResult> GetFirstAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : class =>
        Project(specification, options).FirstAsync(cancellationToken);

    /// <inheritdoc />
    public virtual TEntity? GetSingleOrDefault(Specification<TEntity> specification, ReadOptions? options = null) =>
        ReadSpecification(specification, options, ordered: false).SingleOrDefault();

    /// <inheritdoc />
    public virtual TResult? GetSingleOrDefault<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null)
        where TResult : class =>
        Project(specification, options, ordered: false).SingleOrDefault();

    /// <inheritdoc />
    public virtual Task<TEntity?> GetSingleOrDefaultAsync(
        Specification<TEntity> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ReadSpecification(specification, options, ordered: false).SingleOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public virtual Task<TResult?> GetSingleOrDefaultAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : class =>
        Project(specification, options, ordered: false).SingleOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public virtual TEntity GetSingle(Specification<TEntity> specification, ReadOptions? options = null) =>
        ReadSpecification(specification, options, ordered: false).Single();

    /// <inheritdoc />
    public virtual TResult GetSingle<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null)
        where TResult : class =>
        Project(specification, options, ordered: false).Single();

    /// <inheritdoc />
    public virtual Task<TEntity> GetSingleAsync(
        Specification<TEntity> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ReadSpecification(specification, options, ordered: false).SingleAsync(cancellationToken);

    /// <inheritdoc />
    public virtual Task<TResult> GetSingleAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : class =>
        Project(specification, options, ordered: false).SingleAsync(cancellationToken);

    /// <inheritdoc />
    public virtual IEnumerable<TEntity> GetAll(Specification<TEntity> specification, ReadOptions? options = null) =>
        ReadSpecification(specification, options).ToList();

    /// <inheritdoc />
    public virtual IEnumerable<TResult> GetAll<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null)
        where TResult : class =>
        Project(specification, options).ToList();

    /// <inheritdoc />
    public virtual async Task<IEnumerable<TEntity>> GetAllAsync(
        Specification<TEntity> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        await ReadSpecification(specification, options).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public virtual async Task<IEnumerable<TResult>> GetAllAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : class =>
        await Project(specification, options).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public virtual Paged<TEntity> GetAllPaged(
        Specification<TEntity> specification,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null)
    {
        Paging.EnsureValid(pageIndex, pageSize);

        var query = ReadSpecification(specification, options, fallbackOrder: PageOrder);

        return Paging.ToPage(query.Count(), Page(query, pageIndex, pageSize).ToList(), pageIndex, pageSize);
    }

    /// <inheritdoc />
    public virtual Paged<TResult> GetAllPaged<TResult>(
        Specification<TEntity, TResult> specification,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null)
        where TResult : class
    {
        Paging.EnsureValid(pageIndex, pageSize);

        var query = ReadSpecification(specification, options, allowTracking: false, fallbackOrder: PageOrder);
        var totalCount = query.Count();
        var results = Page(query.Select(specification.Selector), pageIndex, pageSize).ToList();

        return Paging.ToPage(totalCount, results, pageIndex, pageSize);
    }

    /// <inheritdoc />
    public virtual async Task<Paged<TEntity>> GetAllPagedAsync(
        Specification<TEntity> specification,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Paging.EnsureValid(pageIndex, pageSize);

        var query = ReadSpecification(specification, options, fallbackOrder: PageOrder);
        var totalCount = await query.CountAsync(cancellationToken);
        var results = await Page(query, pageIndex, pageSize).ToListAsync(cancellationToken);

        return Paging.ToPage(totalCount, results, pageIndex, pageSize);
    }

    /// <inheritdoc />
    public virtual async Task<Paged<TResult>> GetAllPagedAsync<TResult>(
        Specification<TEntity, TResult> specification,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : class
    {
        Paging.EnsureValid(pageIndex, pageSize);

        var query = ReadSpecification(specification, options, allowTracking: false, fallbackOrder: PageOrder);
        var totalCount = await query.CountAsync(cancellationToken);
        var results = await Page(query.Select(specification.Selector), pageIndex, pageSize).ToListAsync(cancellationToken);

        return Paging.ToPage(totalCount, results, pageIndex, pageSize);
    }

    // Builder reads. They are not virtual: they forward to the specification overloads above, which subclasses
    // override. The class declares them because default interface members are not visible on class-typed receivers.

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
        ReadOptions? options = null)
        where TResult : class =>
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
        CancellationToken cancellationToken = default)
        where TResult : class =>
        GetFirstOrDefaultAsync(Build(build), options, cancellationToken);

    /// <inheritdoc />
    public TEntity GetFirst(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        GetFirst(Build(build), options);

    /// <inheritdoc />
    public TResult GetFirst<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        ReadOptions? options = null)
        where TResult : class =>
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
        CancellationToken cancellationToken = default)
        where TResult : class =>
        GetFirstAsync(Build(build), options, cancellationToken);

    /// <inheritdoc />
    public TEntity? GetSingleOrDefault(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        GetSingleOrDefault(Build(build), options);

    /// <inheritdoc />
    public TResult? GetSingleOrDefault<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        ReadOptions? options = null)
        where TResult : class =>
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
        CancellationToken cancellationToken = default)
        where TResult : class =>
        GetSingleOrDefaultAsync(Build(build), options, cancellationToken);

    /// <inheritdoc />
    public TEntity GetSingle(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        GetSingle(Build(build), options);

    /// <inheritdoc />
    public TResult GetSingle<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        ReadOptions? options = null)
        where TResult : class =>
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
        CancellationToken cancellationToken = default)
        where TResult : class =>
        GetSingleAsync(Build(build), options, cancellationToken);

    /// <inheritdoc />
    public IEnumerable<TEntity> GetAll(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        GetAll(Build(build), options);

    /// <inheritdoc />
    public IEnumerable<TResult> GetAll<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        ReadOptions? options = null)
        where TResult : class =>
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
        CancellationToken cancellationToken = default)
        where TResult : class =>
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
        ReadOptions? options = null)
        where TResult : class =>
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
        CancellationToken cancellationToken = default)
        where TResult : class =>
        GetAllPagedAsync(Build(build), pageIndex, pageSize, options, cancellationToken);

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
    /// <exception cref="ArgumentException">
    /// Both the specification and <see cref="EfReadOptions{TEntity}"/> set an order.
    /// </exception>
    protected IQueryable<TEntity> BuildQuery(Specification<TEntity>? specification, ReadOptions? options = null) =>
        ReadSpecification(specification ?? AllEntities, options);

    /// <summary>
    /// Builds a queryable for <typeparamref name="TEntity"/> with the standard read pipeline applied.
    /// Use this in custom repository methods to avoid duplicating the option handling.
    /// </summary>
    /// <param name="condition">The filter, if any.</param>
    /// <param name="orderBy">The sort order, if any.</param>
    /// <param name="options">
    /// The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>. Pass
    /// <see cref="EfReadOptions{TEntity}"/> for includes, tracking and split queries.
    /// </param>
    /// <returns>The query.</returns>
    [Obsolete(ReadObsoletions.BuildQuery, DiagnosticId = ReadObsoletions.DiagnosticId, UrlFormat = ReadObsoletions.UrlFormat)]
    protected IQueryable<TEntity> BuildQuery(
        Expression<Func<TEntity, bool>>? condition = null,
        SortOrder<TEntity>? orderBy = null,
        ReadOptions? options = null) =>
        Read(condition, orderBy, options);

    /// <summary>
    /// Builds a tracking query, unless the options turn tracking off.
    /// </summary>
    private IQueryable<TEntity> Read(
        Expression<Func<TEntity, bool>>? condition = null,
        SortOrder<TEntity>? orderBy = null,
        ReadOptions? options = null) =>
        DbContext.Set<TEntity>().ApplyRead(condition, orderBy, options, context: DbContext);

    /// <summary>
    /// Builds the query of a specification read.
    /// </summary>
    /// <param name="specification">The specification.</param>
    /// <param name="options">The read options.</param>
    /// <param name="ordered">Whether the read depends on the order; counts, existence checks and single reads do not.</param>
    /// <param name="allowTracking"><see langword="false"/> for projections and aggregates.</param>
    /// <param name="fallbackOrder">The order to use when neither the specification nor the options give one.</param>
    private IQueryable<TEntity> ReadSpecification(
        Specification<TEntity> specification,
        ReadOptions? options,
        bool ordered = true,
        bool allowTracking = true,
        SortOrder<TEntity>? fallbackOrder = null)
    {
        ArgumentNullException.ThrowIfNull(specification);
        IQueryableExtensions.EnsureSingleOrder(specification.Order, options);

        var order = ordered ? specification.Order ?? fallbackOrder : null;

        return DbContext.Set<TEntity>()
            .ApplyRead(specification.Criteria, order, options, allowTracking, DbContext);
    }

    /// <summary>
    /// Builds the no-tracking, projected query of a specification read.
    /// </summary>
    private IQueryable<TResult> Project<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options,
        bool ordered = true)
        where TResult : class =>
        ReadSpecification(specification, options, ordered, allowTracking: false).Select(specification.Selector);

    private static readonly Specification<TEntity> AllEntities = new();

    /// <summary>
    /// Runs the lambda of a builder read once, against a fresh <see cref="SpecificationBuilder{TEntity}"/>.
    /// </summary>
    private static TSpecification Build<TSpecification>(Func<SpecificationBuilder<TEntity>, TSpecification> build)
        where TSpecification : Specification<TEntity>
    {
        ArgumentNullException.ThrowIfNull(build);

        return build(default);
    }

    /// <summary>
    /// Builds a no-tracking query, for projections and aggregates.
    /// </summary>
    private IQueryable<TEntity> Untracked(
        Expression<Func<TEntity, bool>>? condition = null,
        SortOrder<TEntity>? orderBy = null,
        ReadOptions? options = null) =>
        DbContext.Set<TEntity>().ApplyRead(condition, orderBy, options, allowTracking: false, context: DbContext);

    private static Expression<Func<TEntity, bool>> ById(TId id) => e => id.Equals(e.Id);

    private static Expression<Func<TEntity, bool>> ByIds(ICollection<TId> ids) => e => ids.Contains(e.Id);

    private static IQueryable<T> Page<T>(IQueryable<T> query, int pageIndex, int pageSize) =>
        query.Skip(Paging.Offset(pageIndex, pageSize)).Take(pageSize);
}
