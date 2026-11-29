using System.Linq.Expressions;

namespace RapidRepo.Repositories;

/// <summary>
/// A provider-neutral description of <em>what</em> to read: which entities (<see cref="Criteria"/>), in which
/// order (<see cref="Order"/>), and optionally a window of them (<see cref="Offset"/> and <see cref="Limit"/>).
/// <see cref="Specification{TEntity, TResult}"/> adds a projection.
/// </summary>
/// <remarks>
/// <para>
/// A specification only holds expression trees, a <see cref="SortOrder{TEntity}"/> and a window, so every provider
/// can inspect and translate it. <em>How</em> to read, such as soft delete, tracking and includes, stays in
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
/// <see cref="Skip"/> and <see cref="Take"/> compose like LINQ's: <c>Take(10).Take(5)</c> reads 5 entities and
/// <c>Take(10).Skip(2)</c> the 3rd to the 10th. The window applies after the criteria and the order, and first in
/// every read: <c>Count</c> counts the windowed entities, and <c>GetSingle</c> checks uniqueness inside the window.
/// A windowed specification without an order reads by ascending <c>Id</c>. Its criteria and order can no longer
/// change, so <c>And</c>, <c>Or</c>, <c>Not</c>, <c>OrderBy</c> and <c>ThenBy</c> throw
/// <see cref="InvalidOperationException"/>: set them first and call <c>Skip</c> and <c>Take</c> last.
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
/// var newest = repository.GetAll(new ActiveEmployeesOf(companyId).Take(5));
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
        : this(criteria, order, offset: null, limit: null)
    {
    }

    private protected Specification(
        Expression<Func<TEntity, bool>>? criteria,
        SortOrder<TEntity>? order,
        int? offset,
        int? limit)
    {
        Criteria = criteria;
        Order = order;
        Offset = offset;
        Limit = limit;
    }

    /// <summary>
    /// Gets the condition entities must meet, or <see langword="null"/> when every entity matches.
    /// </summary>
    public Expression<Func<TEntity, bool>>? Criteria { get; }

    /// <summary>
    /// Gets the sort order, or <see langword="null"/> when the read has none. Paged and windowed reads without one
    /// order by <c>Id</c>; see <see cref="Paging.DefaultOrder{TEntity, TKey}"/>.
    /// </summary>
    public SortOrder<TEntity>? Order { get; }

    /// <summary>
    /// Gets the number of matching entities to skip, or <see langword="null"/> when the read skips none. Set by
    /// <see cref="Skip"/>.
    /// </summary>
    public int? Offset { get; }

    /// <summary>
    /// Gets the maximum number of entities to read after <see cref="Offset"/>, or <see langword="null"/> for no
    /// limit. Set by <see cref="Take"/>.
    /// </summary>
    public int? Limit { get; }

    /// <summary>
    /// Gets a value indicating whether the specification reads a window of the matching entities: whether
    /// <see cref="Offset"/> or <see cref="Limit"/> is set.
    /// </summary>
    public bool IsWindowed => Offset is not null || Limit is not null;

    /// <summary>
    /// Gets a value indicating whether the specification is a distinct projection, whatever its projection type.
    /// </summary>
    internal virtual bool IsDistinctProjection => false;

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
    /// <exception cref="InvalidOperationException">The specification is windowed.</exception>
    public Specification<TEntity> And(Expression<Func<TEntity, bool>> criteria) =>
        Refine(Predicates.AndAlso(Criteria, Require(criteria)), Order);

    /// <summary>
    /// Returns a specification that also requires the criteria of <paramref name="other"/>.
    /// </summary>
    /// <param name="other">The other specification.</param>
    /// <returns>
    /// The combined specification. It keeps this specification's order, or takes <paramref name="other"/>'s when this
    /// one has none.
    /// </returns>
    /// <exception cref="InvalidOperationException">Either specification is windowed.</exception>
    public Specification<TEntity> And(Specification<TEntity> other)
    {
        ArgumentNullException.ThrowIfNull(other);
        other.EnsureNotWindowed();

        return Refine(Predicates.AndAlso(Criteria, other.Criteria), Order ?? other.Order);
    }

    /// <summary>
    /// Returns a specification that matches the entities of this specification or those meeting
    /// <paramref name="criteria"/>.
    /// </summary>
    /// <param name="criteria">The alternative condition.</param>
    /// <returns>The combined specification, with this specification's order.</returns>
    /// <exception cref="InvalidOperationException">The specification is windowed.</exception>
    public Specification<TEntity> Or(Expression<Func<TEntity, bool>> criteria) =>
        Refine(Predicates.OrElse(Criteria, Require(criteria)), Order);

    /// <summary>
    /// Returns a specification that matches the entities of this specification or those of <paramref name="other"/>.
    /// </summary>
    /// <param name="other">The other specification.</param>
    /// <returns>
    /// The combined specification. It keeps this specification's order, or takes <paramref name="other"/>'s when this
    /// one has none.
    /// </returns>
    /// <exception cref="InvalidOperationException">Either specification is windowed.</exception>
    public Specification<TEntity> Or(Specification<TEntity> other)
    {
        ArgumentNullException.ThrowIfNull(other);
        other.EnsureNotWindowed();

        return Refine(Predicates.OrElse(Criteria, other.Criteria), Order ?? other.Order);
    }

    /// <summary>
    /// Returns a specification that matches the entities this specification does not.
    /// </summary>
    /// <returns>The negated specification, with this specification's order.</returns>
    /// <exception cref="InvalidOperationException">The specification is windowed.</exception>
    public Specification<TEntity> Not() => Refine(Predicates.Not(Criteria), Order);

    /// <summary>
    /// Returns a specification sorted by <paramref name="order"/>, replacing any order it had.
    /// </summary>
    /// <param name="order">The sort order, or <see langword="null"/> to remove the order.</param>
    /// <returns>The sorted specification.</returns>
    /// <exception cref="InvalidOperationException">The specification is windowed.</exception>
    public Specification<TEntity> OrderBy(SortOrder<TEntity>? order) => Refine(Criteria, order);

    /// <summary>
    /// Returns a specification sorted ascending by <paramref name="key"/>, replacing any order it had.
    /// </summary>
    /// <typeparam name="TKey">The type of the sort key.</typeparam>
    /// <param name="key">The key selector.</param>
    /// <returns>The sorted specification.</returns>
    /// <exception cref="InvalidOperationException">The specification is windowed.</exception>
    public Specification<TEntity> OrderBy<TKey>(Expression<Func<TEntity, TKey>> key) =>
        Refine(Criteria, SortOrder<TEntity>.By(key));

    /// <summary>
    /// Returns a specification sorted descending by <paramref name="key"/>, replacing any order it had.
    /// </summary>
    /// <typeparam name="TKey">The type of the sort key.</typeparam>
    /// <param name="key">The key selector.</param>
    /// <returns>The sorted specification.</returns>
    /// <exception cref="InvalidOperationException">The specification is windowed.</exception>
    public Specification<TEntity> OrderByDescending<TKey>(Expression<Func<TEntity, TKey>> key) =>
        Refine(Criteria, SortOrder<TEntity>.ByDescending(key));

    /// <summary>
    /// Returns a specification that additionally sorts ascending by <paramref name="key"/>.
    /// </summary>
    /// <typeparam name="TKey">The type of the sort key.</typeparam>
    /// <param name="key">The key selector.</param>
    /// <returns>The sorted specification.</returns>
    /// <exception cref="InvalidOperationException">The specification has no order to extend, or is windowed.</exception>
    public Specification<TEntity> ThenBy<TKey>(Expression<Func<TEntity, TKey>> key) =>
        Refine(Criteria, RequireOrder().ThenBy(key));

    /// <summary>
    /// Returns a specification that additionally sorts descending by <paramref name="key"/>.
    /// </summary>
    /// <typeparam name="TKey">The type of the sort key.</typeparam>
    /// <param name="key">The key selector.</param>
    /// <returns>The sorted specification.</returns>
    /// <exception cref="InvalidOperationException">The specification has no order to extend, or is windowed.</exception>
    public Specification<TEntity> ThenByDescending<TKey>(Expression<Func<TEntity, TKey>> key) =>
        Refine(Criteria, RequireOrder().ThenByDescending(key));

    /// <summary>
    /// Returns a specification that skips the first <paramref name="count"/> entities it reads, like LINQ's
    /// <c>Skip</c>: after a <see cref="Take"/>, it also shortens that window.
    /// </summary>
    /// <param name="count">The number of entities to skip.</param>
    /// <returns>The windowed specification.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="count"/> is negative, or the total offset exceeds <see cref="int.MaxValue"/>.
    /// </exception>
    public Specification<TEntity> Skip(int count)
    {
        var (offset, limit) = Skipped(count);

        return new(Criteria, Order, offset, limit);
    }

    /// <summary>
    /// Returns a specification that reads at most <paramref name="count"/> entities, like LINQ's <c>Take</c>: after
    /// another <see cref="Take"/>, the smaller limit wins. <c>Take(0)</c> reads nothing.
    /// </summary>
    /// <param name="count">The maximum number of entities to read.</param>
    /// <returns>The windowed specification.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is negative.</exception>
    public Specification<TEntity> Take(int count) => new(Criteria, Order, Offset, Taken(count));

    /// <summary>
    /// Returns a specification that reads the same entities, in the same order and window, projected through
    /// <paramref name="selector"/>.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection: any type, including scalars such as <c>Select(e =&gt; e.Id)</c>.</typeparam>
    /// <param name="selector">The projection.</param>
    /// <returns>The projecting specification.</returns>
    public Specification<TEntity, TResult> Select<TResult>(Expression<Func<TEntity, TResult>> selector) =>
        new(selector, Criteria, Order, Offset, Limit, distinct: false);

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

    /// <summary>
    /// The window after a <see cref="Skip"/> of <paramref name="count"/>, composed like LINQ.
    /// </summary>
    private protected (int Offset, int? Limit) Skipped(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        var offset = (long)(Offset ?? 0) + count;
        if (offset > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(count), count, $"The total offset exceeds {int.MaxValue}.");

        return ((int)offset, Limit is { } limit ? Math.Max(0, limit - count) : null);
    }

    /// <summary>
    /// The limit after a <see cref="Take"/> of <paramref name="count"/>, composed like LINQ.
    /// </summary>
    private protected int Taken(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        return Limit is { } limit ? Math.Min(limit, count) : count;
    }

    /// <summary>
    /// A specification with other criteria or another order. A window applies to the entities as they were read,
    /// so a windowed specification can't change either.
    /// </summary>
    private Specification<TEntity> Refine(Expression<Func<TEntity, bool>>? criteria, SortOrder<TEntity>? order)
    {
        EnsureNotWindowed();

        return new(criteria, order);
    }

    private void EnsureNotWindowed()
    {
        if (IsWindowed)
        {
            throw new InvalidOperationException(
                "The specification is windowed by Skip or Take, so its criteria and order can no longer change. " +
                "Set the criteria and order first, and call Skip and Take last.");
        }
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
            var rightBody = ParameterRebinder.Rebind(right, parameter);

            return Expression.Lambda<Func<TEntity, bool>>(combine(left.Body, rightBody), parameter);
        }
    }
}

