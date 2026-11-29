using RapidRepo.Auditing;
using RapidRepo.Entities;
using RapidRepo.Repositories.Interfaces;
using RapidRepo.Testing.Conformance;
using RapidRepo.UnitOfWork;
using System.Reflection;

namespace RapidRepo.Tests.Conformance;

/// <summary>
/// A LINQ-to-objects store for the read conformance suites. It exists to show that a provider built on
/// <see cref="Repositories.ReadOnlyRepositoryBase{TEntity, TKey}"/> needs only the specification reads; it is not a
/// general-purpose provider. Versioned entities and tenancy are not supported.
/// </summary>
/// <remarks>
/// Rows are copied in and out, so a session only sees what was committed, never another session's instances.
/// </remarks>
public sealed class LinqConformanceStore : IConformanceStore
{
    private static readonly MethodInfo CloneMethod =
        typeof(object).GetMethod(nameof(MemberwiseClone), BindingFlags.Instance | BindingFlags.NonPublic)!;

    private readonly Dictionary<Type, object> _tables = [];
    private int _lastKey;

    /// <inheritdoc />
    public IConformanceSession OpenSession(TimeProvider clock, ICurrentUserProvider<Guid>? currentUserProvider = null) =>
        new LinqConformanceSession(new LinqUnitOfWork(this, clock, currentUserProvider));

    /// <summary>Gets a copy of every committed row of <typeparamref name="TEntity"/>.</summary>
    internal IEnumerable<TEntity> Rows<TEntity, TKey>()
        where TEntity : BaseEntity<TKey>
        where TKey : notnull =>
        Table<TEntity, TKey>().Values.Select(Copy).ToList();

    /// <summary>Gets a copy of the committed row with identifier <paramref name="id"/>, if there is one.</summary>
    internal TEntity? Find<TEntity, TKey>(TKey id)
        where TEntity : BaseEntity<TKey>
        where TKey : notnull =>
        Table<TEntity, TKey>().TryGetValue(id, out var row) ? Copy(row) : null;

    /// <summary>Inserts a copy of <paramref name="entity"/>, generating its key when it has none.</summary>
    internal void Insert<TEntity, TKey>(TEntity entity)
        where TEntity : BaseEntity<TKey>
        where TKey : notnull
    {
        if (EqualityComparer<TKey>.Default.Equals(entity.Id, default))
            entity.Id = NextKey<TKey>();

        Table<TEntity, TKey>().Add(entity.Id, Copy(entity));
    }

    /// <summary>Replaces the row of <paramref name="entity"/> with a copy of it.</summary>
    internal void Replace<TEntity, TKey>(TEntity entity)
        where TEntity : BaseEntity<TKey>
        where TKey : notnull =>
        Table<TEntity, TKey>()[entity.Id] = Copy(entity);

    /// <summary>Removes the row of <paramref name="entity"/>.</summary>
    internal void Remove<TEntity, TKey>(TEntity entity)
        where TEntity : BaseEntity<TKey>
        where TKey : notnull =>
        Table<TEntity, TKey>().Remove(entity.Id);

    /// <inheritdoc />
    public void Dispose()
    {
    }

    private Dictionary<TKey, TEntity> Table<TEntity, TKey>()
        where TKey : notnull
    {
        if (!_tables.TryGetValue(typeof(TEntity), out var table))
            _tables[typeof(TEntity)] = table = new Dictionary<TKey, TEntity>();

        return (Dictionary<TKey, TEntity>)table;
    }

    private TKey NextKey<TKey>() =>
        typeof(TKey) == typeof(int)
            ? (TKey)(object)++_lastKey
            : throw new NotSupportedException($"{nameof(LinqConformanceStore)} only generates int keys.");

    private static TEntity Copy<TEntity>(TEntity entity) => (TEntity)CloneMethod.Invoke(entity, null)!;
}

/// <summary>A session over <see cref="LinqConformanceStore"/>: one unit of work and its repositories.</summary>
/// <param name="unitOfWork">The session's unit of work.</param>
internal sealed class LinqConformanceSession(LinqUnitOfWork unitOfWork) : IConformanceSession
{
    /// <inheritdoc />
    public IUnitOfWork<Guid> UnitOfWork => unitOfWork;

    /// <inheritdoc />
    public IRepository<TEntity, TKey> Repository<TEntity, TKey>()
        where TEntity : BaseEntity<TKey>
        where TKey : notnull =>
        new LinqRepository<TEntity, TKey>(unitOfWork);

    /// <inheritdoc />
    public void Dispose()
    {
    }
}
