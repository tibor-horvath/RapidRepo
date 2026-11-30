using RapidRepo.Dtos;

namespace RapidRepo.Repositories;

// Paged reads: pages, count-free slices and keyset slices. They are built from Count and windowed GetAll reads, so
// a provider gets them from its specification reads; it overrides them only when its store pages more cheaply.
public abstract partial class ReadOnlyRepositoryBase<TEntity, TKey>
{
    /// <inheritdoc />
    public virtual Paged<TEntity> GetAllPaged(
        Specification<TEntity>? specification = null,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null)
    {
        Paging.EnsureValid(pageIndex, pageSize);
        var pageable = Pageable(specification ?? new());

        return Paging.ToPage(
            Count(pageable, options),
            AsList(GetAll(PageOf(pageable, pageIndex, pageSize, pageSize), options)),
            pageIndex,
            pageSize);
    }

    /// <inheritdoc />
    public virtual Paged<TResult> GetAllPaged<TResult>(
        Specification<TEntity, TResult> specification,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null)
    {
        Paging.EnsureValid(pageIndex, pageSize);
        var pageable = Pageable(specification);

        return Paging.ToPage(
            Count(pageable, options),
            AsList(GetAll(PageOf(pageable, pageIndex, pageSize, pageSize), options)),
            pageIndex,
            pageSize);
    }

    /// <inheritdoc />
    /// <remarks>Every failure, including an invalid page, is reported through the task.</remarks>
    public virtual async Task<Paged<TEntity>> GetAllPagedAsync(
        Specification<TEntity>? specification = null,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Paging.EnsureValid(pageIndex, pageSize);
        var pageable = Pageable(specification ?? new());

        var totalCount = await CountAsync(pageable, options, cancellationToken);
        var results = await GetAllAsync(PageOf(pageable, pageIndex, pageSize, pageSize), options, cancellationToken);

        return Paging.ToPage(totalCount, AsList(results), pageIndex, pageSize);
    }

    /// <inheritdoc />
    /// <remarks>Every failure, including an invalid page, is reported through the task.</remarks>
    public virtual async Task<Paged<TResult>> GetAllPagedAsync<TResult>(
        Specification<TEntity, TResult> specification,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Paging.EnsureValid(pageIndex, pageSize);
        var pageable = Pageable(specification);

        var totalCount = await CountAsync(pageable, options, cancellationToken);
        var results = await GetAllAsync(PageOf(pageable, pageIndex, pageSize, pageSize), options, cancellationToken);

        return Paging.ToPage(totalCount, AsList(results), pageIndex, pageSize);
    }

    /// <inheritdoc />
    public virtual Slice<TEntity> GetSlice(
        Specification<TEntity>? specification = null,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null)
    {
        EnsureValidSlice(pageIndex, pageSize);

        return ToSlice(GetAll(PageOf(Pageable(specification ?? new()), pageIndex, pageSize, pageSize + 1), options), pageSize);
    }

    /// <inheritdoc />
    public virtual Slice<TResult> GetSlice<TResult>(
        Specification<TEntity, TResult> specification,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null)
    {
        EnsureValidSlice(pageIndex, pageSize);

        return ToSlice(GetAll(PageOf(Pageable(specification), pageIndex, pageSize, pageSize + 1), options), pageSize);
    }

    /// <inheritdoc />
    /// <remarks>Every failure, including an invalid page, is reported through the task.</remarks>
    public virtual async Task<Slice<TEntity>> GetSliceAsync(
        Specification<TEntity>? specification = null,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        EnsureValidSlice(pageIndex, pageSize);
        var window = PageOf(Pageable(specification ?? new()), pageIndex, pageSize, pageSize + 1);

        return ToSlice(await GetAllAsync(window, options, cancellationToken), pageSize);
    }

