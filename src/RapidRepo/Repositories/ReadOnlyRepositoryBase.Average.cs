using RapidRepo.Dtos;
using System.Linq.Expressions;

namespace RapidRepo.Repositories;

// Numeric aggregates: Average.
// The specification forms are virtual and throw NotSupportedException until a provider overrides them, so providers
// written before 10.2 keep compiling. The builder forms forward to them.
public abstract partial class ReadOnlyRepositoryBase<TEntity, TKey>
{
    /// <inheritdoc />
    public virtual double Average(
        Expression<Func<TEntity, int>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc />
    public double Average(
        Expression<Func<TEntity, int>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Average(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<double> AverageAsync(
        Expression<Func<TEntity, int>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc />
    public Task<double> AverageAsync(
        Expression<Func<TEntity, int>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        AverageAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual double? Average(
        Expression<Func<TEntity, int?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc />
    public double? Average(
        Expression<Func<TEntity, int?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Average(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<double?> AverageAsync(
        Expression<Func<TEntity, int?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc />
    public Task<double?> AverageAsync(
        Expression<Func<TEntity, int?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        AverageAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual double Average(
        Expression<Func<TEntity, long>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc />
    public double Average(
        Expression<Func<TEntity, long>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Average(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<double> AverageAsync(
        Expression<Func<TEntity, long>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc />
    public Task<double> AverageAsync(
        Expression<Func<TEntity, long>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        AverageAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual double? Average(
        Expression<Func<TEntity, long?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc />
    public double? Average(
        Expression<Func<TEntity, long?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Average(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<double?> AverageAsync(
        Expression<Func<TEntity, long?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc />
    public Task<double?> AverageAsync(
        Expression<Func<TEntity, long?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        AverageAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual float Average(
        Expression<Func<TEntity, float>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc />
    public float Average(
        Expression<Func<TEntity, float>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Average(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<float> AverageAsync(
        Expression<Func<TEntity, float>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc />
    public Task<float> AverageAsync(
        Expression<Func<TEntity, float>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        AverageAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual float? Average(
        Expression<Func<TEntity, float?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc />
    public float? Average(
        Expression<Func<TEntity, float?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Average(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<float?> AverageAsync(
        Expression<Func<TEntity, float?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc />
    public Task<float?> AverageAsync(
        Expression<Func<TEntity, float?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        AverageAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual double Average(
        Expression<Func<TEntity, double>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc />
    public double Average(
        Expression<Func<TEntity, double>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Average(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<double> AverageAsync(
        Expression<Func<TEntity, double>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc />
    public Task<double> AverageAsync(
        Expression<Func<TEntity, double>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        AverageAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual double? Average(
        Expression<Func<TEntity, double?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc />
    public double? Average(
        Expression<Func<TEntity, double?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Average(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<double?> AverageAsync(
        Expression<Func<TEntity, double?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc />
    public Task<double?> AverageAsync(
        Expression<Func<TEntity, double?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        AverageAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual decimal Average(
        Expression<Func<TEntity, decimal>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc />
    public decimal Average(
        Expression<Func<TEntity, decimal>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Average(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<decimal> AverageAsync(
        Expression<Func<TEntity, decimal>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc />
    public Task<decimal> AverageAsync(
        Expression<Func<TEntity, decimal>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        AverageAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual decimal? Average(
        Expression<Func<TEntity, decimal?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc />
    public decimal? Average(
        Expression<Func<TEntity, decimal?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Average(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<decimal?> AverageAsync(
        Expression<Func<TEntity, decimal?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc />
    public Task<decimal?> AverageAsync(
        Expression<Func<TEntity, decimal?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        AverageAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);
}
