using RapidRepo.Repositories;
using System.Data;
using System.Linq.Expressions;

namespace RapidRepo.UnitOfWork;

/// <summary>
/// Represents a unit of work for managing database transactions.
/// </summary>
/// <typeparam name="TUserKey">The type of the user ID.</typeparam>
public interface IUnitOfWork<TUserKey>
    where TUserKey : struct
{
    /// <summary>
    /// Asynchronously commits the changes made in the unit of work to the database.
    /// </summary>
    /// <param name="userId">The optional user ID associated with the commit.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing the asynchronous commit operation.</returns>
    Task CommitAsync(TUserKey? userId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Commits the changes made in the unit of work to the database.
    /// </summary>
    /// <param name="userId">The optional user ID associated with the commit.</param>
    void Commit(TUserKey? userId = null);

    /// <summary>
    /// Runs <paramref name="operation"/> in a transaction, so that every commit it makes succeeds or fails together.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The transaction commits when <paramref name="operation"/> completes, and rolls back when it throws; the
    /// exception is rethrown. It does not commit the unit of work: call <c>CommitAsync</c> inside
    /// <paramref name="operation"/>, as often as needed.
    /// </para>
    /// <para>
    /// A provider may run <paramref name="operation"/> again after a transient failure, so create and stage the
    /// entities inside it. Called while a transaction is open, it joins that transaction instead, and runs at its
    /// isolation level; a provider throws <see cref="InvalidOperationException"/> when <paramref name="isolationLevel"/>
    /// is stricter than that.
    /// </para>
    /// </remarks>
    /// <param name="operation">The work to run in the transaction.</param>
    /// <param name="isolationLevel">The isolation level, or <see langword="null"/> for the database's default.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="NotSupportedException">The unit of work's provider does not support transactions.</exception>
    Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        IsolationLevel? isolationLevel = null,
        CancellationToken cancellationToken = default) =>
        ExecuteInTransactionAsync(TransactionOperations.WithoutResult(operation), isolationLevel, cancellationToken);

    /// <summary>
    /// Runs <paramref name="operation"/> in a transaction, so that every commit it makes succeeds or fails together,
    /// and returns its result.
    /// </summary>
    /// <remarks>
    /// See <see cref="ExecuteInTransactionAsync(Func{CancellationToken, Task}, IsolationLevel?, CancellationToken)"/>.
    /// </remarks>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="operation">The work to run in the transaction.</param>
    /// <param name="isolationLevel">The isolation level, or <see langword="null"/> for the database's default.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The result of <paramref name="operation"/>.</returns>
    /// <exception cref="NotSupportedException">The unit of work's provider does not support transactions.</exception>
    Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        IsolationLevel? isolationLevel = null,
        CancellationToken cancellationToken = default) =>
        throw TransactionErrors.NotSupported(GetType());

    /// <summary>
    /// Opens a transaction that stays open until it is committed, rolled back or disposed. Prefer
    /// <see cref="ExecuteInTransactionAsync(Func{CancellationToken, Task}, IsolationLevel?, CancellationToken)"/>,
    /// which is retried on transient failures where the provider supports it; this form never is.
    /// </summary>
    /// <remarks>
    /// Called while a transaction is open, it returns a <see cref="JoinedTransaction"/>, which leaves the outcome
    /// to the outer transaction and runs at its isolation level; a provider throws
    /// <see cref="InvalidOperationException"/> when <paramref name="isolationLevel"/> is stricter than that.
    /// </remarks>
    /// <param name="isolationLevel">The isolation level, or <see langword="null"/> for the database's default.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The transaction. Disposing it without committing rolls it back.</returns>
    /// <exception cref="NotSupportedException">The unit of work's provider does not support transactions.</exception>
    Task<IUnitOfWorkTransaction> BeginTransactionAsync(
        IsolationLevel? isolationLevel = null,
        CancellationToken cancellationToken = default) =>
        throw TransactionErrors.NotSupported(GetType());

    /// <summary>
    /// Updates every row of <typeparamref name="TEntity"/> that matches <paramref name="condition"/> in one statement,
    /// without loading them, applying the same rules as a commit.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Soft-deleted rows are skipped. <c>ModifiedAt</c> and <c>ModifiedBy</c> are stamped and <c>Version</c> is
    /// incremented where the entity has them. A tenant entity is updated for the current tenant only, and the call
    /// throws without one, except in a host scope, where every tenant's rows match.
    /// </para>
    /// <para>
    /// It runs immediately, not at commit, and joins the open transaction, if any. It does not see staged changes, and
    /// entities the unit of work already tracks are not refreshed: a stale tracked copy of a versioned entity fails its
    /// next commit with a <see cref="Concurrency.ConcurrencyException"/>, while one of an entity without a version
    /// overwrites the update.
    /// </para>
    /// </remarks>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    /// <param name="condition">The rows to update.</param>
    /// <param name="setters">The properties to set, such as <c>s =&gt; s.Set(e =&gt; e.Status, Status.Archived)</c>.</param>
    /// <param name="userId">
    /// The user recorded in <c>ModifiedBy</c>, or <see langword="null"/> to resolve it as a commit does.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The number of rows updated.</returns>
    /// <exception cref="ArgumentException">
    /// A setter targets a property that is not a direct, settable property of the entity, or one RapidRepo manages;
    /// or no property is set.
    /// </exception>
    /// <exception cref="Tenancy.TenantViolationException">A tenant entity is updated without a current tenant.</exception>
    /// <exception cref="NotSupportedException">The unit of work's provider does not support bulk writes.</exception>
    Task<int> ExecuteUpdateAsync<TEntity>(
        Expression<Func<TEntity, bool>> condition,
        Action<UpdateSetters<TEntity>> setters,
        TUserKey? userId = null,
        CancellationToken cancellationToken = default)
        where TEntity : class =>
        throw BulkWriteErrors.NotSupported(GetType());

    /// <summary>
    /// Updates every row of <typeparamref name="TEntity"/> that matches <paramref name="condition"/> in one statement.
    /// See <see cref="ExecuteUpdateAsync{TEntity}"/>.
    /// </summary>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    /// <param name="condition">The rows to update.</param>
    /// <param name="setters">The properties to set.</param>
    /// <param name="userId">
    /// The user recorded in <c>ModifiedBy</c>, or <see langword="null"/> to resolve it as a commit does.
    /// </param>
    /// <returns>The number of rows updated.</returns>
    /// <exception cref="NotSupportedException">The unit of work's provider does not support bulk writes.</exception>
    int ExecuteUpdate<TEntity>(
        Expression<Func<TEntity, bool>> condition,
        Action<UpdateSetters<TEntity>> setters,
        TUserKey? userId = null)
        where TEntity : class =>
        throw BulkWriteErrors.NotSupported(GetType());

    /// <summary>
    /// Deletes every row of <typeparamref name="TEntity"/> that matches <paramref name="condition"/> in one statement,
    /// as <c>Delete</c> would: soft-deletes an <see cref="Entities.Interfaces.IDeletableEntity"/>, and removes any
    /// other entity.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A soft delete sets <c>DeletedAt</c> and <c>DeletedBy</c>, stamps <c>ModifiedAt</c> and <c>ModifiedBy</c>,
    /// increments <c>Version</c>, and skips rows that are already deleted. Unlike EF Core's <c>ExecuteDelete</c>, it
    /// does not remove the rows; use <see cref="ExecuteHardDeleteAsync{TEntity}"/> for that.
    /// </para>
    /// <para>The tenant rules and the caveats of <see cref="ExecuteUpdateAsync{TEntity}"/> apply.</para>
    /// </remarks>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    /// <param name="condition">The rows to delete.</param>
    /// <param name="userId">
    /// The user recorded in <c>DeletedBy</c> and <c>ModifiedBy</c>, or <see langword="null"/> to resolve it as a commit does.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The number of rows deleted.</returns>
    /// <exception cref="Tenancy.TenantViolationException">A tenant entity is deleted without a current tenant.</exception>
    /// <exception cref="NotSupportedException">The unit of work's provider does not support bulk writes.</exception>
    Task<int> ExecuteDeleteAsync<TEntity>(
        Expression<Func<TEntity, bool>> condition,
        TUserKey? userId = null,
        CancellationToken cancellationToken = default)
        where TEntity : class =>
        throw BulkWriteErrors.NotSupported(GetType());

    /// <summary>
    /// Deletes every row of <typeparamref name="TEntity"/> that matches <paramref name="condition"/> in one statement.
    /// See <see cref="ExecuteDeleteAsync{TEntity}"/>.
    /// </summary>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    /// <param name="condition">The rows to delete.</param>
    /// <param name="userId">
    /// The user recorded in <c>DeletedBy</c> and <c>ModifiedBy</c>, or <see langword="null"/> to resolve it as a commit does.
    /// </param>
    /// <returns>The number of rows deleted.</returns>
    /// <exception cref="NotSupportedException">The unit of work's provider does not support bulk writes.</exception>
    int ExecuteDelete<TEntity>(
        Expression<Func<TEntity, bool>> condition,
        TUserKey? userId = null)
        where TEntity : class =>
        throw BulkWriteErrors.NotSupported(GetType());

    /// <summary>
    /// Permanently removes every row of <typeparamref name="TEntity"/> that matches <paramref name="condition"/> in one
    /// statement, soft-deleted or not.
    /// </summary>
    /// <remarks>
    /// Soft-deleted rows are removed only with <paramref name="includeDeleted"/>, as in <c>HardDeleteById</c>. The
    /// tenant rules and the caveats of <see cref="ExecuteUpdateAsync{TEntity}"/> apply.
    /// </remarks>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    /// <param name="condition">The rows to remove.</param>
    /// <param name="includeDeleted">Whether soft-deleted rows that match are removed too.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The number of rows removed.</returns>
    /// <exception cref="Tenancy.TenantViolationException">A tenant entity is removed without a current tenant.</exception>
    /// <exception cref="NotSupportedException">The unit of work's provider does not support bulk writes.</exception>
    Task<int> ExecuteHardDeleteAsync<TEntity>(
        Expression<Func<TEntity, bool>> condition,
        bool includeDeleted = false,
        CancellationToken cancellationToken = default)
        where TEntity : class =>
        throw BulkWriteErrors.NotSupported(GetType());

    /// <summary>
    /// Permanently removes every row of <typeparamref name="TEntity"/> that matches <paramref name="condition"/> in one
    /// statement. See <see cref="ExecuteHardDeleteAsync{TEntity}"/>.
    /// </summary>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    /// <param name="condition">The rows to remove.</param>
    /// <param name="includeDeleted">Whether soft-deleted rows that match are removed too.</param>
    /// <returns>The number of rows removed.</returns>
    /// <exception cref="NotSupportedException">The unit of work's provider does not support bulk writes.</exception>
    int ExecuteHardDelete<TEntity>(
        Expression<Func<TEntity, bool>> condition,
        bool includeDeleted = false)
        where TEntity : class =>
        throw BulkWriteErrors.NotSupported(GetType());

    /// <summary>
    /// Restores every soft-deleted row of <typeparamref name="TEntity"/> that matches <paramref name="condition"/> in
    /// one statement: clears <c>DeletedAt</c> and <c>DeletedBy</c>, stamps <c>ModifiedAt</c> and <c>ModifiedBy</c>,
    /// and increments <c>Version</c>.
    /// </summary>
    /// <remarks>The tenant rules and the caveats of <see cref="ExecuteUpdateAsync{TEntity}"/> apply.</remarks>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    /// <param name="condition">The rows to restore. Rows that are not deleted are left alone.</param>
    /// <param name="userId">
    /// The user recorded in <c>ModifiedBy</c>, or <see langword="null"/> to resolve it as a commit does.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The number of rows restored.</returns>
    /// <exception cref="InvalidOperationException">
    /// <typeparamref name="TEntity"/> does not implement <see cref="Entities.Interfaces.IDeletableEntity"/>.
    /// </exception>
    /// <exception cref="Tenancy.TenantViolationException">A tenant entity is restored without a current tenant.</exception>
    /// <exception cref="NotSupportedException">The unit of work's provider does not support bulk writes.</exception>
    Task<int> ExecuteRestoreAsync<TEntity>(
        Expression<Func<TEntity, bool>> condition,
        TUserKey? userId = null,
        CancellationToken cancellationToken = default)
        where TEntity : class =>
        throw BulkWriteErrors.NotSupported(GetType());

    /// <summary>
    /// Restores every soft-deleted row of <typeparamref name="TEntity"/> that matches <paramref name="condition"/> in
    /// one statement. See <see cref="ExecuteRestoreAsync{TEntity}"/>.
    /// </summary>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    /// <param name="condition">The rows to restore.</param>
    /// <param name="userId">
    /// The user recorded in <c>ModifiedBy</c>, or <see langword="null"/> to resolve it as a commit does.
    /// </param>
    /// <returns>The number of rows restored.</returns>
    /// <exception cref="NotSupportedException">The unit of work's provider does not support bulk writes.</exception>
    int ExecuteRestore<TEntity>(
        Expression<Func<TEntity, bool>> condition,
        TUserKey? userId = null)
        where TEntity : class =>
        throw BulkWriteErrors.NotSupported(GetType());
}
