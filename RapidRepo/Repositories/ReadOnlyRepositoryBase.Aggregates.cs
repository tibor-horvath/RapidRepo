using System.Linq.Expressions;

namespace RapidRepo.Repositories;

// Aggregates: Max and Min. The specification forms are the provider's; the others forward to them.
public abstract partial class ReadOnlyRepositoryBase<TEntity, TKey>
{
    /// <inheritdoc />
    public abstract TValue Max<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null);

    /// <inheritdoc />
    public abstract Task<TValue> MaxAsync<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc />
    public TValue Max<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Max(Require(selector), Build(build), options);

    /// <inheritdoc />
    public Task<TValue> MaxAsync<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        MaxAsync(Require(selector), Build(build), options, cancellationToken);

    /// <inheritdoc />
    public abstract TValue Min<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null);

    /// <inheritdoc />
    public abstract Task<TValue> MinAsync<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc />
    public TValue Min<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Min(Require(selector), Build(build), options);

    /// <inheritdoc />
    public Task<TValue> MinAsync<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        MinAsync(Require(selector), Build(build), options, cancellationToken);

    /// <summary>
    /// Checks the selector of an aggregate before its builder runs, so a <see langword="null"/> selector fails first.
    /// </summary>
    private static Expression<Func<TEntity, TValue>> Require<TValue>(Expression<Func<TEntity, TValue>> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);
        return selector;
    }
}
