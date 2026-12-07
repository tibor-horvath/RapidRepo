using RapidRepo.Entities.Interfaces;
using RapidRepo.UnitOfWork;

namespace RapidRepo.Testing.Internal;

/// <summary>The state of a tracked entity, as in a change-tracking provider.</summary>
internal enum EntryState
{
    Unchanged,
    Added,
    Modified,
    Deleted,
}

/// <summary>An entity a unit of work tracks: read through it, or staged in it.</summary>
internal sealed class TrackedEntry
{
    // The key of a row the entry stands for, fixed once known: an update or removal writes that row.
    private RowKey? _rowKey;

    public TrackedEntry(Type table, object entity, EntryState state, object? original)
    {
        Table = table;
        Entity = entity;
        State = state;
        Original = original;

        if (state != EntryState.Added)
            EstablishKey();
    }

    public Type Table { get; }

    public object Entity { get; }

    public EntryState State
    {
        get;
        set
        {
            if (field != value)
                Change = null;

            field = value;
        }
    }

    /// <summary>
    /// A copy of the entity as it was read or attached, or the stored row for an untracked update;
    /// <see langword="null"/> for an insert, or an update of a row that wasn't found.
    /// </summary>
    public object? Original { get; set; }

    /// <summary>
    /// Whether the commit writes only the fields that differ from <see cref="Original"/>, as for a tracked entity
    /// changed in place. An explicit <c>Update</c> writes the whole row.
    /// </summary>
    public bool Partial { get; set; }

    /// <summary>
    /// The key: the row's key once the entity stands for a stored row, otherwise the entity's current key, or
    /// <see langword="null"/> while it is unset (an insert whose key is generated on commit).
    /// </summary>
    public RowKey? Key => _rowKey ?? CurrentKey;

    private RowKey? CurrentKey => EntityKeys.Get(Entity) is { } key && !EntityKeys.IsUnset(key) ? new RowKey(Table, key) : null;

    /// <summary>Fixes the key to the entity's current one: it now stands for that stored row.</summary>
    public void EstablishKey() => _rowKey = CurrentKey;

    /// <summary>Throws when the application changed the key of an entity that stands for a stored row.</summary>
    /// <exception cref="InvalidOperationException">The key changed.</exception>
    public void EnsureKeyUnchanged()
    {
        if (_rowKey is { } key && CurrentKey != key)
        {
            throw new InvalidOperationException(
                $"The key of a tracked {Table.Name} changed from '{key.Key}' to '{EntityKeys.Get(Entity)}'. A key can't " +
                "change once the entity is stored; add a new entity instead. (EF Core refuses this too.)");
        }
    }

    /// <summary>The staged change the commit sees for this entry, kept until the state changes.</summary>
    public InMemoryStagedChange? Change { get; private set; }

    public InMemoryStagedChange? GetChange() => State switch
    {
        EntryState.Added => Change ??= new InMemoryStagedChange(this, StagedChangeState.Added),
        EntryState.Modified => Change ??= new InMemoryStagedChange(this, StagedChangeState.Modified),
        EntryState.Deleted => Change ??= new InMemoryStagedChange(this, StagedChangeState.Deleted),
        _ => null,
    };
}

/// <summary>A change staged in a unit of work, as the commit sequence of <c>UnitOfWorkBase</c> sees it.</summary>
internal sealed class InMemoryStagedChange(TrackedEntry entry, StagedChangeState state) : StagedChange(entry.Entity, state)
{
    public TrackedEntry Entry { get; } = entry;

    /// <summary>The version the stored row must still have, when the entity is versioned and updated or removed.</summary>
    public long? ExpectedVersion { get; private set; }

    protected override bool TryGetOriginalDeletedAt(out DateTime? originalDeletedAt)
    {
        if (Entry.Original is IDeletableEntity original)
        {
            originalDeletedAt = original.DeletedAt;
            return true;
        }

        originalDeletedAt = null;
        return false;
    }

    protected override void ExpectVersion(long expectedVersion) => ExpectedVersion = expectedVersion;

    protected override void RevertExpectedVersion() => ExpectedVersion = null;
}

/// <summary>
/// The entities one unit of work tracks, with the same rules as EF Core's change tracker: one instance per key,
/// changes to tracked entities detected at commit, and an insert removed again before the commit never written.
/// </summary>
internal sealed class ChangeTracker(IEntityCloner cloner)
{
    private readonly List<TrackedEntry> _entries = [];

    /// <summary>
    /// Returns the tracked instance of a row just read, or starts tracking <paramref name="row"/>, a fresh copy.
    /// </summary>
    public object Track(Type table, object row)
    {
        var key = new RowKey(table, EntityKeys.Get(row)!);

