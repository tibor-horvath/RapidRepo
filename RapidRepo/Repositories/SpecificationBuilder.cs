using System.Linq.Expressions;

namespace RapidRepo.Repositories;

/// <summary>
/// The starting point of a specification inside a repository read, so the entity type comes from the repository
/// instead of being spelled out.
/// </summary>
/// <remarks>
/// <para>
/// The repository reads that take a <c>Func&lt;SpecificationBuilder&lt;TEntity&gt;, Specification&lt;TEntity&gt;&gt;</c>
/// pass this builder to the lambda, so <c>repository.GetAll(spec =&gt; spec.Where(e =&gt; e.IsActive))</c> needs no
/// <c>Specification&lt;Employee&gt;</c>. The lambda runs once per read, and what it returns is an ordinary
/// <see cref="Specification{TEntity}"/>, so providers see the same expression trees.
/// </para>
/// <para>
/// The builder only starts a specification. Refine the result with the methods of
/// <see cref="Specification{TEntity}"/>, such as <see cref="Specification{TEntity}.And(Expression{Func{TEntity, bool}})"/>,
/// <see cref="Specification{TEntity}.ThenBy{TKey}(Expression{Func{TEntity, TKey}})"/> and
/// <see cref="Specification{TEntity}.Select{TResult}(Expression{Func{TEntity, TResult}})"/>.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// var page = repository.GetAllPaged(
///     spec =&gt; spec.Where(e =&gt; e.IsActive).OrderBy(e =&gt; e.LastName).Select(e =&gt; new { e.Id, e.LastName }),
///     pageIndex: 2);
/// </code>
/// </example>
/// <typeparam name="TEntity">The type of the entity being read.</typeparam>
public readonly struct SpecificationBuilder<TEntity>
{
    /// <summary>
    /// Starts a specification that matches every entity, in the provider's order.
    /// </summary>
    /// <returns>The specification.</returns>
    public Specification<TEntity> All() => new();

    /// <summary>
    /// Starts a specification for the entities that meet <paramref name="criteria"/>.
    /// </summary>
    /// <param name="criteria">The condition.</param>
    /// <returns>The specification.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="criteria"/> is null.</exception>
    public Specification<TEntity> Where(Expression<Func<TEntity, bool>> criteria) =>
        Specification<TEntity>.Where(criteria);

    /// <summary>
    /// Starts a specification that matches every entity, sorted by <paramref name="order"/>.
    /// </summary>
    /// <param name="order">The sort order, or <see langword="null"/> for the provider's order.</param>
    /// <returns>The specification.</returns>
    public Specification<TEntity> OrderBy(SortOrder<TEntity>? order) => new(order: order);

    /// <summary>
    /// Starts a specification that matches every entity, sorted ascending by <paramref name="key"/>.
    /// </summary>
    /// <typeparam name="TKey">The type of the sort key.</typeparam>
    /// <param name="key">The key selector.</param>
    /// <returns>The specification.</returns>
    public Specification<TEntity> OrderBy<TKey>(Expression<Func<TEntity, TKey>> key) => All().OrderBy(key);

    /// <summary>
    /// Starts a specification that matches every entity, sorted descending by <paramref name="key"/>.
    /// </summary>
    /// <typeparam name="TKey">The type of the sort key.</typeparam>
    /// <param name="key">The key selector.</param>
    /// <returns>The specification.</returns>
    public Specification<TEntity> OrderByDescending<TKey>(Expression<Func<TEntity, TKey>> key) =>
        All().OrderByDescending(key);

    /// <summary>
    /// Starts a specification that skips the first <paramref name="count"/> entities, by ascending <c>Id</c>.
    /// </summary>
    /// <param name="count">The number of entities to skip.</param>
    /// <returns>The specification.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is negative.</exception>
    public Specification<TEntity> Skip(int count) => All().Skip(count);

    /// <summary>
    /// Starts a specification that reads at most <paramref name="count"/> entities, by ascending <c>Id</c>.
    /// </summary>
    /// <param name="count">The maximum number of entities to read.</param>
    /// <returns>The specification.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is negative.</exception>
    public Specification<TEntity> Take(int count) => All().Take(count);
}
