using RapidRepo.Dtos;
using RapidRepo.Repositories;
using System.Linq.Expressions;

namespace RapidRepo.Testing;

// Numeric and grouped aggregates: Sum, Average, CountBy and SumBy, one overload per numeric type. They run over the
// rows the unit of work can see, after the same strict checks as the other reads, and compute what LINQ computes.
public partial class InMemoryRepository<TEntity, TKey>
{
    /// <inheritdoc />
    public override int Sum(
        Expression<Func<TEntity, int>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(selector, specification, options, nameof(Sum)).Sum();

    /// <inheritdoc />
    public override Task<int> SumAsync(
        Expression<Func<TEntity, int>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Sum(selector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override int? Sum(
        Expression<Func<TEntity, int?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(selector, specification, options, nameof(Sum)).Sum();

    /// <inheritdoc />
    public override Task<int?> SumAsync(
        Expression<Func<TEntity, int?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Sum(selector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override long Sum(
        Expression<Func<TEntity, long>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(selector, specification, options, nameof(Sum)).Sum();

    /// <inheritdoc />
    public override Task<long> SumAsync(
        Expression<Func<TEntity, long>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Sum(selector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override long? Sum(
        Expression<Func<TEntity, long?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(selector, specification, options, nameof(Sum)).Sum();

    /// <inheritdoc />
    public override Task<long?> SumAsync(
        Expression<Func<TEntity, long?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Sum(selector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override float Sum(
        Expression<Func<TEntity, float>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(selector, specification, options, nameof(Sum)).Sum();

    /// <inheritdoc />
    public override Task<float> SumAsync(
        Expression<Func<TEntity, float>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Sum(selector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override float? Sum(
        Expression<Func<TEntity, float?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(selector, specification, options, nameof(Sum)).Sum();

    /// <inheritdoc />
    public override Task<float?> SumAsync(
        Expression<Func<TEntity, float?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Sum(selector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override double Sum(
        Expression<Func<TEntity, double>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(selector, specification, options, nameof(Sum)).Sum();

    /// <inheritdoc />
    public override Task<double> SumAsync(
        Expression<Func<TEntity, double>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Sum(selector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override double? Sum(
        Expression<Func<TEntity, double?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(selector, specification, options, nameof(Sum)).Sum();

    /// <inheritdoc />
    public override Task<double?> SumAsync(
        Expression<Func<TEntity, double?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Sum(selector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override decimal Sum(
        Expression<Func<TEntity, decimal>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(selector, specification, options, nameof(Sum)).Sum();

    /// <inheritdoc />
    public override Task<decimal> SumAsync(
        Expression<Func<TEntity, decimal>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Sum(selector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override decimal? Sum(
        Expression<Func<TEntity, decimal?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(selector, specification, options, nameof(Sum)).Sum();

    /// <inheritdoc />
    public override Task<decimal?> SumAsync(
        Expression<Func<TEntity, decimal?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Sum(selector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override double Average(
        Expression<Func<TEntity, int>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(selector, specification, options, nameof(Average)).Average();

    /// <inheritdoc />
    public override Task<double> AverageAsync(
        Expression<Func<TEntity, int>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Average(selector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override double? Average(
        Expression<Func<TEntity, int?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(selector, specification, options, nameof(Average)).Average();

    /// <inheritdoc />
    public override Task<double?> AverageAsync(
        Expression<Func<TEntity, int?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Average(selector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override double Average(
        Expression<Func<TEntity, long>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(selector, specification, options, nameof(Average)).Average();

    /// <inheritdoc />
    public override Task<double> AverageAsync(
        Expression<Func<TEntity, long>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Average(selector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override double? Average(
        Expression<Func<TEntity, long?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(selector, specification, options, nameof(Average)).Average();

    /// <inheritdoc />
    public override Task<double?> AverageAsync(
        Expression<Func<TEntity, long?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Average(selector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override float Average(
        Expression<Func<TEntity, float>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(selector, specification, options, nameof(Average)).Average();

    /// <inheritdoc />
    public override Task<float> AverageAsync(
        Expression<Func<TEntity, float>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Average(selector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override float? Average(
        Expression<Func<TEntity, float?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(selector, specification, options, nameof(Average)).Average();

    /// <inheritdoc />
    public override Task<float?> AverageAsync(
        Expression<Func<TEntity, float?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Average(selector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override double Average(
        Expression<Func<TEntity, double>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(selector, specification, options, nameof(Average)).Average();

    /// <inheritdoc />
    public override Task<double> AverageAsync(
        Expression<Func<TEntity, double>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Average(selector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override double? Average(
        Expression<Func<TEntity, double?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(selector, specification, options, nameof(Average)).Average();

    /// <inheritdoc />
    public override Task<double?> AverageAsync(
        Expression<Func<TEntity, double?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Average(selector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override decimal Average(
        Expression<Func<TEntity, decimal>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(selector, specification, options, nameof(Average)).Average();

    /// <inheritdoc />
    public override Task<decimal> AverageAsync(
        Expression<Func<TEntity, decimal>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Average(selector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override decimal? Average(
        Expression<Func<TEntity, decimal?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(selector, specification, options, nameof(Average)).Average();

    /// <inheritdoc />
    public override Task<decimal?> AverageAsync(
        Expression<Func<TEntity, decimal?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => Average(selector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override IReadOnlyList<Group<TGroupKey, long>> CountBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Groups(specification, options, keySelector).Select(g => new Group<TGroupKey, long>(g.Key, g.LongCount())).ToList();

    /// <inheritdoc />
    public override Task<IReadOnlyList<Group<TGroupKey, long>>> CountByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => CountBy(keySelector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override IReadOnlyList<Group<TGroupKey, int>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, int>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, int>(g.Key, g.Sum())).ToList();

    /// <inheritdoc />
    public override Task<IReadOnlyList<Group<TGroupKey, int>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, int>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => SumBy(keySelector, valueSelector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override IReadOnlyList<Group<TGroupKey, int?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, int?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, int?>(g.Key, g.Sum())).ToList();

    /// <inheritdoc />
    public override Task<IReadOnlyList<Group<TGroupKey, int?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, int?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => SumBy(keySelector, valueSelector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override IReadOnlyList<Group<TGroupKey, long>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, long>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, long>(g.Key, g.Sum())).ToList();

    /// <inheritdoc />
    public override Task<IReadOnlyList<Group<TGroupKey, long>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, long>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => SumBy(keySelector, valueSelector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override IReadOnlyList<Group<TGroupKey, long?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, long?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, long?>(g.Key, g.Sum())).ToList();

    /// <inheritdoc />
    public override Task<IReadOnlyList<Group<TGroupKey, long?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, long?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => SumBy(keySelector, valueSelector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override IReadOnlyList<Group<TGroupKey, float>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, float>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, float>(g.Key, g.Sum())).ToList();

    /// <inheritdoc />
    public override Task<IReadOnlyList<Group<TGroupKey, float>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, float>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => SumBy(keySelector, valueSelector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override IReadOnlyList<Group<TGroupKey, float?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, float?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, float?>(g.Key, g.Sum())).ToList();

    /// <inheritdoc />
    public override Task<IReadOnlyList<Group<TGroupKey, float?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, float?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => SumBy(keySelector, valueSelector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override IReadOnlyList<Group<TGroupKey, double>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, double>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, double>(g.Key, g.Sum())).ToList();

    /// <inheritdoc />
    public override Task<IReadOnlyList<Group<TGroupKey, double>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, double>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => SumBy(keySelector, valueSelector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override IReadOnlyList<Group<TGroupKey, double?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, double?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, double?>(g.Key, g.Sum())).ToList();

    /// <inheritdoc />
    public override Task<IReadOnlyList<Group<TGroupKey, double?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, double?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => SumBy(keySelector, valueSelector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override IReadOnlyList<Group<TGroupKey, decimal>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, decimal>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, decimal>(g.Key, g.Sum())).ToList();

    /// <inheritdoc />
    public override Task<IReadOnlyList<Group<TGroupKey, decimal>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, decimal>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => SumBy(keySelector, valueSelector, specification, options), cancellationToken);

    /// <inheritdoc />
    public override IReadOnlyList<Group<TGroupKey, decimal?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, decimal?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, decimal?>(g.Key, g.Sum())).ToList();

    /// <inheritdoc />
    public override Task<IReadOnlyList<Group<TGroupKey, decimal?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, decimal?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Async(() => SumBy(keySelector, valueSelector, specification, options), cancellationToken);

    /// <summary>The values a numeric aggregate such as <c>Sum</c> adds up.</summary>
    private IQueryable<TValue> Numeric<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Specification<TEntity>? specification,
        ReadOptions? options,
        string aggregate) =>
        Values(selector, SpecificationEvaluator.EnsureAggregatable(specification, aggregate), options);

    /// <summary>The groups of <c>CountBy</c>.</summary>
    private IQueryable<IGrouping<TGroupKey, TEntity>> Groups<TGroupKey>(
        Specification<TEntity>? specification,
        ReadOptions? options,
        Expression<Func<TEntity, TGroupKey>> keySelector)
    {
        ArgumentNullException.ThrowIfNull(keySelector);

        Session.Rules.CheckSelector(keySelector);
        return Runnable(Grouping(specification, options, nameof(CountBy)).GroupBy(keySelector));
    }

    /// <summary>The groups of a grouped aggregate such as <c>SumBy</c>, holding the values it adds up.</summary>
    private IQueryable<IGrouping<TGroupKey, TValue>> Groups<TGroupKey, TValue>(
        Specification<TEntity>? specification,
        ReadOptions? options,
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, TValue>> valueSelector,
        string aggregate)
    {
        ArgumentNullException.ThrowIfNull(keySelector);
        ArgumentNullException.ThrowIfNull(valueSelector);

        Session.Rules.CheckSelector(keySelector);
        Session.Rules.CheckSelector(valueSelector);
        return Runnable(Grouping(specification, options, aggregate).GroupBy(keySelector, valueSelector));
    }

    /// <summary>
    /// The rows a grouped aggregate groups, after the strict checks, not yet made runnable: the caller adds its
    /// selectors first, so that <see cref="Runnable{T}"/> evaluates their captured values once, as for the other reads.
    /// </summary>
    private IQueryable<TEntity> Grouping(Specification<TEntity>? specification, ReadOptions? options, string aggregate)
    {
        SpecificationEvaluator.EnsureAggregatable(specification, aggregate);

        Session.Rules.CheckRead(specification, options);
        return SpecificationEvaluator.Apply<TEntity, TKey>(Source(options), specification, ordered: false);
    }
}
