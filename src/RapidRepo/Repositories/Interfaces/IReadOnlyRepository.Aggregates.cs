using System.Linq.Expressions;

namespace RapidRepo.Repositories.Interfaces;

// Aggregate reads: Any, Count, Max and Min.
// The contract, its remarks and its type parameter constraints are in IReadOnlyRepository.cs.
public partial interface IReadOnlyRepository<TEntity, in TKey>
{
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
}
