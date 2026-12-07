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
    /// one, and written back to the given entity. A key the caller set is kept, and later generated keys never
    /// collide with it.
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
    /// Nothing is stored.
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

        // Every check first, so nothing is stored when one fails.
        var given = new HashSet<RowKey>();
        foreach (var entity in rows)
        {
            var table = entity.GetType();
            var key = EntityKeys.Get(entity);

            if (EntityKeys.IsUnset(key))
            {
                EnsureGenerated(table);
            }
            else if (!given.Add(new RowKey(table, key!)) || Committed.Find(new RowKey(table, key!)) is not null)
            {
                throw DuplicateKey(table, key!);
            }
        }

        foreach (var entity in rows)
        {
            var key = AssignKey(entity.GetType(), entity);
            Committed.Put(new RowKey(entity.GetType(), key), Options.Cloner.Clone(entity));
        }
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
        using var held = Lock.Enter();
        return [.. Committed.Rows(typeof(TEntity)).Select(row => (TEntity)Options.Cloner.Clone(row))];
    }

    /// <summary>
    /// Gives <paramref name="entity"/> a generated key when it has none, and otherwise moves the key sequence past its
    /// key. Called under the lock.
    /// </summary>
    /// <returns>The entity's key.</returns>
    internal object AssignKey(Type table, object entity)
    {
        var key = EntityKeys.Get(entity);

        if (EntityKeys.IsUnset(key))
        {
            key = EnsureGenerated(table).Next();
            EntityKeys.Set(entity, key);
            return key;
        }

        KeySequence(table)?.Observe(key!);
        return key!;
    }

    internal static InvalidOperationException DuplicateKey(Type table, object key) =>
        new($"A {table.Name} with the key '{key}' already exists. Nothing was written.");

    /// <summary>The key sequence of <paramref name="table"/>, or throws when its keys aren't generated.</summary>
    /// <exception cref="InvalidOperationException">The store doesn't generate keys of the table's key type.</exception>
    internal IKeySequence EnsureGenerated(Type table) =>
        KeySequence(table)
        ?? throw new InvalidOperationException(
            $"The {table.Name} has no key, and the store doesn't generate {EntityKeys.KeyType(table).Name} keys. Set " +
            $"its Id, or register a generator with {nameof(InMemoryStoreOptions)}.{nameof(InMemoryStoreOptions.UseKeyGenerator)}.");

    private IKeySequence? KeySequence(Type table)
    {
        if (!_keys.TryGetValue(table, out var sequence))
            _keys[table] = sequence = Options.CreateKeySequence(EntityKeys.KeyType(table));

        return sequence;
    }
}