    /// <inheritdoc />
    /// <remarks>Every failure, including an invalid page, is reported through the task.</remarks>
    public virtual async Task<Slice<TResult>> GetSliceAsync<TResult>(
        Specification<TEntity, TResult> specification,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        EnsureValidSlice(pageIndex, pageSize);
        var window = PageOf(Pageable(specification), pageIndex, pageSize, pageSize + 1);

        return ToSlice(await GetAllAsync(window, options, cancellationToken), pageSize);
    }

    /// <inheritdoc />
    public virtual Slice<TEntity> GetSliceAfter(
        Specification<TEntity>? specification,
        KeysetCursor? after,
        int pageSize = 10,
        ReadOptions? options = null)
    {
        EnsureValidSlice(1, pageSize);
        var (seek, keyset) = Seek(Pageable(specification ?? new()), after);

        return ToSlice(GetAll(seek.Take(pageSize + 1), options), pageSize, keyset.CursorOf);
    }

    /// <inheritdoc />
    public virtual Slice<TResult> GetSliceAfter<TResult>(
        Specification<TEntity, TResult> specification,
        KeysetCursor? after,
        int pageSize = 10,
        ReadOptions? options = null)
    {
        EnsureValidSlice(1, pageSize);
        var pageable = Pageable(specification);
        var (seek, keyset) = Seek(pageable, after);
        var rows = GetAll(seek.Select(keyset.WithKeys(pageable.Selector)).Take(pageSize + 1), options);

        return Values(ToSlice(rows, pageSize, row => keyset.CursorOf(row.Keys)));
    }

    /// <inheritdoc />
    /// <remarks>Every failure, including an invalid page size, is reported through the task.</remarks>
    public virtual async Task<Slice<TEntity>> GetSliceAfterAsync(
        Specification<TEntity>? specification,
        KeysetCursor? after,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        EnsureValidSlice(1, pageSize);
        var (seek, keyset) = Seek(Pageable(specification ?? new()), after);
        var rows = await GetAllAsync(seek.Take(pageSize + 1), options, cancellationToken);

        return ToSlice(rows, pageSize, keyset.CursorOf);
    }

    /// <inheritdoc />
    /// <remarks>Every failure, including an invalid page size, is reported through the task.</remarks>
    public virtual async Task<Slice<TResult>> GetSliceAfterAsync<TResult>(
        Specification<TEntity, TResult> specification,
        KeysetCursor? after,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        EnsureValidSlice(1, pageSize);
        var pageable = Pageable(specification);
        var (seek, keyset) = Seek(pageable, after);
        var rows = await GetAllAsync(
            seek.Select(keyset.WithKeys(pageable.Selector)).Take(pageSize + 1),
            options,
            cancellationToken);

        return Values(ToSlice(rows, pageSize, row => keyset.CursorOf(row.Keys)));
    }

    // Builder forms of the slice reads. Not virtual: they forward to the specification forms.

    /// <inheritdoc />
    public Slice<TEntity> GetSlice(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null) =>
        GetSlice(Build(build), pageIndex, pageSize, options);

