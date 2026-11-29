using RapidRepo.Repositories;

namespace RapidRepo.Dtos;

/// <summary>
/// One page of a count-free read: the items, and whether more follow. Unlike <see cref="Paged{T}"/>, it doesn't
/// count the matching items, so reading a slice costs one query.
/// </summary>
/// <remarks>
/// The properties are init-only. <see cref="Results"/> is an <see cref="IList{T}"/>, so the items can still change
/// through that list.
/// </remarks>
/// <typeparam name="T">The type of items in the slice.</typeparam>
public record Slice<T>
{
    /// <summary>
    /// Gets the items of the slice.
    /// </summary>
    public IList<T> Results { get; init; } = [];

    /// <summary>
    /// Gets a value indicating whether more items follow this slice.
    /// </summary>
    public bool HasNext { get; init; }

    /// <summary>
    /// Gets the cursor that reads the next slice of a keyset read, or <see langword="null"/> when no items follow or
    /// the slice was read by page number.
    /// </summary>
    public KeysetCursor? Next { get; init; }
}
