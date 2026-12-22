using RapidRepo.Dtos;
using System.Linq.Expressions;

namespace RapidRepo.Repositories;

// Numeric aggregates: Sum.
// The specification forms are virtual and throw NotSupportedException until a provider overrides them, so providers
// written before 10.2 keep compiling. The builder forms forward to them.
public abstract partial class ReadOnlyRepositoryBase<TEntity, TKey>
{
    /// <inheritdoc />
    public virtual int Sum(
        Expression<Func<TEntity, int>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc />
    public int Sum(
        Expression<Func<TEntity, int>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Sum(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<int> SumAsync(
        Expression<Func<TEntity, int>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc />
    public Task<int> SumAsync(
        Expression<Func<TEntity, int>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual int? Sum(
        Expression<Func<TEntity, int?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc />
    public int? Sum(
        Expression<Func<TEntity, int?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Sum(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<int?> SumAsync(
        Expression<Func<TEntity, int?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc />
    public Task<int?> SumAsync(
        Expression<Func<TEntity, int?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual long Sum(
        Expression<Func<TEntity, long>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc />
    public long Sum(
        Expression<Func<TEntity, long>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Sum(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<long> SumAsync(
        Expression<Func<TEntity, long>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc />
    public Task<long> SumAsync(
        Expression<Func<TEntity, long>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual long? Sum(
        Expression<Func<TEntity, long?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc />
    public long? Sum(
        Expression<Func<TEntity, long?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Sum(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<long?> SumAsync(
        Expression<Func<TEntity, long?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc />
    public Task<long?> SumAsync(
        Expression<Func<TEntity, long?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual float Sum(
        Expression<Func<TEntity, float>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc />
    public float Sum(
        Expression<Func<TEntity, float>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Sum(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<float> SumAsync(
        Expression<Func<TEntity, float>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc />
    public Task<float> SumAsync(
        Expression<Func<TEntity, float>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual float? Sum(
        Expression<Func<TEntity, float?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc />
    public float? Sum(
        Expression<Func<TEntity, float?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Sum(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<float?> SumAsync(
        Expression<Func<TEntity, float?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc />
    public Task<float?> SumAsync(
        Expression<Func<TEntity, float?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual double Sum(
        Expression<Func<TEntity, double>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc />
    public double Sum(
        Expression<Func<TEntity, double>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Sum(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<double> SumAsync(
        Expression<Func<TEntity, double>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc />
    public Task<double> SumAsync(
        Expression<Func<TEntity, double>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual double? Sum(
        Expression<Func<TEntity, double?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc />
    public double? Sum(
        Expression<Func<TEntity, double?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Sum(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<double?> SumAsync(
        Expression<Func<TEntity, double?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc />
    public Task<double?> SumAsync(
        Expression<Func<TEntity, double?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual decimal Sum(
        Expression<Func<TEntity, decimal>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc />
    public decimal Sum(
        Expression<Func<TEntity, decimal>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Sum(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<decimal> SumAsync(
        Expression<Func<TEntity, decimal>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc />
    public Task<decimal> SumAsync(
        Expression<Func<TEntity, decimal>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual decimal? Sum(
        Expression<Func<TEntity, decimal?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc />
    public decimal? Sum(
        Expression<Func<TEntity, decimal?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Sum(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<decimal?> SumAsync(
        Expression<Func<TEntity, decimal?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc />
    public Task<decimal?> SumAsync(
        Expression<Func<TEntity, decimal?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);
}
