using Microsoft.EntityFrameworkCore;
using RapidRepo.Dtos;
using RapidRepo.Repositories;
using System.Linq.Expressions;

namespace RapidRepo.EntityFrameworkCore;

// Numeric and grouped aggregates: Sum, Average, CountBy and SumBy, one overload per numeric type. Each runs as one
// query through the same no-tracking pipeline as Count, so the read options, soft delete and query filters apply.
public abstract partial class EfReadOnlyRepository<TEntity, TId>
{
    /// <inheritdoc />
    public override int Sum(
        Expression<Func<TEntity, int>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(specification, options, selector, nameof(Sum)).Sum();

    /// <inheritdoc />
    public override Task<int> SumAsync(
        Expression<Func<TEntity, int>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Numeric(specification, options, selector, nameof(Sum)).SumAsync(cancellationToken);

    /// <inheritdoc />
    public override int? Sum(
        Expression<Func<TEntity, int?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(specification, options, selector, nameof(Sum)).Sum();

    /// <inheritdoc />
    public override Task<int?> SumAsync(
        Expression<Func<TEntity, int?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Numeric(specification, options, selector, nameof(Sum)).SumAsync(cancellationToken);

    /// <inheritdoc />
    public override long Sum(
        Expression<Func<TEntity, long>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(specification, options, selector, nameof(Sum)).Sum();

    /// <inheritdoc />
    public override Task<long> SumAsync(
        Expression<Func<TEntity, long>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Numeric(specification, options, selector, nameof(Sum)).SumAsync(cancellationToken);

    /// <inheritdoc />
    public override long? Sum(
        Expression<Func<TEntity, long?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(specification, options, selector, nameof(Sum)).Sum();

    /// <inheritdoc />
    public override Task<long?> SumAsync(
        Expression<Func<TEntity, long?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Numeric(specification, options, selector, nameof(Sum)).SumAsync(cancellationToken);

    /// <inheritdoc />
    public override float Sum(
        Expression<Func<TEntity, float>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(specification, options, selector, nameof(Sum)).Sum();

    /// <inheritdoc />
    public override Task<float> SumAsync(
        Expression<Func<TEntity, float>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Numeric(specification, options, selector, nameof(Sum)).SumAsync(cancellationToken);

    /// <inheritdoc />
    public override float? Sum(
        Expression<Func<TEntity, float?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(specification, options, selector, nameof(Sum)).Sum();

    /// <inheritdoc />
    public override Task<float?> SumAsync(
        Expression<Func<TEntity, float?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Numeric(specification, options, selector, nameof(Sum)).SumAsync(cancellationToken);

    /// <inheritdoc />
    public override double Sum(
        Expression<Func<TEntity, double>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(specification, options, selector, nameof(Sum)).Sum();

    /// <inheritdoc />
    public override Task<double> SumAsync(
        Expression<Func<TEntity, double>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Numeric(specification, options, selector, nameof(Sum)).SumAsync(cancellationToken);

    /// <inheritdoc />
    public override double? Sum(
        Expression<Func<TEntity, double?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(specification, options, selector, nameof(Sum)).Sum();

    /// <inheritdoc />
    public override Task<double?> SumAsync(
        Expression<Func<TEntity, double?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Numeric(specification, options, selector, nameof(Sum)).SumAsync(cancellationToken);

    /// <inheritdoc />
    public override decimal Sum(
        Expression<Func<TEntity, decimal>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(specification, options, selector, nameof(Sum)).Sum();

    /// <inheritdoc />
    public override Task<decimal> SumAsync(
        Expression<Func<TEntity, decimal>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Numeric(specification, options, selector, nameof(Sum)).SumAsync(cancellationToken);

    /// <inheritdoc />
    public override decimal? Sum(
        Expression<Func<TEntity, decimal?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(specification, options, selector, nameof(Sum)).Sum();

    /// <inheritdoc />
    public override Task<decimal?> SumAsync(
        Expression<Func<TEntity, decimal?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Numeric(specification, options, selector, nameof(Sum)).SumAsync(cancellationToken);

    /// <inheritdoc />
    public override double Average(
        Expression<Func<TEntity, int>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(specification, options, selector, nameof(Average)).Average();

    /// <inheritdoc />
    public override Task<double> AverageAsync(
        Expression<Func<TEntity, int>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Numeric(specification, options, selector, nameof(Average)).AverageAsync(cancellationToken);

    /// <inheritdoc />
    public override double? Average(
        Expression<Func<TEntity, int?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(specification, options, selector, nameof(Average)).Average();

    /// <inheritdoc />
    public override Task<double?> AverageAsync(
        Expression<Func<TEntity, int?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Numeric(specification, options, selector, nameof(Average)).AverageAsync(cancellationToken);

    /// <inheritdoc />
    public override double Average(
        Expression<Func<TEntity, long>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(specification, options, selector, nameof(Average)).Average();

    /// <inheritdoc />
    public override Task<double> AverageAsync(
        Expression<Func<TEntity, long>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Numeric(specification, options, selector, nameof(Average)).AverageAsync(cancellationToken);

    /// <inheritdoc />
    public override double? Average(
        Expression<Func<TEntity, long?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(specification, options, selector, nameof(Average)).Average();

    /// <inheritdoc />
    public override Task<double?> AverageAsync(
        Expression<Func<TEntity, long?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Numeric(specification, options, selector, nameof(Average)).AverageAsync(cancellationToken);

    /// <inheritdoc />
    public override float Average(
        Expression<Func<TEntity, float>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(specification, options, selector, nameof(Average)).Average();

    /// <inheritdoc />
    public override Task<float> AverageAsync(
        Expression<Func<TEntity, float>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Numeric(specification, options, selector, nameof(Average)).AverageAsync(cancellationToken);

    /// <inheritdoc />
    public override float? Average(
        Expression<Func<TEntity, float?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(specification, options, selector, nameof(Average)).Average();

    /// <inheritdoc />
    public override Task<float?> AverageAsync(
        Expression<Func<TEntity, float?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Numeric(specification, options, selector, nameof(Average)).AverageAsync(cancellationToken);

    /// <inheritdoc />
    public override double Average(
        Expression<Func<TEntity, double>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(specification, options, selector, nameof(Average)).Average();

    /// <inheritdoc />
    public override Task<double> AverageAsync(
        Expression<Func<TEntity, double>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Numeric(specification, options, selector, nameof(Average)).AverageAsync(cancellationToken);

    /// <inheritdoc />
    public override double? Average(
        Expression<Func<TEntity, double?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(specification, options, selector, nameof(Average)).Average();

    /// <inheritdoc />
    public override Task<double?> AverageAsync(
        Expression<Func<TEntity, double?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Numeric(specification, options, selector, nameof(Average)).AverageAsync(cancellationToken);

    /// <inheritdoc />
    public override decimal Average(
        Expression<Func<TEntity, decimal>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(specification, options, selector, nameof(Average)).Average();

    /// <inheritdoc />
    public override Task<decimal> AverageAsync(
        Expression<Func<TEntity, decimal>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Numeric(specification, options, selector, nameof(Average)).AverageAsync(cancellationToken);

    /// <inheritdoc />
    public override decimal? Average(
        Expression<Func<TEntity, decimal?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        Numeric(specification, options, selector, nameof(Average)).Average();

    /// <inheritdoc />
    public override Task<decimal?> AverageAsync(
        Expression<Func<TEntity, decimal?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Numeric(specification, options, selector, nameof(Average)).AverageAsync(cancellationToken);

    /// <inheritdoc />
    public override IReadOnlyList<Group<TGroupKey, long>> CountBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        List(Groups(specification, options, keySelector).Select(g => new Group<TGroupKey, long>(g.Key, g.LongCount())));

    /// <inheritdoc />
    public override Task<IReadOnlyList<Group<TGroupKey, long>>> CountByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ListAsync(Groups(specification, options, keySelector).Select(g => new Group<TGroupKey, long>(g.Key, g.LongCount())), cancellationToken);

    /// <inheritdoc />
    public override IReadOnlyList<Group<TGroupKey, int>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, int>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        List(Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, int>(g.Key, g.Sum())));

    /// <inheritdoc />
    public override Task<IReadOnlyList<Group<TGroupKey, int>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, int>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ListAsync(Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, int>(g.Key, g.Sum())), cancellationToken);

    /// <inheritdoc />
    public override IReadOnlyList<Group<TGroupKey, int?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, int?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        List(Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, int?>(g.Key, g.Sum())));

    /// <inheritdoc />
    public override Task<IReadOnlyList<Group<TGroupKey, int?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, int?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ListAsync(Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, int?>(g.Key, g.Sum())), cancellationToken);

    /// <inheritdoc />
    public override IReadOnlyList<Group<TGroupKey, long>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, long>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        List(Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, long>(g.Key, g.Sum())));

    /// <inheritdoc />
    public override Task<IReadOnlyList<Group<TGroupKey, long>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, long>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ListAsync(Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, long>(g.Key, g.Sum())), cancellationToken);

    /// <inheritdoc />
    public override IReadOnlyList<Group<TGroupKey, long?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, long?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        List(Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, long?>(g.Key, g.Sum())));

    /// <inheritdoc />
    public override Task<IReadOnlyList<Group<TGroupKey, long?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, long?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ListAsync(Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, long?>(g.Key, g.Sum())), cancellationToken);

    /// <inheritdoc />
    public override IReadOnlyList<Group<TGroupKey, float>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, float>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        List(Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, float>(g.Key, g.Sum())));

    /// <inheritdoc />
    public override Task<IReadOnlyList<Group<TGroupKey, float>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, float>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ListAsync(Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, float>(g.Key, g.Sum())), cancellationToken);

    /// <inheritdoc />
    public override IReadOnlyList<Group<TGroupKey, float?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, float?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        List(Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, float?>(g.Key, g.Sum())));

    /// <inheritdoc />
    public override Task<IReadOnlyList<Group<TGroupKey, float?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, float?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ListAsync(Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, float?>(g.Key, g.Sum())), cancellationToken);

    /// <inheritdoc />
    public override IReadOnlyList<Group<TGroupKey, double>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, double>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        List(Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, double>(g.Key, g.Sum())));

    /// <inheritdoc />
    public override Task<IReadOnlyList<Group<TGroupKey, double>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, double>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ListAsync(Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, double>(g.Key, g.Sum())), cancellationToken);

    /// <inheritdoc />
    public override IReadOnlyList<Group<TGroupKey, double?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, double?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        List(Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, double?>(g.Key, g.Sum())));

    /// <inheritdoc />
    public override Task<IReadOnlyList<Group<TGroupKey, double?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, double?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ListAsync(Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, double?>(g.Key, g.Sum())), cancellationToken);

    /// <inheritdoc />
    public override IReadOnlyList<Group<TGroupKey, decimal>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, decimal>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        List(Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, decimal>(g.Key, g.Sum())));

    /// <inheritdoc />
    public override Task<IReadOnlyList<Group<TGroupKey, decimal>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, decimal>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ListAsync(Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, decimal>(g.Key, g.Sum())), cancellationToken);

    /// <inheritdoc />
    public override IReadOnlyList<Group<TGroupKey, decimal?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, decimal?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        List(Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, decimal?>(g.Key, g.Sum())));

    /// <inheritdoc />
    public override Task<IReadOnlyList<Group<TGroupKey, decimal?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, decimal?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ListAsync(Groups(specification, options, keySelector, valueSelector, nameof(SumBy)).Select(g => new Group<TGroupKey, decimal?>(g.Key, g.Sum())), cancellationToken);

    /// <summary>
    /// Builds the no-tracking query of the values a numeric aggregate such as <c>Sum</c> adds up.
    /// </summary>
    private IQueryable<TValue> Numeric<TValue>(
        Specification<TEntity>? specification,
        ReadOptions? options,
        Expression<Func<TEntity, TValue>> selector,
        string aggregate) =>
        Aggregated(SpecificationEvaluator.EnsureAggregatable(specification, aggregate), options, selector);

    /// <summary>
    /// Builds the no-tracking query of the groups of <c>CountBy</c>.
    /// </summary>
    private IQueryable<IGrouping<TGroupKey, TEntity>> Groups<TGroupKey>(
        Specification<TEntity>? specification,
        ReadOptions? options,
        Expression<Func<TEntity, TGroupKey>> keySelector)
    {
        ArgumentNullException.ThrowIfNull(keySelector);

        return Aggregated(SpecificationEvaluator.EnsureAggregatable(specification, nameof(CountBy)), options)
            .GroupBy(keySelector);
    }

    /// <summary>
    /// Builds the no-tracking query of the groups of a grouped aggregate such as <c>SumBy</c>, holding the values it
    /// adds up.
    /// </summary>
    private IQueryable<IGrouping<TGroupKey, TValue>> Groups<TGroupKey, TValue>(
        Specification<TEntity>? specification,
        ReadOptions? options,
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, TValue>> valueSelector,
        string aggregate)
    {
        ArgumentNullException.ThrowIfNull(keySelector);
        ArgumentNullException.ThrowIfNull(valueSelector);

        return Aggregated(SpecificationEvaluator.EnsureAggregatable(specification, aggregate), options)
            .GroupBy(keySelector, valueSelector);
    }

    private static IReadOnlyList<T> List<T>(IQueryable<T> query) => query.ToList();

    private static async Task<IReadOnlyList<T>> ListAsync<T>(IQueryable<T> query, CancellationToken cancellationToken) =>
        await query.ToListAsync(cancellationToken).ConfigureAwait(false);
}
