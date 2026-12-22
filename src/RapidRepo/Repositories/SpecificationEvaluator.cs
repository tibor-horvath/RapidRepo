using RapidRepo.Entities;
using System.Linq.Expressions;

namespace RapidRepo.Repositories;

/// <summary>
/// Applies a <see cref="Specification{TEntity}"/> to an <see cref="IQueryable{T}"/>, for providers that read
/// through LINQ: the criteria, then the order, then the window, then the projection. A provider that builds its own
/// queries follows the same rules through <see cref="OrderOf{TEntity, TKey}"/>.
/// </summary>
public static class SpecificationEvaluator
{
    /// <summary>
    /// Applies the criteria, the order and the window of <paramref name="specification"/>.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <param name="query">The query to extend.</param>
    /// <param name="specification">The specification, or <see langword="null"/> for every entity, unordered.</param>
    /// <param name="ordered">
    /// Whether the read depends on the order. Counts, existence checks, single reads and aggregates don't, so they
    /// pass <see langword="false"/>; the order then applies only to place a window.
    /// </param>
    /// <returns>The extended query.</returns>
    public static IQueryable<TEntity> Apply<TEntity, TKey>(
        IQueryable<TEntity> query,
        Specification<TEntity>? specification,
        bool ordered = true)
        where TEntity : BaseEntity<TKey>
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(query);

        if (specification is null)
            return query;

        if (specification.Criteria is { } criteria)
            query = query.Where(criteria);

        if (OrderOf<TEntity, TKey>(specification, ordered) is { } order)
            query = ApplySortOrder(query, order);

        if (specification.Offset is { } offset)
            query = query.Skip(offset);

        if (specification.Limit is { } limit)
            query = query.Take(limit);

        return query;
    }

    /// <summary>
    /// Applies <paramref name="specification"/> as <see cref="Apply{TEntity, TKey}"/> does, then its projection, read
    /// once per value when it is distinct.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="query">The query to extend.</param>
    /// <param name="specification">The projecting specification.</param>
    /// <param name="ordered">Whether the read depends on the order; see <see cref="Apply{TEntity, TKey}"/>.</param>
    /// <returns>The projected query.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="specification"/> is null.</exception>
    public static IQueryable<TResult> Project<TEntity, TKey, TResult>(
        IQueryable<TEntity> query,
        Specification<TEntity, TResult> specification,
        bool ordered = true)
        where TEntity : BaseEntity<TKey>
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(specification);

        var projected = Apply<TEntity, TKey>(query, specification, ordered).Select(specification.Selector);

        return specification.IsDistinct ? projected.Distinct() : projected;
    }

    /// <summary>
    /// Gets the order a read applies: the specification's, when the read depends on it or the specification is
    /// windowed. A windowed specification without an order reads by ascending <c>Id</c>, so every provider returns
    /// the same window.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <param name="specification">The specification.</param>
    /// <param name="ordered">Whether the read depends on the order; see <see cref="Apply{TEntity, TKey}"/>.</param>
    /// <returns>The order, or <see langword="null"/> for none.</returns>
    public static SortOrder<TEntity>? OrderOf<TEntity, TKey>(Specification<TEntity>? specification, bool ordered)
        where TEntity : BaseEntity<TKey>
        where TKey : notnull =>
        specification switch
        {
            null => null,
            { IsWindowed: true } => specification.Order ?? Paging.DefaultOrder<TEntity, TKey>(),
            _ => ordered ? specification.Order : null,
        };

    /// <summary>
    /// Translates a <see cref="SortOrder{TEntity}"/> into a LINQ <c>OrderBy</c>/<c>ThenBy</c> chain.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="query">The query to sort.</param>
    /// <param name="order">The sort order.</param>
    /// <returns>The sorted query.</returns>
    public static IOrderedQueryable<TEntity> ApplySortOrder<TEntity>(IQueryable<TEntity> query, SortOrder<TEntity> order)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(order);

        var expression = query.Expression;

        for (var i = 0; i < order.Keys.Count; i++)
        {
            var (key, descending) = order.Keys[i];
            var method = (i == 0, descending) switch
            {
                (true, false) => nameof(Queryable.OrderBy),
                (true, true) => nameof(Queryable.OrderByDescending),
                (false, false) => nameof(Queryable.ThenBy),
                (false, true) => nameof(Queryable.ThenByDescending),
            };

            expression = Expression.Call(
                typeof(Queryable),
                method,
                [typeof(TEntity), key.ReturnType],
                expression,
                Expression.Quote(key));
        }

        return (IOrderedQueryable<TEntity>)query.Provider.CreateQuery<TEntity>(expression);
    }

    /// <summary>
    /// Checks that <paramref name="specification"/> can be counted. <c>Count</c> counts entities, so a distinct
    /// projection, which reads values, is rejected rather than counted wrongly.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="specification">The specification.</param>
    /// <returns><paramref name="specification"/>.</returns>
    /// <exception cref="NotSupportedException"><paramref name="specification"/> is distinct.</exception>
    public static Specification<TEntity>? EnsureCountable<TEntity>(Specification<TEntity>? specification) =>
        specification is { IsDistinctProjection: true }
            ? throw new NotSupportedException(
                "Count counts entities, not distinct values. Read the distinct values with GetAll and " +
                "count them.")
            : specification;

    /// <summary>
    /// Rejects a distinct specification for an aggregate over entities, such as <c>Sum</c> or <c>CountBy</c>.
    /// </summary>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    /// <param name="specification">The specification.</param>
    /// <param name="aggregate">The name of the aggregate, for the error message, such as <c>"Sum"</c>.</param>
    /// <returns><paramref name="specification"/>.</returns>
    /// <exception cref="NotSupportedException"><paramref name="specification"/> is distinct.</exception>
    public static Specification<TEntity>? EnsureAggregatable<TEntity>(Specification<TEntity>? specification, string aggregate) =>
        specification is { IsDistinctProjection: true }
            ? throw new NotSupportedException(
                $"{aggregate} aggregates entities, not distinct values. Read the distinct values with GetAll and " +
                "aggregate them.")
            : specification;
}
