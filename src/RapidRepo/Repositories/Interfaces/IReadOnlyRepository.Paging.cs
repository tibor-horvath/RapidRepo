using RapidRepo.Dtos;
using System.Linq.Expressions;

namespace RapidRepo.Repositories.Interfaces;

// Paged reads: GetAllPaged, offset slices (GetSlice) and keyset slices (GetSliceAfter).
// The contract, its remarks and its type parameter constraints are in IReadOnlyRepository.cs.
public partial interface IReadOnlyRepository<TEntity, in TKey>
{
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
