namespace RapidRepo.Dtos;

/// <summary>
/// One page of a paged read, with the number of items across all pages.
/// </summary>
/// <remarks>
/// The properties are init-only, so the counts and the page position can't be reassigned once the page is built.
/// <see cref="Results"/> is an <see cref="IList{T}"/>, though, and <see cref="Repositories.Paging.ToPage{T}"/> keeps
/// the list it is given, so the items can still change through that list. To copy a page with other values of the
/// same item type, use a <see langword="with"/> expression; to map it to another item type, build a new page with
/// <see cref="Repositories.Paging.ToPage{T}"/>.
/// </remarks>
/// <typeparam name="T">The type of items in the collection.</typeparam>
public record Paged<T>
{
    /// <summary>
    /// Gets the items on the page.
    /// </summary>
    public IList<T> Results { get; init; } = [];

    /// <summary>
    /// Gets the number of items across all pages.
    /// </summary>
    public long TotalCount { get; init; }

    /// <summary>
    /// Gets the 1-based page number.
    /// </summary>
    public int Page { get; init; }

    /// <summary>
    /// Gets the maximum number of items per page.
    /// </summary>
    public int PageSize { get; init; }

    /// <summary>
    /// Gets the number of pages, or 0 when <see cref="PageSize"/> is not positive. It cannot overflow.
    /// </summary>
    public long TotalPages =>
        PageSize <= 0 ? 0 : TotalCount / PageSize + (TotalCount % PageSize == 0 ? 0 : 1);

    /// <summary>
    /// Gets a value indicating whether there is a previous page.
    /// </summary>
    public bool HasPrevious => Page > 1;

    /// <summary>
    /// Gets a value indicating whether there is a next page.
    /// </summary>
    public bool HasNext => Page < TotalPages;
}
