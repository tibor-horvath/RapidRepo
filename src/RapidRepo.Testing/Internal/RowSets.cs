using RapidRepo.Concurrency;
using RapidRepo.Tenancy;

namespace RapidRepo.Testing.Internal;

/// <summary>
/// Rows as one unit of work sees them: the committed rows, or a transaction's overlay over them. Rows are the store's
/// own copies, never changed in place: a write puts a new object, so a row's object identity is its revision. Callers
/// clone rows before handing them out, and hold the store's lock.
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

/// <summary>
/// Orders keys: by their own order when they have one, otherwise by their text, so enumerating never throws for a
/// key type without an order.
/// </summary>
internal sealed class KeyOrder : IComparer<object?>
{
    public static readonly KeyOrder Instance = new();

    public int Compare(object? x, object? y)
    {
        if (x is null || y is null)
            return x is null ? (y is null ? 0 : -1) : 1;

        if (x.GetType() == y.GetType() && x is IComparable comparable)
            return comparable.CompareTo(y);

        return string.CompareOrdinal(x.ToString(), y.ToString());
    }
}

/// <summary>The committed rows of a store: one dictionary per entity type, by key.</summary>
internal sealed class CommittedRows : IRowSet
{
    private readonly Dictionary<Type, Dictionary<object, object>> _tables = [];

    public object? Find(RowKey key) =>
        _tables.TryGetValue(key.Table, out var table) && table.TryGetValue(key.Key, out var row) ? row : null;

    public IEnumerable<object> Rows(Type table) =>
        _tables.TryGetValue(table, out var rows)
            ? rows.OrderBy(r => r.Key, KeyOrder.Instance).Select(r => r.Value)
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
/// For each row it writes, the overlay remembers the committed row (the object, which is its revision) when the
/// transaction first wrote it. Merging checks that each is still the committed row, so a change, removal or
/// replacement by another unit of work in the meantime fails the merge rather than being overwritten, versioned or
/// not.
/// </remarks>
internal sealed class TransactionOverlay(CommittedRows committed) : IRowSet
{
    // A null row is a removal.
    private readonly Dictionary<RowKey, object?> _writes = [];

    // The committed row when the transaction first wrote the key; null when there was none.
    private readonly Dictionary<RowKey, object?> _bases = [];

    private readonly List<InMemorySession.TenantExpectation> _tenantExpectations = [];

    public object? Find(RowKey key) => _writes.TryGetValue(key, out var row) ? row : committed.Find(key);

    public IEnumerable<object> Rows(Type table)
    {
        var written = _writes.Where(w => w.Key.Table == table).ToDictionary(w => w.Key.Key, w => w.Value);

        return committed.Rows(table)
            .Where(row => !written.ContainsKey(EntityKeys.Get(row)!))
            .Concat(written.Values.OfType<object>())
            .OrderBy(EntityKeys.Get, KeyOrder.Instance);
    }

    public void Put(RowKey key, object row) => Write(key, row);

    public void Remove(RowKey key) => Write(key, null);

    /// <summary>
    /// Records the tenant one of the transaction's commits checked on a row it didn't write, such as the principal of
    /// a reference, so the merge checks that the committed row still belongs to it.
    /// </summary>
    public void ExpectTenant(RowKey key, object? tenant, object entity) =>
        _tenantExpectations.Add(new InMemorySession.TenantExpectation(key, tenant, entity));

    /// <summary>
    /// Checks every row the transaction wrote, and every tenant it checked, against the committed rows, then writes
    /// them all. Nothing is written when a check fails.
    /// </summary>
    /// <exception cref="ConcurrencyException">
    /// A row the transaction updated or removed was changed, removed or replaced since, or a row whose tenant it
    /// checked now belongs to another tenant.
    /// </exception>
    /// <exception cref="InvalidOperationException">A row the transaction inserted was inserted by someone else since.</exception>
    public void MergeInto(CommittedRows target)
    {
        var conflicts = new List<object>();

        foreach (var (key, before) in _bases)
        {
            var current = target.Find(key);

            if (before is null && current is not null)
            {
                throw new InvalidOperationException(
                    $"Cannot commit the transaction: another unit of work inserted a {key.Table.Name} with the key " +
                    $"'{key.Key}' since the transaction inserted one. Nothing was written.");
            }

            if (before is not null && !ReferenceEquals(current, before))
                conflicts.Add(_writes[key] ?? current ?? before);
        }

        foreach (var expectation in _tenantExpectations)
        {
            if (!_writes.ContainsKey(expectation.Key)
                && target.Find(expectation.Key) is { } row
                && !Equals(TenantTraits.GetTenantId(row), expectation.Tenant))
            {
                conflicts.Add(expectation.Entity);
            }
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
        _bases.TryAdd(key, committed.Find(key));
        _writes[key] = row;
    }
}
