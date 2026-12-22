using RapidRepo.Dtos;
using System.Linq.Expressions;

namespace RapidRepo.Repositories;

// Grouped aggregates: CountBy and SumBy.
// The specification forms are virtual and throw NotSupportedException until a provider overrides them, so providers
// written before 10.2 keep compiling. The builder forms forward to them.
public abstract partial class ReadOnlyRepositoryBase<TEntity, TKey>
{
    /// <inheritdoc />
    public virtual IReadOnlyList<Group<TGroupKey, long>> CountBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(CountBy));

    /// <inheritdoc />
    public IReadOnlyList<Group<TGroupKey, long>> CountBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        CountBy(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<IReadOnlyList<Group<TGroupKey, long>>> CountByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(CountBy));

    /// <inheritdoc />
    public Task<IReadOnlyList<Group<TGroupKey, long>>> CountByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        CountByAsync(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual IReadOnlyList<Group<TGroupKey, int>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, int>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc />
    public IReadOnlyList<Group<TGroupKey, int>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, int>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        SumBy(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<IReadOnlyList<Group<TGroupKey, int>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, int>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc />
    public Task<IReadOnlyList<Group<TGroupKey, int>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, int>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumByAsync(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual IReadOnlyList<Group<TGroupKey, int?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, int?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc />
    public IReadOnlyList<Group<TGroupKey, int?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, int?>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        SumBy(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<IReadOnlyList<Group<TGroupKey, int?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, int?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc />
    public Task<IReadOnlyList<Group<TGroupKey, int?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, int?>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumByAsync(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual IReadOnlyList<Group<TGroupKey, long>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, long>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc />
    public IReadOnlyList<Group<TGroupKey, long>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, long>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        SumBy(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<IReadOnlyList<Group<TGroupKey, long>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, long>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc />
    public Task<IReadOnlyList<Group<TGroupKey, long>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, long>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumByAsync(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual IReadOnlyList<Group<TGroupKey, long?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, long?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc />
    public IReadOnlyList<Group<TGroupKey, long?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, long?>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        SumBy(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<IReadOnlyList<Group<TGroupKey, long?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, long?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc />
    public Task<IReadOnlyList<Group<TGroupKey, long?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, long?>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumByAsync(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual IReadOnlyList<Group<TGroupKey, float>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, float>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc />
    public IReadOnlyList<Group<TGroupKey, float>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, float>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        SumBy(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<IReadOnlyList<Group<TGroupKey, float>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, float>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc />
    public Task<IReadOnlyList<Group<TGroupKey, float>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, float>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumByAsync(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual IReadOnlyList<Group<TGroupKey, float?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, float?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc />
    public IReadOnlyList<Group<TGroupKey, float?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, float?>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        SumBy(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<IReadOnlyList<Group<TGroupKey, float?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, float?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc />
    public Task<IReadOnlyList<Group<TGroupKey, float?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, float?>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumByAsync(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual IReadOnlyList<Group<TGroupKey, double>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, double>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc />
    public IReadOnlyList<Group<TGroupKey, double>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, double>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        SumBy(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<IReadOnlyList<Group<TGroupKey, double>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, double>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc />
    public Task<IReadOnlyList<Group<TGroupKey, double>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, double>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumByAsync(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual IReadOnlyList<Group<TGroupKey, double?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, double?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc />
    public IReadOnlyList<Group<TGroupKey, double?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, double?>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        SumBy(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<IReadOnlyList<Group<TGroupKey, double?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, double?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc />
    public Task<IReadOnlyList<Group<TGroupKey, double?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, double?>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumByAsync(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual IReadOnlyList<Group<TGroupKey, decimal>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, decimal>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc />
    public IReadOnlyList<Group<TGroupKey, decimal>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, decimal>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        SumBy(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<IReadOnlyList<Group<TGroupKey, decimal>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, decimal>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc />
    public Task<IReadOnlyList<Group<TGroupKey, decimal>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, decimal>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumByAsync(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc />
    public virtual IReadOnlyList<Group<TGroupKey, decimal?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, decimal?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc />
    public IReadOnlyList<Group<TGroupKey, decimal?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, decimal?>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        SumBy(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc />
    public virtual Task<IReadOnlyList<Group<TGroupKey, decimal?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, decimal?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc />
    public Task<IReadOnlyList<Group<TGroupKey, decimal?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, decimal?>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumByAsync(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);
}