/// <summary>
/// A <see cref="Specification{TEntity}"/> that also projects each entity through <see cref="Selector"/>.
/// </summary>
/// <remarks>
/// <para>
/// Create one with <see cref="Specification{TEntity}.Select{TResult}"/>. The methods that refine the criteria, the
/// order or the window keep the projection; combining with <c>&amp;</c>, <c>|</c> or <c>!</c> does not, so apply
/// <c>Select</c> last.
/// </para>
/// <para>
/// <see cref="Distinct"/> reads each projected value once. SQL <c>DISTINCT</c> can't order by columns outside the
/// projection, so a distinct specification has no order or window, and the paged reads and <c>Count</c> reject
/// it.
/// </para>
/// </remarks>
/// <typeparam name="TEntity">The type of the entity being read.</typeparam>
/// <typeparam name="TResult">The type of the projection: any type, including scalars.</typeparam>
public sealed class Specification<TEntity, TResult> : Specification<TEntity>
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
        : this(selector, criteria, order, offset: null, limit: null, distinct: false)
    {
    }

    internal Specification(
        Expression<Func<TEntity, TResult>> selector,
        Expression<Func<TEntity, bool>>? criteria,
        SortOrder<TEntity>? order,
        int? offset,
        int? limit,
        bool distinct)
        : base(criteria, order, offset, limit)
    {
        ArgumentNullException.ThrowIfNull(selector);

        if (distinct && (order is not null || offset is not null || limit is not null))
        {
            throw new NotSupportedException(
                "A distinct specification can't have an order or a window: SQL DISTINCT can't order by columns " +
                "outside the projection. Read the distinct values, then sort or window them in memory.");
        }

        Selector = selector;
        IsDistinct = distinct;
    }

    /// <summary>
    /// Gets the projection applied to each entity read.
    /// </summary>
    public Expression<Func<TEntity, TResult>> Selector { get; }

    /// <summary>
    /// Gets a value indicating whether each projected value is read once. Set by <see cref="Distinct"/>.
    /// </summary>
    public bool IsDistinct { get; }

    /// <inheritdoc />
    internal override bool IsDistinctProjection => IsDistinct;

    /// <summary>
    /// Returns a specification that reads each projected value once, like SQL <c>SELECT DISTINCT</c>.
    /// </summary>
    /// <returns>The distinct specification.</returns>
    /// <exception cref="NotSupportedException">The specification has an order or a window.</exception>
    public Specification<TEntity, TResult> Distinct() => new(Selector, Criteria, Order, Offset, Limit, distinct: true);

    /// <inheritdoc cref="Specification{TEntity}.And(Expression{Func{TEntity, bool}})" />
    public new Specification<TEntity, TResult> And(Expression<Func<TEntity, bool>> criteria) => Project(base.And(criteria));

    /// <inheritdoc cref="Specification{TEntity}.Or(Expression{Func{TEntity, bool}})" />
    public new Specification<TEntity, TResult> Or(Expression<Func<TEntity, bool>> criteria) => Project(base.Or(criteria));

    /// <inheritdoc cref="Specification{TEntity}.OrderBy(SortOrder{TEntity})" />
    /// <exception cref="NotSupportedException">The specification is distinct and <paramref name="order"/> is not null.</exception>
    public new Specification<TEntity, TResult> OrderBy(SortOrder<TEntity>? order) => Project(base.OrderBy(order));

    /// <inheritdoc cref="Specification{TEntity}.OrderBy{TKey}(Expression{Func{TEntity, TKey}})" />
    /// <exception cref="NotSupportedException">The specification is distinct.</exception>
    public new Specification<TEntity, TResult> OrderBy<TKey>(Expression<Func<TEntity, TKey>> key) =>
        Project(base.OrderBy(key));

    /// <inheritdoc cref="Specification{TEntity}.OrderByDescending{TKey}(Expression{Func{TEntity, TKey}})" />
    /// <exception cref="NotSupportedException">The specification is distinct.</exception>
    public new Specification<TEntity, TResult> OrderByDescending<TKey>(Expression<Func<TEntity, TKey>> key) =>
        Project(base.OrderByDescending(key));

    /// <inheritdoc cref="Specification{TEntity}.ThenBy{TKey}(Expression{Func{TEntity, TKey}})" />
    public new Specification<TEntity, TResult> ThenBy<TKey>(Expression<Func<TEntity, TKey>> key) =>
        Project(base.ThenBy(key));

    /// <inheritdoc cref="Specification{TEntity}.ThenByDescending{TKey}(Expression{Func{TEntity, TKey}})" />
    public new Specification<TEntity, TResult> ThenByDescending<TKey>(Expression<Func<TEntity, TKey>> key) =>
        Project(base.ThenByDescending(key));

    /// <inheritdoc cref="Specification{TEntity}.Skip(int)" />
    /// <exception cref="NotSupportedException">The specification is distinct.</exception>
    public new Specification<TEntity, TResult> Skip(int count)
    {
        var (offset, limit) = Skipped(count);

        return new(Selector, Criteria, Order, offset, limit, IsDistinct);
    }

    /// <inheritdoc cref="Specification{TEntity}.Take(int)" />
    /// <exception cref="NotSupportedException">The specification is distinct.</exception>
    public new Specification<TEntity, TResult> Take(int count) =>
        new(Selector, Criteria, Order, Offset, Taken(count), IsDistinct);

    private Specification<TEntity, TResult> Project(Specification<TEntity> source) =>
        new(Selector, source.Criteria, source.Order, source.Offset, source.Limit, IsDistinct);
}
