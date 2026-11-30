namespace RapidRepo.Repositories;

/// <summary>
/// Where a keyset read continues: the sort-key values of the last item read, and the order they belong to.
/// </summary>
/// <remarks>
/// <para>
/// A keyset read returns its cursor in <see cref="Dtos.Slice{T}.Next"/>. Pass it to the next read with the same
/// specification order; a cursor of another order throws <see cref="ArgumentException"/>.
/// </para>
/// <para>
/// To send a cursor to a client, serialize <see cref="Values"/> and <see cref="Order"/>, and restore each value
/// with the type of its sort key: a read rejects a value of another type.
/// </para>
/// </remarks>
public sealed class KeysetCursor
{
    /// <summary>
    /// Initializes a cursor.
    /// </summary>
    /// <param name="values">The sort-key values of the last item read, in the order's key order.</param>
    /// <param name="order">The order the values belong to, as <see cref="Order"/> describes it.</param>
    /// <exception cref="ArgumentNullException"><paramref name="values"/> or <paramref name="order"/> is null.</exception>
    public KeysetCursor(IReadOnlyList<object?> values, string order)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(order);

        Values = [.. values];
        Order = order;
    }

    /// <summary>
    /// Gets the sort-key values of the last item read, one per key of the order, ending with its <c>Id</c>.
    /// </summary>
    public IReadOnlyList<object?> Values { get; }

    /// <summary>
    /// Gets a description of the order the values belong to, such as <c>Order: CreatedAt desc, Id</c>.
    /// </summary>
    public string Order { get; }
}
