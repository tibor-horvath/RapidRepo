using System.Linq.Expressions;

namespace RapidRepo.Repositories;

/// <summary>
/// A provider-neutral description of <em>what</em> to read: which entities (<see cref="Criteria"/>) and in which
/// order (<see cref="Order"/>). <see cref="Specification{TEntity, TResult}"/> adds a projection.
/// </summary>
/// <remarks>
/// <para>
/// A specification only holds expression trees and a <see cref="SortOrder{TEntity}"/>, so every provider can inspect
/// and translate it. <em>How</em> to read, such as soft delete, tracking and includes, stays in
/// <see cref="ReadOptions"/>. Paging stays a method argument, so one specification serves <c>GetAll</c>,
/// <c>GetAllPaged</c>, <c>Count</c> and <c>Any</c> alike.
/// </para>
/// <para>
/// Instances are immutable: every method returns a new specification. Combining specifications with
/// <see cref="And(Specification{TEntity})"/>, <see cref="Or(Specification{TEntity})"/> and <see cref="Not"/> (or the
/// <c>&amp;</c>, <c>|</c> and <c>!</c> operators) rebinds the lambda parameters into one expression, without
/// <see cref="Expression.Invoke(Expression, Expression[])"/> nodes, so the result translates wherever the parts do.
/// </para>
/// <para>
/// Derive from it to name a query and reuse it across call sites.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// public sealed class ActiveEmployeesOf(Guid companyId) : Specification&lt;Employee&gt;(
///     e =&gt; e.CompanyId == companyId &amp;&amp; e.IsActive,
///     SortOrder&lt;Employee&gt;.ByDescending(e =&gt; e.StartDate));
///
/// var page = repository.GetAllPaged(new ActiveEmployeesOf(companyId), pageIndex: 2);
/// var count = repository.Count(new ActiveEmployeesOf(companyId));
/// var names = repository.GetAll(new ActiveEmployeesOf(companyId).Select(e =&gt; new { e.Name }));
/// </code>
/// </example>
/// <typeparam name="TEntity">The type of the entity being read.</typeparam>
public class Specification<TEntity>
{
    /// <summary>
    /// Initializes a new specification.
    /// </summary>
    /// <param name="criteria">The condition entities must meet, or <see langword="null"/> for every entity.</param>
    /// <param name="order">The sort order, or <see langword="null"/> for the provider's order.</param>
    public Specification(Expression<Func<TEntity, bool>>? criteria = null, SortOrder<TEntity>? order = null)
    {
        Criteria = criteria;
        Order = order;
    }

    /// <summary>
    /// Gets the condition entities must meet, or <see langword="null"/> when every entity matches.
    /// </summary>
    public Expression<Func<TEntity, bool>>? Criteria { get; }

    /// <summary>
    /// Gets the sort order, or <see langword="null"/> when the read has none. Paged reads without one order by
    /// <c>Id</c>; see <see cref="Paging.DefaultOrder{TEntity, TKey}"/>.
    /// </summary>
    public SortOrder<TEntity>? Order { get; }

    /// <summary>
    /// Creates a specification for the entities that meet <paramref name="criteria"/>.
    /// </summary>
    /// <param name="criteria">The condition.</param>
    /// <returns>The specification.</returns>
    public static Specification<TEntity> Where(Expression<Func<TEntity, bool>> criteria) =>
        new(Require(criteria));

    /// <summary>
    /// Returns a specification that also requires <paramref name="criteria"/>.
    /// </summary>
    /// <param name="criteria">The additional condition.</param>
    /// <returns>The combined specification, with this specification's order.</returns>
    public Specification<TEntity> And(Expression<Func<TEntity, bool>> criteria) =>
        new(Predicates.AndAlso(Criteria, Require(criteria)), Order);

    /// <summary>
    /// Returns a specification that also requires the criteria of <paramref name="other"/>.
    /// </summary>
    /// <param name="other">The other specification.</param>
    /// <returns>
    /// The combined specification. It keeps this specification's order, or takes <paramref name="other"/>'s when this
    /// one has none.
    /// </returns>
    public Specification<TEntity> And(Specification<TEntity> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return new(Predicates.AndAlso(Criteria, other.Criteria), Order ?? other.Order);
    }

    /// <summary>
    /// Returns a specification that matches the entities of this specification or those meeting
    /// <paramref name="criteria"/>.
    /// </summary>
    /// <param name="criteria">The alternative condition.</param>
    /// <returns>The combined specification, with this specification's order.</returns>
    public Specification<TEntity> Or(Expression<Func<TEntity, bool>> criteria) =>
        new(Predicates.OrElse(Criteria, Require(criteria)), Order);

    /// <summary>
    /// Returns a specification that matches the entities of this specification or those of <paramref name="other"/>.
    /// </summary>
    /// <param name="other">The other specification.</param>
    /// <returns>
    /// The combined specification. It keeps this specification's order, or takes <paramref name="other"/>'s when this
    /// one has none.
    /// </returns>
    public Specification<TEntity> Or(Specification<TEntity> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return new(Predicates.OrElse(Criteria, other.Criteria), Order ?? other.Order);
    }