    /// <inheritdoc />
    public Slice<TResult> GetSlice<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null) =>
        GetSlice(Build(build), pageIndex, pageSize, options);

    /// <inheritdoc />
    public Task<Slice<TEntity>> GetSliceAsync(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        GetSliceAsync(Build(build), pageIndex, pageSize, options, cancellationToken);

    /// <inheritdoc />
    public Task<Slice<TResult>> GetSliceAsync<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        int pageIndex = 1,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        GetSliceAsync(Build(build), pageIndex, pageSize, options, cancellationToken);

    /// <inheritdoc />
    public Slice<TEntity> GetSliceAfter(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        KeysetCursor? after,
        int pageSize = 10,
        ReadOptions? options = null) =>
        GetSliceAfter(Build(build), after, pageSize, options);

    /// <inheritdoc />
    public Slice<TResult> GetSliceAfter<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        KeysetCursor? after,
        int pageSize = 10,
        ReadOptions? options = null) =>
        GetSliceAfter(Build(build), after, pageSize, options);

    /// <inheritdoc />
    public Task<Slice<TEntity>> GetSliceAfterAsync(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        KeysetCursor? after,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        GetSliceAfterAsync(Build(build), after, pageSize, options, cancellationToken);

    /// <inheritdoc />
    public Task<Slice<TResult>> GetSliceAfterAsync<TResult>(
        Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build,
        KeysetCursor? after,
        int pageSize = 10,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        GetSliceAfterAsync(Build(build), after, pageSize, options, cancellationToken);

    /// <summary>
    /// Checks that a paged read can page <paramref name="specification"/>: paging owns the window, and a distinct
    /// projection has no order to page by.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="specification"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="specification"/> is windowed.</exception>
    /// <exception cref="NotSupportedException"><paramref name="specification"/> is a distinct projection.</exception>
    private static TSpecification Pageable<TSpecification>(TSpecification specification)
        where TSpecification : Specification<TEntity>
    {
        ArgumentNullException.ThrowIfNull(specification);

        if (specification.IsWindowed)
        {
            throw new ArgumentException(
                "A paged read can't take a windowed specification: paging sets the window. Remove Skip and Take.",
                nameof(specification));
        }

        if (specification.IsDistinctProjection)
            throw new NotSupportedException("A distinct specification can't be paged: it has no order to page by.");

        return specification;
    }

    /// <summary>The window of page <paramref name="pageIndex"/>, reading up to <paramref name="take"/> entities.</summary>
    private static Specification<TEntity> PageOf(Specification<TEntity> specification, int pageIndex, int pageSize, int take) =>
        specification.Skip(Paging.Offset(pageIndex, pageSize)).Take(take);

    /// <inheritdoc cref="PageOf(Specification{TEntity}, int, int, int)" />
    private static Specification<TEntity, TResult> PageOf<TResult>(
        Specification<TEntity, TResult> specification,
        int pageIndex,
        int pageSize,
        int take) =>
        specification.Skip(Paging.Offset(pageIndex, pageSize)).Take(take);

    /// <summary>
    /// The specification of a keyset read: its criteria, the keyset's order and, after a cursor, the filter for the
    /// entities beyond it.
    /// </summary>
    private static (Specification<TEntity> Seek, Keyset<TEntity> Keyset) Seek(
        Specification<TEntity> specification,
        KeysetCursor? after)
    {
        var keyset = Keyset<TEntity>.For(specification.Order, e => e.Id);
        var seek = new Specification<TEntity>(specification.Criteria, keyset.Order);

        return (after is null ? seek : seek.And(keyset.After(after)), keyset);
    }

    /// <summary>Validates a slice read, which reads one item more than <paramref name="pageSize"/>.</summary>
    private static void EnsureValidSlice(int pageIndex, int pageSize)
    {
        Paging.EnsureValid(pageIndex, pageSize);
        ArgumentOutOfRangeException.ThrowIfEqual(pageSize, int.MaxValue);
    }

    /// <summary>
    /// The slice of <paramref name="rows"/>, read with one row more than <paramref name="pageSize"/>: that row only
    /// tells whether another slice follows, and is dropped.
    /// </summary>
    private static Slice<T> ToSlice<T>(IEnumerable<T> rows, int pageSize, Func<T, KeysetCursor>? cursorOf = null)
    {
        var results = rows.ToList();
        var hasNext = results.Count > pageSize;

        if (hasNext)
            results.RemoveRange(pageSize, results.Count - pageSize);

        return new Slice<T>
        {
            Results = results,
            HasNext = hasNext,
            Next = hasNext && cursorOf is not null ? cursorOf(results[^1]) : null,
        };
    }

    private static Slice<TResult> Values<TResult>(Slice<KeysetRow<TResult>> slice) =>
        new() { Results = slice.Results.Select(row => row.Value).ToList(), HasNext = slice.HasNext, Next = slice.Next };

    private static IList<T> AsList<T>(IEnumerable<T> items) => items as IList<T> ?? items.ToList();
}
