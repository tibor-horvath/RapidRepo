using RapidRepo.Concurrency;
using RapidRepo.Entities.Interfaces;

namespace RapidRepo.Testing.Internal;

/// <summary>
/// Rows as one unit of work sees them: the committed rows, or a transaction's overlay over them. Rows are the store's
/// own copies; callers clone them before handing them out. Callers hold the store's lock.
/// </summary>
internal interface IRowSet
{
    /// <summary>The row with <paramref name="key"/>, or <see langword="null"/>.</summary>
    object? Find(RowKey key);

    /// <summary>Every row of <paramref name="table"/>, in key order.</summary>
    IEnumerable<object> Rows(Type table);

    void Put(RowKey key, object row);

    void Remove(RowKey key);
}

/// <summary>The committed rows of a store: one dictionary per entity type, by key.</summary>
internal sealed class CommittedRows : IRowSet
{
    private readonly Dictionary<Type, Dictionary<object, object>> _tables = [];

    public object? Find(RowKey key) =>
        _tables.TryGetValue(key.Table, out var table) && table.TryGetValue(key.Key, out var row) ? row : null;

    public IEnumerable<object> Rows(Type table) =>
        _tables.TryGetValue(table, out var rows)
            ? rows.OrderBy(r => r.Key, Comparer<object>.Default).Select(r => r.Value)
            : [];

    public void Put(RowKey key, object row) => Table(key.Table)[key.Key] = row;

    public void Remove(RowKey key) => Table(key.Table).Remove(key.Key);

    private Dictionary<object, object> Table(Type table)
    {
        if (!_tables.TryGetValue(table, out var rows))
            _tables[table] = rows = [];

        return rows;
    }
}

/// <summary>
/// A transaction's writes, kept apart from the committed rows until the transaction commits. Reads through it see
/// its writes over the committed rows; other units of work see only the committed rows.
/// </summary>
/// <remarks>
/// For each row it writes, the overlay remembers whether the row existed, and at which version, when the transaction
/// first wrote it. Merging checks those against the committed rows, so a conflicting commit made by another unit of
/// work in the meantime fails the merge rather than being overwritten.
/// </remarks>
internal sealed class TransactionOverlay(CommittedRows committed) : IRowSet
{
    // A null row is a removal.
    private readonly Dictionary<RowKey, object?> _writes = [];
    private readonly Dictionary<RowKey, (bool Existed, long? Version)> _bases = [];

    public object? Find(RowKey key) => _writes.TryGetValue(key, out var row) ? row : committed.Find(key);

    public IEnumerable<object> Rows(Type table)
    {
        var written = _writes.Where(w => w.Key.Table == table).ToDictionary(w => w.Key.Key, w => w.Value);

        return committed.Rows(table)
            .Where(row => !written.ContainsKey(EntityKeys.Get(row)!))
            .Concat(written.Values.OfType<object>())
            .OrderBy(EntityKeys.Get, Comparer<object?>.Default);
    }

    public void Put(RowKey key, object row) => Write(key, row);

    public void Remove(RowKey key) => Write(key, null);

    /// <summary>
    /// Checks every row the transaction wrote against the committed rows, then writes them all. Nothing is written
    /// when a check fails.
    /// </summary>
    /// <exception cref="ConcurrencyException">A row the transaction updated or removed was changed or removed since.</exception>
    /// <exception cref="InvalidOperationException">A row the transaction inserted was inserted by someone else since.</exception>
    public void MergeInto(CommittedRows target)
    {
        var conflicts = new List<object>();

        foreach (var (key, (existed, version)) in _bases)
        {
            var current = target.Find(key);

            if (!existed && current is not null)
            {
                throw new InvalidOperationException(
                    $"Cannot commit the transaction: another unit of work inserted a {key.Table.Name} with the key " +
                    $"'{key.Key}' since the transaction inserted one. Nothing was written.");
            }

            if (existed && (current is null || (current as IVersionedEntity)?.Version != version))
                conflicts.Add(_writes[key] ?? current ?? key.Key);
        }

        if (conflicts.Count > 0)
            throw new ConcurrencyException(conflicts);

        foreach (var (key, row) in _writes)
        {
            if (row is null)
                target.Remove(key);
            else
                target.Put(key, row);
        }
    }

    private void Write(RowKey key, object? row)
    {
        if (!_bases.ContainsKey(key))
        {
            var before = committed.Find(key);
            _bases[key] = (before is not null, (before as IVersionedEntity)?.Version);
        }

        _writes[key] = row;
    }
}
