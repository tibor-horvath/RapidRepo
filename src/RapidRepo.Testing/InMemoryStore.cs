using RapidRepo.Testing.Internal;

namespace RapidRepo.Testing;

/// <summary>
/// An in-memory database for unit tests: the committed rows that every <see cref="InMemoryUnitOfWork{TUserKey}"/>
/// opened on it shares, like separate requests sharing one database. Create one per test.
/// </summary>
/// <remarks>
/// <para>
/// The store keeps rows, not object graphs: its own copies of each entity's values, without related entities. Units
/// of work only see each other's changes once they commit.
/// </para>
/// <para>
/// Meant for tests, not as a production cache: commits are serialized with a lock, and performance is not a goal.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// var store = new InMemoryStore();
/// store.Seed(new Product { Name = "Widget", Price = 12m });
///
/// var unitOfWork = new InMemoryUnitOfWork&lt;Guid&gt;(store, defaultUserKey: Guid.Empty);
/// </code>
/// </example>
public sealed class InMemoryStore
{
    private readonly Dictionary<Type, IKeySequence?> _keys = [];

    /// <summary>
    /// Initializes a new, empty store.
    /// </summary>
    /// <param name="configure">Sets the store's options, or <see langword="null"/> for the defaults.</param>
    public InMemoryStore(Action<InMemoryStoreOptions>? configure = null)
    {
        var options = new InMemoryStoreOptions();
        configure?.Invoke(options);
        options.Freeze();
        Options = options;
    }

    internal InMemoryStoreOptions Options { get; }

    internal AsyncLock Lock { get; } = new();

    internal CommittedRows Committed { get; } = new();

    /// <summary>
    /// Stores <paramref name="entities"/> exactly as given, without a commit: no audit stamping, no version increment,
    /// no tenant stamping or checks. Use it to arrange existing rows in states a commit wouldn't produce, such as rows
    /// created by another user, soft-deleted rows, or another tenant's rows.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A key left at its default (<c>0</c>, <see cref="Guid.Empty"/>) is generated, the same way an insert generates
    /// one, and written back to the given entity. A key the caller set is kept, and generated keys never collide with
    /// it, whatever the order of the entities.
    /// </para>
    /// <para>
    /// The store keeps copies, so changing the given objects afterwards doesn't change stored state. The rows are
    /// visible right away to every unit of work on the store, including ones opened before. Seeding while a
    /// transaction is open writes the committed rows, not the transaction's.
    /// </para>
    /// </remarks>
    /// <param name="entities">The entities, of any entity types.</param>
    /// <exception cref="InvalidOperationException">
    /// A key is already in the store or given twice, or an entity has no key and its key type can't be generated.
    /// Nothing is stored, and no key is written back.
    /// </exception>
    public void Seed(params object[] entities) => Seed((IEnumerable<object>)entities);

    /// <inheritdoc cref="Seed(object[])" />
    public void Seed(IEnumerable<object> entities)
    {
        ArgumentNullException.ThrowIfNull(entities);

        var rows = entities.ToList();
        if (rows.Any(e => e is null))
            throw new ArgumentException("The entities to seed contain null.", nameof(entities));

        using var held = Lock.Enter();

        foreach (var (key, row) in PrepareInserts(Committed, [.. rows.Select(e => (e.GetType(), e))]))
            Committed.Put(key, row);
    }

    /// <summary>
    /// Gets a copy of every committed row of <typeparamref name="TEntity"/>, as stored: soft-deleted rows and every
    /// tenant's rows included, in key order. For assertions; the application reads through a unit of work.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <returns>The rows.</returns>
    public IReadOnlyList<TEntity> Rows<TEntity>()
        where TEntity : class
    {
        List<object> rows;

        using (Lock.Enter())
            rows = [.. Committed.Rows(typeof(TEntity))];

        // Stored rows are never changed in place, so they can be copied after the lock is released.
        return [.. rows.Select(row => (TEntity)Options.Cloner.Clone(row))];
    }

    /// <summary>
    /// Gives each insert its key and copies it, before anything is written: keys set by the caller are checked and
    /// observed first, so a generated key never collides with one of them. When anything fails, the keys generated
    /// here are taken back from the entities and nothing is written. Called under the lock.
    /// </summary>
    /// <param name="view">The rows the inserts are checked against.</param>
    /// <param name="inserts">The entities to insert, with their tables.</param>
    /// <returns>The rows to write.</returns>
    /// <exception cref="InvalidOperationException">A key is already used or given twice, or can't be generated.</exception>
    internal List<(RowKey Key, object Row)> PrepareInserts(IRowSet view, IReadOnlyList<(Type Table, object Entity)> inserts)
    {
        var keys = new HashSet<RowKey>();
        var generated = new List<object>();

        try
        {
            foreach (var (table, entity) in inserts)
            {
                if (EntityKeys.Get(entity) is { } key && !EntityKeys.IsUnset(key))
                {
                    Reserve(view, keys, new RowKey(table, key));
                    Lock.Callback(() => KeySequence(table)?.Observe(key));
                }
                else
                {
                    EnsureGenerated(table);
                }
            }

            var prepared = new List<(RowKey, object)>(inserts.Count);

            foreach (var (table, entity) in inserts)
            {
                var key = EntityKeys.Get(entity);

                if (EntityKeys.IsUnset(key))
                {
                    key = Lock.Callback(() => EnsureGenerated(table).Next());
                    EntityKeys.Set(entity, key);
                    generated.Add(entity);
                    Reserve(view, keys, new RowKey(table, key));
                }

                prepared.Add((new RowKey(table, key!), CloneRow(entity)));
            }

            return prepared;
        }
        catch
        {
            foreach (var entity in generated)
                EntityKeys.Reset(entity);

            throw;
        }
    }

    /// <summary>A copy of <paramref name="row"/>, made while the lock is held.</summary>
    internal object CloneRow(object row) => Lock.Callback(() => Options.Cloner.Clone(row));

    internal static InvalidOperationException DuplicateKey(Type table, object key) =>
        new($"A {table.Name} with the key '{key}' already exists. Nothing was written.");

    /// <summary>The key sequence of <paramref name="table"/>, or throws when its keys aren't generated.</summary>
    /// <exception cref="InvalidOperationException">The store doesn't generate keys of the table's key type.</exception>
    internal IKeySequence EnsureGenerated(Type table) =>
        KeySequence(table)
        ?? throw new InvalidOperationException(
            $"The {table.Name} has no key, and the store doesn't generate {EntityKeys.KeyType(table).Name} keys. Set " +
            $"its Id, or register a generator with {nameof(InMemoryStoreOptions)}.{nameof(InMemoryStoreOptions.UseKeyGenerator)}.");

    private static void Reserve(IRowSet view, HashSet<RowKey> keys, RowKey key)
    {
        if (!keys.Add(key) || view.Find(key) is not null)
            throw DuplicateKey(key.Table, key.Key);
    }

    private IKeySequence? KeySequence(Type table)
    {
        if (!_keys.TryGetValue(table, out var sequence))
            _keys[table] = sequence = Lock.Callback(() => Options.CreateKeySequence(EntityKeys.KeyType(table)));

        return sequence;
    }
}
