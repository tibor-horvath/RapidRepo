using System.Linq.Expressions;

namespace RapidRepo.Repositories.Interfaces;

// Reads of one entity: GetFirstOrDefault, GetFirst, GetSingleOrDefault and GetSingle.
// The contract, its remarks and its type parameter constraints are in IReadOnlyRepository.cs.
public partial interface IReadOnlyRepository<TEntity, in TKey>
{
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
}
