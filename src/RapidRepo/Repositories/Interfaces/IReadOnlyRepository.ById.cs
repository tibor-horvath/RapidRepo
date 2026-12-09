using System.Linq.Expressions;

namespace RapidRepo.Repositories.Interfaces;

// Reads by identifier: ExistsById, GetById and GetByIds.
// The contract, its remarks and its type parameter constraints are in IReadOnlyRepository.cs.
public partial interface IReadOnlyRepository<TEntity, in TKey>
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
}
