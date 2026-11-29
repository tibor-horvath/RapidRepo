using RapidRepo.Dtos;
using RapidRepo.Entities;
using System.Linq.Expressions;

namespace RapidRepo.Repositories.Interfaces;

/// <summary>
/// Represents a generic read-only repository interface for querying entities.
/// </summary>
/// <remarks>
/// <para>
/// The contract is provider-neutral. What to read is a <see cref="Specification{TEntity}"/>: criteria, a
/// declarative <see cref="SortOrder{TEntity}"/> and, for <see cref="Specification{TEntity, TResult}"/>, a projection,
/// all expression trees. How to read travels in a <see cref="ReadOptions"/>, which a provider
/// may subclass to carry its own hints (for example <c>EfReadOptions&lt;TEntity&gt;</c> for includes, tracking and
/// split queries in RapidRepo.EntityFrameworkCore).
/// </para>
/// <para>
/// Unless <see cref="ReadOptions.IncludeDeleted"/> is set, soft-deleted entities are excluded.
/// </para>
/// <para>
/// Every provider translates a common set of conditions (comparisons, <c>&amp;&amp;</c>, <c>||</c>, <c>!</c>, null
/// checks, <see cref="string"/> <c>StartsWith</c>/<c>EndsWith</c>/<c>Contains</c> and <c>Contains</c> on an in-memory
/// collection) and throws <see cref="NotSupportedException"/> for conditions it cannot translate. Filtering, sorting
/// and paging always happen in the store. Selectors run in the store where the provider can translate them; otherwise
/// the provider applies them in memory to the rows it read.
/// </para>
/// <para>
/// Paging without a sort order orders by <c>Id</c>, so every provider returns the same, stable pages, and so does
/// a windowed specification (<see cref="Specification{TEntity}.Skip"/>, <see cref="Specification{TEntity}.Take"/>).
/// Other reads without a sort order return entities in whatever order the provider produces. The paged reads
/// (<c>GetAllPaged</c>, <c>GetSlice</c> and <c>GetSliceAfter</c>) set their own window, so they throw
/// <see cref="ArgumentException"/> for a windowed specification, and <see cref="NotSupportedException"/> for a
/// distinct one.
/// </para>
/// <para>
/// Each read comes in these forms:
/// <list type="bullet">
/// <item>a <see cref="Specification{TEntity}"/>, optional, so <c>GetAll()</c> reads every entity;</item>
/// <item>a builder lambda, <c>GetAll(spec =&gt; spec.Where(e =&gt; e.IsActive))</c>, where the repository supplies the
/// entity type;</item>
/// <item>a condition, for short filters without an order: <c>GetAll(e =&gt; e.IsActive)</c>;</item>
/// <item>a selector, for a projection of every entity without an order: <c>GetAll(e =&gt; new { e.Id })</c>.</item>
/// </list>
/// Anything ordered, or a projection that also filters, takes a specification.
/// </para>
/// <para>
/// Specification projections take any result type, including scalars:
/// <c>GetAll(new Specification&lt;Employee&gt;().Select(e =&gt; e.Id))</c>. The selector overloads require a
/// reference-type result, so that <c>GetAll(e =&gt; e.IsActive)</c> can only mean a condition, never a
/// <see langword="bool"/> projection.
/// </para>
/// </remarks>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
/// <typeparam name="TKey">The type of the entity identifier.</typeparam>
public interface IReadOnlyRepository<TEntity, in TKey>
    where TEntity : BaseEntity<TKey>
    where TKey : notnull
{
    /// <summary>
    /// Checks if an entity with the specified identifier exists.
    /// </summary>
    /// <param name="id">The identifier to look up.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>True if an entity with the specified identifier exists, otherwise false.</returns>
    bool ExistsById(TKey id, ReadOptions? options = null);

    /// <summary>
    /// Asynchronously checks if an entity with the specified identifier exists.
    /// </summary>
    /// <param name="id">The identifier to look up.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>True if an entity with the specified identifier exists, otherwise false.</returns>
    Task<bool> ExistsByIdAsync(TKey id, ReadOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets an entity by its identifier.
    /// </summary>
    /// <param name="id">The identifier of the entity.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The entity with the specified identifier, or null if not found.</returns>
    TEntity? GetById(TKey id, ReadOptions? options = null);

    /// <summary>
    /// Gets a projection of an entity by its identifier.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="id">The identifier of the entity.</param>
    /// <param name="selector">The projection to apply.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The projection of the entity with the specified identifier, or the default value if not found.</returns>
    TResult? GetById<TResult>(TKey id, Expression<Func<TEntity, TResult>> selector, ReadOptions? options = null);

    /// <summary>
    /// Asynchronously gets an entity by its identifier.
    /// </summary>
    /// <param name="id">The identifier of the entity.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The entity with the specified identifier, or null if not found.</returns>
    Task<TEntity?> GetByIdAsync(TKey id, ReadOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets a projection of an entity by its identifier.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="id">The identifier of the entity.</param>
    /// <param name="selector">The projection to apply.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The projection of the entity with the specified identifier, or the default value if not found.</returns>
    Task<TResult?> GetByIdAsync<TResult>(
        TKey id,
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the entities with the specified identifiers. Identifiers without an entity are skipped.
    /// </summary>
    /// <param name="ids">The identifiers of the entities.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The entities found.</returns>
    IEnumerable<TEntity> GetByIds(IEnumerable<TKey> ids, ReadOptions? options = null);

    /// <summary>
    /// Gets projections of the entities with the specified identifiers. Identifiers without an entity are skipped.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="ids">The identifiers of the entities.</param>
    /// <param name="selector">The projection to apply.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The projections of the entities found.</returns>
    IEnumerable<TResult> GetByIds<TResult>(
        IEnumerable<TKey> ids,
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null);

    /// <summary>
    /// Asynchronously gets the entities with the specified identifiers. Identifiers without an entity are skipped.
    /// </summary>
    /// <param name="ids">The identifiers of the entities.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The entities found.</returns>
    Task<IEnumerable<TEntity>> GetByIdsAsync(
        IEnumerable<TKey> ids,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets projections of the entities with the specified identifiers. Identifiers without an
    /// entity are skipped.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="ids">The identifiers of the entities.</param>
    /// <param name="selector">The projection to apply.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The projections of the entities found.</returns>
    Task<IEnumerable<TResult>> GetByIdsAsync<TResult>(
        IEnumerable<TKey> ids,
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if any entity matches the condition.
    /// </summary>
    /// <param name="condition">The condition to filter entities.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>True if any entity matches, otherwise false.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="condition"/> is null.</exception>
    bool Any(Expression<Func<TEntity, bool>> condition, ReadOptions? options = null);

    /// <summary>
    /// Checks if any entity matches the specification.
    /// </summary>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its order is used only to place its
    /// window.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>True if any entity matches, otherwise false.</returns>
    bool Any(Specification<TEntity>? specification = null, ReadOptions? options = null);

    /// <summary>
    /// Checks if any entity matches the specification.
    /// </summary>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>. Its order is used only to place its window.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>True if any entity matches, otherwise false.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    bool Any(Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build, ReadOptions? options = null);

    /// <summary>
    /// Asynchronously checks if any entity matches the condition.
    /// </summary>
    /// <param name="condition">The condition to filter entities.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>True if any entity matches, otherwise false.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="condition"/> is null.</exception>
    Task<bool> AnyAsync(
        Expression<Func<TEntity, bool>> condition,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously checks if any entity matches the specification.
    /// </summary>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its order is used only to place its
    /// window.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>True if any entity matches, otherwise false.</returns>
    Task<bool> AnyAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously checks if any entity matches the specification.
    /// </summary>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>. Its order is used only to place its window.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>True if any entity matches, otherwise false.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    Task<bool> AnyAsync(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Counts the entities that match the condition, as a <see langword="long"/>, so the count can't overflow.
    /// </summary>
    /// <param name="condition">The condition to filter entities, or <see langword="null"/> for all entities.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The number of matching entities.</returns>
    long Count(Expression<Func<TEntity, bool>>? condition, ReadOptions? options = null);

    /// <summary>
    /// Counts the entities that match the specification, as a <see langword="long"/>, so the count can't overflow.
    /// </summary>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The number of matching entities.</returns>
    /// <exception cref="NotSupportedException">The specification is a distinct projection.</exception>
    long Count(Specification<TEntity>? specification = null, ReadOptions? options = null);

    /// <summary>
    /// Counts the entities that match the specification, as a <see langword="long"/>, so the count can't overflow.
    /// </summary>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>. Its order is used only to place its window.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The number of matching entities.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    long Count(Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build, ReadOptions? options = null);

    /// <summary>
    /// Asynchronously counts the entities that match the condition, as a <see langword="long"/>, so the count
    /// can't overflow.
    /// </summary>
    /// <param name="condition">The condition to filter entities, or <see langword="null"/> for all entities.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The number of matching entities.</returns>
    Task<long> CountAsync(
        Expression<Func<TEntity, bool>>? condition,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously counts the entities that match the specification, as a <see langword="long"/>, so the
    /// count can't overflow.
    /// </summary>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The number of matching entities.</returns>
    /// <exception cref="NotSupportedException">The specification is a distinct projection.</exception>
    Task<long> CountAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously counts the entities that match the specification, as a <see langword="long"/>, so the
    /// count can't overflow.
    /// </summary>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>. Its order is used only to place its window.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The number of matching entities.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    Task<long> CountAsync(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the first entity that matches the condition, or null if there is none.
    /// </summary>
    /// <param name="condition">The condition to filter entities, or <see langword="null"/> for all entities.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The first matching entity, or null.</returns>
    TEntity? GetFirstOrDefault(Expression<Func<TEntity, bool>>? condition, ReadOptions? options = null);

    /// <summary>
    /// Gets the projection of the first entity, or the default value if there is none.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="selector">The projection to apply.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The projection of the first matching entity, or the default value.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="selector"/> is null.</exception>
    TResult? GetFirstOrDefault<TResult>(Expression<Func<TEntity, TResult>> selector, ReadOptions? options = null)
        where TResult : class;

    /// <summary>
    /// Gets the first entity that matches the specification, in its order, or null if there is none.
    /// </summary>
    /// <param name="specification">The specification, or <see langword="null"/> for all entities.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The first matching entity, or null.</returns>
    TEntity? GetFirstOrDefault(Specification<TEntity>? specification = null, ReadOptions? options = null);

    /// <summary>
    /// Gets the projection of the first entity that matches the specification, in its order, or the default value if
    /// there is none.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="specification">The projecting specification.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The projection of the first matching entity, or the default value.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="specification"/> is null.</exception>
    TResult? GetFirstOrDefault<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null);

    /// <summary>
    /// Gets the first entity that matches the specification, in its order, or null if there is none.
    /// </summary>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The first matching entity, or null.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    TEntity? GetFirstOrDefault(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null);

    /// <summary>
    /// Gets the projection of the first entity that matches the specification, in its order, or the default value if
    /// there is none.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The projection of the first matching entity, or the default value.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    TResult? GetFirstOrDefault<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        ReadOptions? options = null);

    /// <summary>
    /// Asynchronously gets the first entity that matches the condition, or null if there is none.
    /// </summary>
    /// <param name="condition">The condition to filter entities, or <see langword="null"/> for all entities.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The first matching entity, or null.</returns>
    Task<TEntity?> GetFirstOrDefaultAsync(
        Expression<Func<TEntity, bool>>? condition,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets the projection of the first entity, or the default value if there is none.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="selector">The projection to apply.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The projection of the first matching entity, or the default value.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="selector"/> is null.</exception>
    Task<TResult?> GetFirstOrDefaultAsync<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : class;

    /// <summary>
    /// Asynchronously gets the first entity that matches the specification, in its order, or null if there is none.
    /// </summary>
    /// <param name="specification">The specification, or <see langword="null"/> for all entities.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The first matching entity, or null.</returns>
    Task<TEntity?> GetFirstOrDefaultAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets the projection of the first entity that matches the specification, in its order, or the
    /// default value if there is none.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="specification">The projecting specification.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The projection of the first matching entity, or the default value.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="specification"/> is null.</exception>
    Task<TResult?> GetFirstOrDefaultAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets the first entity that matches the specification, in its order, or null if there is none.
    /// </summary>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The first matching entity, or null.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    Task<TEntity?> GetFirstOrDefaultAsync(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets the projection of the first entity that matches the specification, in its order, or the
    /// default value if there is none.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The projection of the first matching entity, or the default value.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    Task<TResult?> GetFirstOrDefaultAsync<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the first entity that matches the condition.
    /// </summary>
    /// <param name="condition">The condition to filter entities, or <see langword="null"/> for all entities.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The first matching entity.</returns>
    /// <exception cref="InvalidOperationException">Thrown when no entity matches.</exception>
    TEntity GetFirst(Expression<Func<TEntity, bool>>? condition, ReadOptions? options = null);

    /// <summary>
    /// Gets the projection of the first entity.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="selector">The projection to apply.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The projection of the first matching entity.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="selector"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when no entity matches.</exception>
    TResult GetFirst<TResult>(Expression<Func<TEntity, TResult>> selector, ReadOptions? options = null)
        where TResult : class;

    /// <summary>
    /// Gets the first entity that matches the specification, in its order.
    /// </summary>
    /// <param name="specification">The specification, or <see langword="null"/> for all entities.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The first matching entity.</returns>
    /// <exception cref="InvalidOperationException">Thrown when no entity matches.</exception>
    TEntity GetFirst(Specification<TEntity>? specification = null, ReadOptions? options = null);

    /// <summary>
    /// Gets the projection of the first entity that matches the specification, in its order.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="specification">The projecting specification.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The projection of the first matching entity.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="specification"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when no entity matches.</exception>
    TResult GetFirst<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null);

    /// <summary>
    /// Gets the first entity that matches the specification, in its order.
    /// </summary>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The first matching entity.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    /// <exception cref="InvalidOperationException">Thrown when no entity matches.</exception>
    TEntity GetFirst(Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build, ReadOptions? options = null);

    /// <summary>
    /// Gets the projection of the first entity that matches the specification, in its order.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The projection of the first matching entity.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    /// <exception cref="InvalidOperationException">Thrown when no entity matches.</exception>
    TResult GetFirst<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        ReadOptions? options = null);

    /// <summary>
    /// Asynchronously gets the first entity that matches the condition.
    /// </summary>
    /// <param name="condition">The condition to filter entities, or <see langword="null"/> for all entities.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The first matching entity.</returns>
    /// <exception cref="InvalidOperationException">Thrown when no entity matches.</exception>
    Task<TEntity> GetFirstAsync(
        Expression<Func<TEntity, bool>>? condition,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets the projection of the first entity.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="selector">The projection to apply.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The projection of the first matching entity.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="selector"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when no entity matches.</exception>
    Task<TResult> GetFirstAsync<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : class;

    /// <summary>
    /// Asynchronously gets the first entity that matches the specification, in its order.
    /// </summary>
    /// <param name="specification">The specification, or <see langword="null"/> for all entities.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The first matching entity.</returns>
    /// <exception cref="InvalidOperationException">Thrown when no entity matches.</exception>
    Task<TEntity> GetFirstAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets the projection of the first entity that matches the specification, in its order.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="specification">The projecting specification.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The projection of the first matching entity.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="specification"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when no entity matches.</exception>
    Task<TResult> GetFirstAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets the first entity that matches the specification, in its order.
    /// </summary>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The first matching entity.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    /// <exception cref="InvalidOperationException">Thrown when no entity matches.</exception>
    Task<TEntity> GetFirstAsync(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets the projection of the first entity that matches the specification, in its order.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The projection of the first matching entity.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    /// <exception cref="InvalidOperationException">Thrown when no entity matches.</exception>
    Task<TResult> GetFirstAsync<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the only entity that matches the condition, or null if there is none.
    /// </summary>
    /// <param name="condition">The condition to filter entities, or <see langword="null"/> for all entities.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The only matching entity, or null.</returns>
    /// <exception cref="InvalidOperationException">Thrown when more than one entity matches.</exception>
    TEntity? GetSingleOrDefault(Expression<Func<TEntity, bool>>? condition, ReadOptions? options = null);

    /// <summary>
    /// Gets the projection of the only entity, or the default value if there is none.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="selector">The projection to apply.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The projection of the only matching entity, or the default value.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="selector"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when more than one entity matches.</exception>
    TResult? GetSingleOrDefault<TResult>(Expression<Func<TEntity, TResult>> selector, ReadOptions? options = null)
        where TResult : class;

    /// <summary>
    /// Gets the only entity that matches the specification, or null if there is none.
    /// </summary>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its order is used only to place its
    /// window.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The only matching entity, or null.</returns>
    /// <exception cref="InvalidOperationException">Thrown when more than one entity matches.</exception>
    TEntity? GetSingleOrDefault(Specification<TEntity>? specification = null, ReadOptions? options = null);

    /// <summary>
    /// Gets the projection of the only entity that matches the specification, or the default value if there is none.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="specification">
    /// The projecting specification. Its order is used only to place its window.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The projection of the only matching entity, or the default value.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="specification"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when more than one entity matches.</exception>
    TResult? GetSingleOrDefault<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null);

    /// <summary>
    /// Gets the only entity that matches the specification, or null if there is none.
    /// </summary>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>. Its order is used only to place its window.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The only matching entity, or null.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    /// <exception cref="InvalidOperationException">Thrown when more than one entity matches.</exception>
    TEntity? GetSingleOrDefault(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null);

    /// <summary>
    /// Gets the projection of the only entity that matches the specification, or the default value if there is none.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>. Its order is used only to place its window.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The projection of the only matching entity, or the default value.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    /// <exception cref="InvalidOperationException">Thrown when more than one entity matches.</exception>
    TResult? GetSingleOrDefault<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        ReadOptions? options = null);

    /// <summary>
    /// Asynchronously gets the only entity that matches the condition, or null if there is none.
    /// </summary>
    /// <param name="condition">The condition to filter entities, or <see langword="null"/> for all entities.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The only matching entity, or null.</returns>
    /// <exception cref="InvalidOperationException">Thrown when more than one entity matches.</exception>
    Task<TEntity?> GetSingleOrDefaultAsync(
        Expression<Func<TEntity, bool>>? condition,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets the projection of the only entity, or the default value if there is none.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="selector">The projection to apply.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The projection of the only matching entity, or the default value.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="selector"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when more than one entity matches.</exception>
    Task<TResult?> GetSingleOrDefaultAsync<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : class;

    /// <summary>
    /// Asynchronously gets the only entity that matches the specification, or null if there is none.
    /// </summary>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its order is used only to place its
    /// window.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The only matching entity, or null.</returns>
    /// <exception cref="InvalidOperationException">Thrown when more than one entity matches.</exception>
    Task<TEntity?> GetSingleOrDefaultAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets the projection of the only entity that matches the specification, or the default value if
    /// there is none.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="specification">
    /// The projecting specification. Its order is used only to place its window.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The projection of the only matching entity, or the default value.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="specification"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when more than one entity matches.</exception>
    Task<TResult?> GetSingleOrDefaultAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets the only entity that matches the specification, or null if there is none.
    /// </summary>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>. Its order is used only to place its window.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The only matching entity, or null.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    /// <exception cref="InvalidOperationException">Thrown when more than one entity matches.</exception>
    Task<TEntity?> GetSingleOrDefaultAsync(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets the projection of the only entity that matches the specification, or the default value if
    /// there is none.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>. Its order is used only to place its window.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The projection of the only matching entity, or the default value.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    /// <exception cref="InvalidOperationException">Thrown when more than one entity matches.</exception>
    Task<TResult?> GetSingleOrDefaultAsync<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the only entity that matches the condition.
    /// </summary>
    /// <param name="condition">The condition to filter entities, or <see langword="null"/> for all entities.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The only matching entity.</returns>
    /// <exception cref="InvalidOperationException">Thrown when no entity, or more than one, matches.</exception>
    TEntity GetSingle(Expression<Func<TEntity, bool>>? condition, ReadOptions? options = null);

    /// <summary>
    /// Gets the projection of the only entity.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="selector">The projection to apply.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The projection of the only matching entity.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="selector"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when no entity, or more than one, matches.</exception>
    TResult GetSingle<TResult>(Expression<Func<TEntity, TResult>> selector, ReadOptions? options = null)
        where TResult : class;

    /// <summary>
    /// Gets the only entity that matches the specification.
    /// </summary>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its order is used only to place its
    /// window.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The only matching entity.</returns>
    /// <exception cref="InvalidOperationException">Thrown when no entity, or more than one, matches.</exception>
    TEntity GetSingle(Specification<TEntity>? specification = null, ReadOptions? options = null);

    /// <summary>
    /// Gets the projection of the only entity that matches the specification.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="specification">
    /// The projecting specification. Its order is used only to place its window.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The projection of the only matching entity.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="specification"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when no entity, or more than one, matches.</exception>
    TResult GetSingle<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null);

    /// <summary>
    /// Gets the only entity that matches the specification.
    /// </summary>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>. Its order is used only to place its window.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The only matching entity.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    /// <exception cref="InvalidOperationException">Thrown when no entity, or more than one, matches.</exception>
    TEntity GetSingle(Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build, ReadOptions? options = null);

    /// <summary>
    /// Gets the projection of the only entity that matches the specification.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>. Its order is used only to place its window.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The projection of the only matching entity.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    /// <exception cref="InvalidOperationException">Thrown when no entity, or more than one, matches.</exception>
    TResult GetSingle<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        ReadOptions? options = null);

    /// <summary>
    /// Asynchronously gets the only entity that matches the condition.
    /// </summary>
    /// <param name="condition">The condition to filter entities, or <see langword="null"/> for all entities.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The only matching entity.</returns>
    /// <exception cref="InvalidOperationException">Thrown when no entity, or more than one, matches.</exception>
    Task<TEntity> GetSingleAsync(
        Expression<Func<TEntity, bool>>? condition,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets the projection of the only entity.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="selector">The projection to apply.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The projection of the only matching entity.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="selector"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when no entity, or more than one, matches.</exception>
    Task<TResult> GetSingleAsync<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : class;

    /// <summary>
    /// Asynchronously gets the only entity that matches the specification.
    /// </summary>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its order is used only to place its
    /// window.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The only matching entity.</returns>
    /// <exception cref="InvalidOperationException">Thrown when no entity, or more than one, matches.</exception>
    Task<TEntity> GetSingleAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets the projection of the only entity that matches the specification.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="specification">
    /// The projecting specification. Its order is used only to place its window.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The projection of the only matching entity.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="specification"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when no entity, or more than one, matches.</exception>
    Task<TResult> GetSingleAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets the only entity that matches the specification.
    /// </summary>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>. Its order is used only to place its window.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The only matching entity.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    /// <exception cref="InvalidOperationException">Thrown when no entity, or more than one, matches.</exception>
    Task<TEntity> GetSingleAsync(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets the projection of the only entity that matches the specification.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>. Its order is used only to place its window.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The projection of the only matching entity.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    /// <exception cref="InvalidOperationException">Thrown when no entity, or more than one, matches.</exception>
    Task<TResult> GetSingleAsync<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the entities that match the condition.
    /// </summary>
    /// <param name="condition">The condition to filter entities, or <see langword="null"/> for all entities.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The matching entities.</returns>
    IEnumerable<TEntity> GetAll(Expression<Func<TEntity, bool>>? condition, ReadOptions? options = null);

    /// <summary>
    /// Gets the projections of all entities.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="selector">The projection to apply.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The projections of the matching entities.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="selector"/> is null.</exception>
    IEnumerable<TResult> GetAll<TResult>(Expression<Func<TEntity, TResult>> selector, ReadOptions? options = null)
        where TResult : class;

    /// <summary>
    /// Gets the entities that match the specification, in its order.
    /// </summary>
    /// <param name="specification">The specification, or <see langword="null"/> for all entities.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The matching entities.</returns>
    IEnumerable<TEntity> GetAll(Specification<TEntity>? specification = null, ReadOptions? options = null);

    /// <summary>
    /// Gets the projections of the entities that match the specification, in its order.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="specification">The projecting specification.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The projections of the matching entities.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="specification"/> is null.</exception>
    IEnumerable<TResult> GetAll<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null);

    /// <summary>
    /// Gets the entities that match the specification, in its order.
    /// </summary>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The matching entities.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    IEnumerable<TEntity> GetAll(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null);

    /// <summary>
    /// Gets the projections of the entities that match the specification, in its order.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The projections of the matching entities.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    IEnumerable<TResult> GetAll<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        ReadOptions? options = null);

    /// <summary>
    /// Asynchronously gets the entities that match the condition.
    /// </summary>
    /// <param name="condition">The condition to filter entities, or <see langword="null"/> for all entities.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The matching entities.</returns>
    Task<IEnumerable<TEntity>> GetAllAsync(
        Expression<Func<TEntity, bool>>? condition,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets the projections of all entities.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="selector">The projection to apply.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The projections of the matching entities.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="selector"/> is null.</exception>
    Task<IEnumerable<TResult>> GetAllAsync<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : class;

    /// <summary>
    /// Asynchronously gets the entities that match the specification, in its order.
    /// </summary>
    /// <param name="specification">The specification, or <see langword="null"/> for all entities.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The matching entities.</returns>
    Task<IEnumerable<TEntity>> GetAllAsync(
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets the projections of the entities that match the specification, in its order.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="specification">The projecting specification.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The projections of the matching entities.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="specification"/> is null.</exception>
    Task<IEnumerable<TResult>> GetAllAsync<TResult>(
        Specification<TEntity, TResult> specification,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets the entities that match the specification, in its order.
    /// </summary>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The matching entities.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    Task<IEnumerable<TEntity>> GetAllAsync(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets the projections of the entities that match the specification, in its order.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The projections of the matching entities.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    Task<IEnumerable<TResult>> GetAllAsync<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets one page of the entities that match the condition, ordered by <c>Id</c>.
    /// </summary>
    /// <param name="condition">The condition to filter entities, or <see langword="null"/> for all entities.</param>
    /// <param name="pageIndex">The 1-based page number.</param>
    /// <param name="pageSize">The number of entities per page.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The page, with the total number of matching entities.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="pageIndex"/> or <paramref name="pageSize"/> is less than 1.
    /// </exception>
    Paged<TEntity> GetAllPaged(
        Expression<Func<TEntity, bool>>? condition,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null);

    /// <summary>
    /// Gets one page of the projections of all entities, ordered by <c>Id</c>.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="selector">The projection to apply.</param>
    /// <param name="pageIndex">The 1-based page number.</param>
    /// <param name="pageSize">The number of entities per page.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The page, with the total number of matching entities.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="selector"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="pageIndex"/> or <paramref name="pageSize"/> is less than 1.
    /// </exception>
    Paged<TResult> GetAllPaged<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null)
        where TResult : class;

    /// <summary>
    /// Gets one page of the entities that match the specification, in its order, or by <c>Id</c> when it has none.
    /// </summary>
    /// <param name="specification">The specification, or <see langword="null"/> for all entities.</param>
    /// <param name="pageIndex">The 1-based page number.</param>
    /// <param name="pageSize">The number of entities per page.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The page, with the total number of matching entities.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="pageIndex"/> or <paramref name="pageSize"/> is less than 1.
    /// </exception>
    Paged<TEntity> GetAllPaged(
        Specification<TEntity>? specification = null,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null);

    /// <summary>
    /// Gets one page of the projections of the entities that match the specification, in its order, or by <c>Id</c>
    /// when it has none.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="specification">The projecting specification.</param>
    /// <param name="pageIndex">The 1-based page number.</param>
    /// <param name="pageSize">The number of entities per page.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The page, with the total number of matching entities.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="specification"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="pageIndex"/> or <paramref name="pageSize"/> is less than 1.
    /// </exception>
    Paged<TResult> GetAllPaged<TResult>(
        Specification<TEntity, TResult> specification,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null);

    /// <summary>
    /// Gets one page of the entities that match the specification, in its order, or by <c>Id</c> when it has none.
    /// </summary>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="pageIndex">The 1-based page number.</param>
    /// <param name="pageSize">The number of entities per page.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The page, with the total number of matching entities.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="pageIndex"/> or <paramref name="pageSize"/> is less than 1.
    /// </exception>
    Paged<TEntity> GetAllPaged(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null);

    /// <summary>
    /// Gets one page of the projections of the entities that match the specification, in its order, or by <c>Id</c>
    /// when it has none.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="pageIndex">The 1-based page number.</param>
    /// <param name="pageSize">The number of entities per page.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The page, with the total number of matching entities.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="pageIndex"/> or <paramref name="pageSize"/> is less than 1.
    /// </exception>
    Paged<TResult> GetAllPaged<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null);

    /// <summary>
    /// Asynchronously gets one page of the entities that match the condition, ordered by <c>Id</c>.
    /// </summary>
    /// <param name="condition">The condition to filter entities, or <see langword="null"/> for all entities.</param>
    /// <param name="pageIndex">The 1-based page number.</param>
    /// <param name="pageSize">The number of entities per page.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The page, with the total number of matching entities.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="pageIndex"/> or <paramref name="pageSize"/> is less than 1.
    /// </exception>
    Task<Paged<TEntity>> GetAllPagedAsync(
        Expression<Func<TEntity, bool>>? condition,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets one page of the projections of all entities, ordered by <c>Id</c>.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="selector">The projection to apply.</param>
    /// <param name="pageIndex">The 1-based page number.</param>
    /// <param name="pageSize">The number of entities per page.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The page, with the total number of matching entities.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="selector"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="pageIndex"/> or <paramref name="pageSize"/> is less than 1.
    /// </exception>
    Task<Paged<TResult>> GetAllPagedAsync<TResult>(
        Expression<Func<TEntity, TResult>> selector,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
        where TResult : class;

    /// <summary>
    /// Asynchronously gets one page of the entities that match the specification, in its order, or by <c>Id</c> when it
    /// has none.
    /// </summary>
    /// <param name="specification">The specification, or <see langword="null"/> for all entities.</param>
    /// <param name="pageIndex">The 1-based page number.</param>
    /// <param name="pageSize">The number of entities per page.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The page, with the total number of matching entities.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="pageIndex"/> or <paramref name="pageSize"/> is less than 1.
    /// </exception>
    Task<Paged<TEntity>> GetAllPagedAsync(
        Specification<TEntity>? specification = null,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets one page of the projections of the entities that match the specification, in its order, or
    /// by <c>Id</c> when it has none.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="specification">The projecting specification.</param>
    /// <param name="pageIndex">The 1-based page number.</param>
    /// <param name="pageSize">The number of entities per page.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The page, with the total number of matching entities.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="specification"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="pageIndex"/> or <paramref name="pageSize"/> is less than 1.
    /// </exception>
    Task<Paged<TResult>> GetAllPagedAsync<TResult>(
        Specification<TEntity, TResult> specification,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets one page of the entities that match the specification, in its order, or by <c>Id</c> when it
    /// has none.
    /// </summary>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="pageIndex">The 1-based page number.</param>
    /// <param name="pageSize">The number of entities per page.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The page, with the total number of matching entities.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="pageIndex"/> or <paramref name="pageSize"/> is less than 1.
    /// </exception>
    Task<Paged<TEntity>> GetAllPagedAsync(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously gets one page of the projections of the entities that match the specification, in its order, or
    /// by <c>Id</c> when it has none.
    /// </summary>
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="pageIndex">The 1-based page number.</param>
    /// <param name="pageSize">The number of entities per page.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The page, with the total number of matching entities.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="build"/> is null, or returns null.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="pageIndex"/> or <paramref name="pageSize"/> is less than 1.
    /// </exception>
    Task<Paged<TResult>> GetAllPagedAsync<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the largest value of <paramref name="selector"/> among the entities that match the specification.
    /// </summary>
    /// <remarks>
    /// As in LINQ, an empty set throws for a non-nullable <typeparamref name="TValue"/>, and returns
    /// <see langword="null"/> for a nullable one: <c>Max(o =&gt; (decimal?)o.Price)</c>.
    /// </remarks>
    /// <typeparam name="TValue">The type of the value.</typeparam>
    /// <param name="selector">The value to compare, such as <c>o =&gt; o.CreatedAt</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The largest value.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="selector"/> is null.</exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when no entity matches and <typeparamref name="TValue"/> is not nullable.
    /// </exception>
    TValue Max<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null);

    /// <inheritdoc cref="Max{TValue}(Expression{Func{TEntity, TValue}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to compare, such as <c>o =&gt; o.CreatedAt</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="selector"/> or <paramref name="build"/> is null, or <paramref name="build"/>
    /// returns null.
    /// </exception>
    TValue Max<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null);

    /// <inheritdoc cref="Max{TValue}(Expression{Func{TEntity, TValue}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to compare, such as <c>o =&gt; o.CreatedAt</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<TValue> MaxAsync<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc cref="Max{TValue}(Expression{Func{TEntity, TValue}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <param name="selector">The value to compare, such as <c>o =&gt; o.CreatedAt</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<TValue> MaxAsync<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the smallest value of <paramref name="selector"/> among the entities that match the specification.
    /// </summary>
    /// <remarks>
    /// As in LINQ, an empty set throws for a non-nullable <typeparamref name="TValue"/>, and returns
    /// <see langword="null"/> for a nullable one: <c>Min(o =&gt; (decimal?)o.Price)</c>.
    /// </remarks>
    /// <typeparam name="TValue">The type of the value.</typeparam>
    /// <param name="selector">The value to compare, such as <c>o =&gt; o.CreatedAt</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The smallest value.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="selector"/> is null.</exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when no entity matches and <typeparamref name="TValue"/> is not nullable.
    /// </exception>
    TValue Min<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null);

    /// <inheritdoc cref="Min{TValue}(Expression{Func{TEntity, TValue}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to compare, such as <c>o =&gt; o.CreatedAt</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="selector"/> or <paramref name="build"/> is null, or <paramref name="build"/>
    /// returns null.
    /// </exception>
    TValue Min<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null);

    /// <inheritdoc cref="Min{TValue}(Expression{Func{TEntity, TValue}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to compare, such as <c>o =&gt; o.CreatedAt</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<TValue> MinAsync<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc cref="Min{TValue}(Expression{Func{TEntity, TValue}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <param name="selector">The value to compare, such as <c>o =&gt; o.CreatedAt</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<TValue> MinAsync<TValue>(
        Expression<Func<TEntity, TValue>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets one slice of the entities that match the specification, in its order, or by <c>Id</c> when it has none.
    /// Unlike <c>GetAllPaged</c>, it doesn't count the matching entities: it reads one entity more than
    /// <paramref name="pageSize"/> to tell whether another slice follows.
    /// </summary>
    /// <param name="specification">The specification, or <see langword="null"/> for all entities.</param>
    /// <param name="pageIndex">The 1-based page number.</param>
    /// <param name="pageSize">The number of entities per slice.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The slice.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="pageIndex"/> or <paramref name="pageSize"/> is less than 1, or
    /// <paramref name="pageSize"/> is <see cref="int.MaxValue"/>.
    /// </exception>
    /// <exception cref="ArgumentException">Thrown when the specification is windowed: paging owns the window.</exception>
    /// <exception cref="NotSupportedException">Thrown when the specification is a distinct projection.</exception>
    Slice<TEntity> GetSlice(
        Specification<TEntity>? specification = null,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null);

    /// <inheritdoc cref="GetSlice(Specification{TEntity}, int, int, ReadOptions)" />
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="specification">The projecting specification.</param>
    /// <param name="pageIndex">The 1-based page number.</param>
    /// <param name="pageSize">The number of items per slice.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="specification"/> is null.</exception>
    Slice<TResult> GetSlice<TResult>(
        Specification<TEntity, TResult> specification,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null);

    /// <inheritdoc cref="GetSlice(Specification{TEntity}, int, int, ReadOptions)" />
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="pageIndex">The 1-based page number.</param>
    /// <param name="pageSize">The number of entities per slice.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="build"/> is null, or returns null.</exception>
    Slice<TEntity> GetSlice(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null);

    /// <inheritdoc cref="GetSlice(Specification{TEntity}, int, int, ReadOptions)" />
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="build">
    /// Builds the projecting specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive).Select(e =&gt; e.Name)</c>.
    /// </param>
    /// <param name="pageIndex">The 1-based page number.</param>
    /// <param name="pageSize">The number of items per slice.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="build"/> is null, or returns null.</exception>
    Slice<TResult> GetSlice<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null);

    /// <inheritdoc cref="GetSlice(Specification{TEntity}, int, int, ReadOptions)" />
    /// <param name="specification">The specification, or <see langword="null"/> for all entities.</param>
    /// <param name="pageIndex">The 1-based page number.</param>
    /// <param name="pageSize">The number of entities per slice.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<Slice<TEntity>> GetSliceAsync(
        Specification<TEntity>? specification = null,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc cref="GetSlice{TResult}(Specification{TEntity, TResult}, int, int, ReadOptions)" />
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="specification">The projecting specification.</param>
    /// <param name="pageIndex">The 1-based page number.</param>
    /// <param name="pageSize">The number of items per slice.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<Slice<TResult>> GetSliceAsync<TResult>(
        Specification<TEntity, TResult> specification,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc cref="GetSlice(Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, int, int, ReadOptions)" />
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="pageIndex">The 1-based page number.</param>
    /// <param name="pageSize">The number of entities per slice.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<Slice<TEntity>> GetSliceAsync(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc cref="GetSlice{TResult}(Func{SpecificationBuilder{TEntity}, Specification{TEntity, TResult}}, int, int, ReadOptions)" />
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="build">
    /// Builds the projecting specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive).Select(e =&gt; e.Name)</c>.
    /// </param>
    /// <param name="pageIndex">The 1-based page number.</param>
    /// <param name="pageSize">The number of items per slice.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<Slice<TResult>> GetSliceAsync<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the slice of the entities that match the specification after <paramref name="after"/>, in the
    /// specification's order with <c>Id</c> appended as the final tie-breaker (keyset paging). Unlike offset
    /// paging, it reads at the same speed however deep it goes, and rows added or removed between reads don't make
    /// it skip or repeat rows. That holds while the sort-key values of the rows stay the same: a row whose sort key
    /// changes between reads can be skipped or read twice.
    /// </summary>
    /// <remarks>
    /// Pass <see cref="Slice{T}.Next"/> of one slice as <paramref name="after"/> to read the next. The sort keys must
    /// be non-nullable properties or fields of the entity, because databases sort <c>NULL</c> differently.
    /// </remarks>
    /// <param name="specification">The specification, or <see langword="null"/> for all entities by <c>Id</c>.</param>
    /// <param name="after">The cursor of the previous slice, or <see langword="null"/> for the first slice.</param>
    /// <param name="pageSize">The number of entities per slice.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The slice, with the cursor of the next one.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="pageSize"/> is less than 1, or is <see cref="int.MaxValue"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when the specification is windowed, or <paramref name="after"/> belongs to another order.
    /// </exception>
    /// <exception cref="NotSupportedException">
    /// Thrown when the specification is a distinct projection, or a sort key is not a non-nullable property or field.
    /// </exception>
    Slice<TEntity> GetSliceAfter(
        Specification<TEntity>? specification,
        KeysetCursor? after,
        int pageSize = 10,
        ReadOptions? options = null);

    /// <inheritdoc cref="GetSliceAfter(Specification{TEntity}, KeysetCursor, int, ReadOptions)" />
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="specification">The projecting specification.</param>
    /// <param name="after">The cursor of the previous slice, or <see langword="null"/> for the first slice.</param>
    /// <param name="pageSize">The number of items per slice.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="specification"/> is null.</exception>
    Slice<TResult> GetSliceAfter<TResult>(
        Specification<TEntity, TResult> specification,
        KeysetCursor? after,
        int pageSize = 10,
        ReadOptions? options = null);

    /// <inheritdoc cref="GetSliceAfter(Specification{TEntity}, KeysetCursor, int, ReadOptions)" />
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.OrderByDescending(e =&gt; e.CreatedAt)</c>.
    /// </param>
    /// <param name="after">The cursor of the previous slice, or <see langword="null"/> for the first slice.</param>
    /// <param name="pageSize">The number of entities per slice.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="build"/> is null, or returns null.</exception>
    Slice<TEntity> GetSliceAfter(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        KeysetCursor? after,
        int pageSize = 10,
        ReadOptions? options = null);

    /// <inheritdoc cref="GetSliceAfter(Specification{TEntity}, KeysetCursor, int, ReadOptions)" />
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="build">
    /// Builds the projecting specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.OrderByDescending(e =&gt; e.CreatedAt).Select(e =&gt; e.Name)</c>.
    /// </param>
    /// <param name="after">The cursor of the previous slice, or <see langword="null"/> for the first slice.</param>
    /// <param name="pageSize">The number of items per slice.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="build"/> is null, or returns null.</exception>
    Slice<TResult> GetSliceAfter<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        KeysetCursor? after,
        int pageSize = 10,
        ReadOptions? options = null);

    /// <inheritdoc cref="GetSliceAfter(Specification{TEntity}, KeysetCursor, int, ReadOptions)" />
    /// <param name="specification">The specification, or <see langword="null"/> for all entities by <c>Id</c>.</param>
    /// <param name="after">The cursor of the previous slice, or <see langword="null"/> for the first slice.</param>
    /// <param name="pageSize">The number of entities per slice.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<Slice<TEntity>> GetSliceAfterAsync(
        Specification<TEntity>? specification,
        KeysetCursor? after,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc cref="GetSliceAfter{TResult}(Specification{TEntity, TResult}, KeysetCursor, int, ReadOptions)" />
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="specification">The projecting specification.</param>
    /// <param name="after">The cursor of the previous slice, or <see langword="null"/> for the first slice.</param>
    /// <param name="pageSize">The number of items per slice.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<Slice<TResult>> GetSliceAfterAsync<TResult>(
        Specification<TEntity, TResult> specification,
        KeysetCursor? after,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc cref="GetSliceAfter(Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, KeysetCursor, int, ReadOptions)" />
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.OrderByDescending(e =&gt; e.CreatedAt)</c>.
    /// </param>
    /// <param name="after">The cursor of the previous slice, or <see langword="null"/> for the first slice.</param>
    /// <param name="pageSize">The number of entities per slice.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<Slice<TEntity>> GetSliceAfterAsync(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        KeysetCursor? after,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc cref="GetSliceAfter{TResult}(Func{SpecificationBuilder{TEntity}, Specification{TEntity, TResult}}, KeysetCursor, int, ReadOptions)" />
    /// <typeparam name="TResult">The type of the projection.</typeparam>
    /// <param name="build">
    /// Builds the projecting specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.OrderByDescending(e =&gt; e.CreatedAt).Select(e =&gt; e.Name)</c>.
    /// </param>
    /// <param name="after">The cursor of the previous slice, or <see langword="null"/> for the first slice.</param>
    /// <param name="pageSize">The number of items per slice.</param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<Slice<TResult>> GetSliceAfterAsync<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        KeysetCursor? after,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default);
}