        if (FindByKey(key) is { } tracked)
            return tracked.Entity;

        _entries.Add(new TrackedEntry(table, row, EntryState.Unchanged, cloner.Clone(row)));
        return row;
    }

    /// <summary>An entity staged for insertion whose key is already set, such as one inserted earlier and given a key.</summary>
    public object? FindAdded(RowKey key) =>
        _entries.FirstOrDefault(e => e.State == EntryState.Added && e.Key == key)?.Entity;

    public void Add(Type table, object entity)
    {
        if (FindByReference(entity) is { } entry)
            entry.State = EntryState.Added;
        else
            _entries.Add(new TrackedEntry(table, entity, EntryState.Added, original: null));
    }

    /// <summary>Stages an update of <paramref name="entity"/>.</summary>
    /// <param name="table">The entity's table.</param>
    /// <param name="entity">The entity.</param>
    /// <param name="stored">A copy of the stored row, used when the entity isn't tracked yet.</param>
    public void Update(Type table, object entity, Func<object?> stored)
    {
        if (FindByReference(entity) is { } entry)
        {
            if (entry.State != EntryState.Added)
            {
                entry.State = EntryState.Modified;
                entry.Partial = false;
            }

            return;
        }

        EnsureKeyNotTracked(table, entity);
        _entries.Add(new TrackedEntry(table, entity, EntryState.Modified, stored()));
    }

    /// <summary>Stages an removal of <paramref name="entity"/>.</summary>
    /// <param name="table">The entity's table.</param>
    /// <param name="entity">The entity.</param>
    /// <param name="stored">A copy of the stored row, used when the entity isn't tracked yet.</param>
    public void Remove(Type table, object entity, Func<object?> stored)
    {
        if (FindByReference(entity) is { } entry)
        {
            // An insert removed before the commit is never written.
            if (entry.State == EntryState.Added)
                _entries.Remove(entry);
            else
                entry.State = EntryState.Deleted;

            return;
        }

        EnsureKeyNotTracked(table, entity);
        _entries.Add(new TrackedEntry(table, entity, EntryState.Deleted, stored()));
    }

    /// <summary>
    /// Makes sure <paramref name="entity"/> is tracked before a soft delete or restore changes it, so the change is
    /// detected: an untracked entity is attached as unchanged, and one staged for removal is revived as an update.
    /// </summary>
    public void Attach(Type table, object entity)
    {
        if (FindByReference(entity) is { } entry)
        {
            if (entry.State == EntryState.Deleted)
            {
                entry.State = EntryState.Modified;
                entry.Partial = entry.Original is not null;
            }

            return;
        }

        EnsureKeyNotTracked(table, entity);
        _entries.Add(new TrackedEntry(table, entity, EntryState.Unchanged, cloner.Clone(entity)));
    }

    /// <summary>Marks every tracked entity changed since it was read as modified, then returns the staged changes.</summary>
    public IReadOnlyList<InMemoryStagedChange> DetectChanges()
    {
        foreach (var entry in _entries)
        {
            entry.EnsureKeyUnchanged();

            if (entry.State == EntryState.Unchanged && !cloner.AreEqual(entry.Original!, entry.Entity))
            {
                entry.State = EntryState.Modified;
                entry.Partial = true;
            }
        }

        return [.. _entries.Select(e => e.GetChange()).OfType<InMemoryStagedChange>()];
    }

    /// <summary>After a successful commit: what was written is now the unchanged state, and removed rows are forgotten.</summary>
    public void AcceptChanges()
    {
        _entries.RemoveAll(e => e.State == EntryState.Deleted);

        foreach (var entry in _entries)
        {
            entry.State = EntryState.Unchanged;
            entry.Original = cloner.Clone(entry.Entity);
            entry.Partial = false;
            entry.EstablishKey();
        }
    }

    private TrackedEntry? FindByReference(object entity) => _entries.FirstOrDefault(e => ReferenceEquals(e.Entity, entity));

    private TrackedEntry? FindByKey(RowKey key) => _entries.FirstOrDefault(e => e.Key == key);

    private void EnsureKeyNotTracked(Type table, object entity)
    {
        if (EntityKeys.Get(entity) is { } key && !EntityKeys.IsUnset(key) && FindByKey(new RowKey(table, key)) is not null)
        {
            throw new InvalidOperationException(
                $"Another instance of {table.Name} with the key '{key}' is already tracked by this unit of work. Update " +
                "the instance you read, or use a new unit of work. (EF Core refuses this too.)");
        }
    }
}