    /// <summary>
    /// Returns a specification that matches the entities this specification does not.
    /// </summary>
    /// <returns>The negated specification, with this specification's order.</returns>
    public Specification<TEntity> Not() => new(Predicates.Not(Criteria), Order);

    /// <summary>
    /// Returns a specification sorted by <paramref name="order"/>, replacing any order it had.
    /// </summary>
    /// <param name="order">The sort order, or <see langword="null"/> to remove the order.</param>
    /// <returns>The sorted specification.</returns>
    public Specification<TEntity> OrderBy(SortOrder<TEntity>? order) => new(Criteria, order);

    /// <summary>
    /// Returns a specification sorted ascending by <paramref name="key"/>, replacing any order it had.
    /// </summary>
    /// <typeparam name="TKey">The type of the sort key.</typeparam>
    /// <param name="key">The key selector.</param>
    /// <returns>The sorted specification.</returns>
    public Specification<TEntity> OrderBy<TKey>(Expression<Func<TEntity, TKey>> key) =>
        new(Criteria, SortOrder<TEntity>.By(key));

    /// <summary>
    /// Returns a specification sorted descending by <paramref name="key"/>, replacing any order it had.
    /// </summary>
    /// <typeparam name="TKey">The type of the sort key.</typeparam>
    /// <param name="key">The key selector.</param>
    /// <returns>The sorted specification.</returns>
    public Specification<TEntity> OrderByDescending<TKey>(Expression<Func<TEntity, TKey>> key) =>
        new(Criteria, SortOrder<TEntity>.ByDescending(key));

    /// <summary>
    /// Returns a specification that additionally sorts ascending by <paramref name="key"/>.
    /// </summary>
    /// <typeparam name="TKey">The type of the sort key.</typeparam>
    /// <param name="key">The key selector.</param>
    /// <returns>The sorted specification.</returns>
    /// <exception cref="InvalidOperationException">The specification has no order to extend.</exception>
    public Specification<TEntity> ThenBy<TKey>(Expression<Func<TEntity, TKey>> key) =>
        new(Criteria, RequireOrder().ThenBy(key));

    /// <summary>
    /// Returns a specification that additionally sorts descending by <paramref name="key"/>.
    /// </summary>
    /// <typeparam name="TKey">The type of the sort key.</typeparam>
    /// <param name="key">The key selector.</param>
    /// <returns>The sorted specification.</returns>
    /// <exception cref="InvalidOperationException">The specification has no order to extend.</exception>
    public Specification<TEntity> ThenByDescending<TKey>(Expression<Func<TEntity, TKey>> key) =>
        new(Criteria, RequireOrder().ThenByDescending(key));

    /// <summary>
    /// Returns a specification that reads the same entities, in the same order, projected through
    /// <paramref name="selector"/>.
    /// </summary>
    /// <typeparam name="TResult">
    /// The type of the projection. In 9.x it must be a reference type, as for the projection overloads; project
    /// scalars through an anonymous type, for example <c>Select(e =&gt; new { e.Id })</c>.
    /// </typeparam>
    /// <param name="selector">The projection.</param>
    /// <returns>The projecting specification.</returns>
    public Specification<TEntity, TResult> Select<TResult>(Expression<Func<TEntity, TResult>> selector)
        where TResult : class =>
        new(selector, Criteria, Order);

    /// <summary>
    /// Combines two specifications with a logical AND. See <see cref="And(Specification{TEntity})"/>.
    /// </summary>
    /// <param name="left">The left specification.</param>
    /// <param name="right">The right specification.</param>
    /// <returns>The combined specification.</returns>
    public static Specification<TEntity> operator &(Specification<TEntity> left, Specification<TEntity> right)
    {
        ArgumentNullException.ThrowIfNull(left);

        return left.And(right);
    }

    /// <summary>
    /// Combines two specifications with a logical OR. See <see cref="Or(Specification{TEntity})"/>.
    /// </summary>
    /// <param name="left">The left specification.</param>
    /// <param name="right">The right specification.</param>
    /// <returns>The combined specification.</returns>
    public static Specification<TEntity> operator |(Specification<TEntity> left, Specification<TEntity> right)
    {
        ArgumentNullException.ThrowIfNull(left);

        return left.Or(right);
    }

    /// <summary>
    /// Negates a specification. See <see cref="Not"/>.
    /// </summary>
    /// <param name="specification">The specification.</param>
    /// <returns>The negated specification.</returns>
    public static Specification<TEntity> operator !(Specification<TEntity> specification)
    {
        ArgumentNullException.ThrowIfNull(specification);

        return specification.Not();
    }

    private SortOrder<TEntity> RequireOrder() =>
        Order ?? throw new InvalidOperationException(
            "The specification has no order to extend. Call OrderBy or OrderByDescending first.");

    private static Expression<Func<TEntity, bool>> Require(Expression<Func<TEntity, bool>> criteria)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        return criteria;
    }

    /// <summary>
    /// Combines predicates into one lambda by rebinding parameters, so providers see a plain expression tree.
    /// </summary>
    private static class Predicates
    {
        public static Expression<Func<TEntity, bool>>? AndAlso(
            Expression<Func<TEntity, bool>>? left,
            Expression<Func<TEntity, bool>>? right) =>
            (left, right) switch
            {
                (null, _) => right,
                (_, null) => left,
                _ => Combine(left, right, Expression.AndAlso),
            };

        // A missing condition matches everything, so OR with it matches everything too.
        public static Expression<Func<TEntity, bool>>? OrElse(
            Expression<Func<TEntity, bool>>? left,
            Expression<Func<TEntity, bool>>? right) =>
            left is null || right is null ? null : Combine(left, right, Expression.OrElse);

        public static Expression<Func<TEntity, bool>> Not(Expression<Func<TEntity, bool>>? criteria) =>
            criteria is null
                ? _ => false
                : Expression.Lambda<Func<TEntity, bool>>(Expression.Not(criteria.Body), criteria.Parameters);

        private static Expression<Func<TEntity, bool>> Combine(
            Expression<Func<TEntity, bool>> left,
            Expression<Func<TEntity, bool>> right,
            Func<Expression, Expression, BinaryExpression> combine)
        {
            var parameter = left.Parameters[0];
            var rightBody = new ParameterRebinder(right.Parameters[0], parameter).Visit(right.Body);

            return Expression.Lambda<Func<TEntity, bool>>(combine(left.Body, rightBody), parameter);
        }
    }

    private sealed class ParameterRebinder(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) =>
            node == from ? to : base.VisitParameter(node);
    }
}

/// <summary>
/// A <see cref="Specification{TEntity}"/> that also projects each entity through <see cref="Selector"/>.
/// </summary>
/// <remarks>
/// Create one with <see cref="Specification{TEntity}.Select{TResult}"/>. The methods that refine the criteria or
/// the order keep the projection; combining with <c>&amp;</c>, <c>|</c> or <c>!</c> does not, so apply
/// <c>Select</c> last.
/// </remarks>
/// <typeparam name="TEntity">The type of the entity being read.</typeparam>
/// <typeparam name="TResult">
/// The type of the projection. 9.x requires a reference type so these reads can share the existing projection
/// overloads; 10.0 drops the constraint.
/// </typeparam>
public sealed class Specification<TEntity, TResult> : Specification<TEntity>
    where TResult : class
{
    /// <summary>
    /// Initializes a new projecting specification.
    /// </summary>
    /// <param name="selector">The projection.</param>
    /// <param name="criteria">The condition entities must meet, or <see langword="null"/> for every entity.</param>
    /// <param name="order">The sort order, or <see langword="null"/> for the provider's order.</param>
    public Specification(
        Expression<Func<TEntity, TResult>> selector,
        Expression<Func<TEntity, bool>>? criteria = null,
        SortOrder<TEntity>? order = null)
        : base(criteria, order)
    {
        ArgumentNullException.ThrowIfNull(selector);
        Selector = selector;
    }

    /// <summary>
    /// Gets the projection applied to each entity read.
    /// </summary>
    public Expression<Func<TEntity, TResult>> Selector { get; }

    /// <inheritdoc cref="Specification{TEntity}.And(Expression{Func{TEntity, bool}})" />
    public new Specification<TEntity, TResult> And(Expression<Func<TEntity, bool>> criteria) => Project(base.And(criteria));

    /// <inheritdoc cref="Specification{TEntity}.Or(Expression{Func{TEntity, bool}})" />
    public new Specification<TEntity, TResult> Or(Expression<Func<TEntity, bool>> criteria) => Project(base.Or(criteria));

    /// <inheritdoc cref="Specification{TEntity}.OrderBy(SortOrder{TEntity})" />
    public new Specification<TEntity, TResult> OrderBy(SortOrder<TEntity>? order) => Project(base.OrderBy(order));

    /// <inheritdoc cref="Specification{TEntity}.OrderBy{TKey}(Expression{Func{TEntity, TKey}})" />
    public new Specification<TEntity, TResult> OrderBy<TKey>(Expression<Func<TEntity, TKey>> key) =>
        Project(base.OrderBy(key));

    /// <inheritdoc cref="Specification{TEntity}.OrderByDescending{TKey}(Expression{Func{TEntity, TKey}})" />
    public new Specification<TEntity, TResult> OrderByDescending<TKey>(Expression<Func<TEntity, TKey>> key) =>
        Project(base.OrderByDescending(key));

    /// <inheritdoc cref="Specification{TEntity}.ThenBy{TKey}(Expression{Func{TEntity, TKey}})" />
    public new Specification<TEntity, TResult> ThenBy<TKey>(Expression<Func<TEntity, TKey>> key) =>
        Project(base.ThenBy(key));

    /// <inheritdoc cref="Specification{TEntity}.ThenByDescending{TKey}(Expression{Func{TEntity, TKey}})" />
    public new Specification<TEntity, TResult> ThenByDescending<TKey>(Expression<Func<TEntity, TKey>> key) =>
        Project(base.ThenByDescending(key));

    private Specification<TEntity, TResult> Project(Specification<TEntity> source) =>
        new(Selector, source.Criteria, source.Order);
}
