using RapidRepo.Auditing;
using RapidRepo.Entities;
using RapidRepo.Entities.Interfaces;
using RapidRepo.Repositories.Interfaces;
using RapidRepo.Testing.Conformance;
using RapidRepo.UnitOfWork;

namespace RapidRepo.Tests.Conformance;

/// <summary>
/// The unit of work of <see cref="LinqConformanceStore"/>: it keeps staged changes in a list and applies them to the
/// store on commit, through the commit sequence of <see cref="UnitOfWorkBase{TUserKey}"/>.
/// </summary>
internal sealed class LinqUnitOfWork(
    LinqConformanceStore store,
    TimeProvider clock,
    ICurrentUserProvider<Guid>? currentUserProvider)
    : UnitOfWorkBase<Guid>(ConformanceDefaults.DefaultUser, serviceProvider: null, clock, currentUserProvider)
{
    private readonly List<LinqStagedChange> _staged = [];

    /// <summary>Gets the store the unit of work commits to.</summary>
    public LinqConformanceStore Store => store;

    /// <summary>Gets the clock for provisional deletion times.</summary>
    public TimeProvider Clock { get; } = clock;

    /// <summary>
    /// Stages a change. A change to an entity staged for insertion keeps it an insertion, or cancels it for a removal;
    /// otherwise the latest change replaces the earlier one.
    /// </summary>
    public void Stage(LinqStagedChange change)
    {
        var index = _staged.FindIndex(c => ReferenceEquals(c.Entity, change.Entity));

        if (index >= 0 && _staged[index].State == StagedChangeState.Added)
        {
            if (change.State == StagedChangeState.Deleted)
                _staged.RemoveAt(index);

            return;
        }

        if (index >= 0)
            _staged.RemoveAt(index);

        _staged.Add(change);
    }

    /// <summary>Finds a staged, not removed entity with identifier <paramref name="id"/>.</summary>
    public TEntity? FindStaged<TEntity, TKey>(TKey id)
        where TEntity : BaseEntity<TKey>
        where TKey : notnull =>
        _staged
            .Where(c => c.State != StagedChangeState.Deleted)
            .Select(c => c.Entity)
            .OfType<TEntity>()
            .FirstOrDefault(e => id.Equals(e.Id));

    /// <inheritdoc />
    protected override IRepository<TEntity, TKey> CreateRepository<TEntity, TKey>() =>
        new LinqRepository<TEntity, TKey>(this);

    /// <inheritdoc />
    protected override IReadOnlyList<StagedChange> GetStagedChanges() => _staged;

    /// <inheritdoc />
    protected override void PersistStagedChanges()
    {
        foreach (var change in _staged)
            change.ApplyTo(store);

        _staged.Clear();
    }
}

/// <summary>A change staged in <see cref="LinqUnitOfWork"/>.</summary>
internal abstract class LinqStagedChange : StagedChange
{
    private readonly bool _hasOriginalDeletedAt;
    private readonly DateTime? _originalDeletedAt;

    /// <summary>Initializes a change.</summary>
    /// <param name="entity">The changed entity.</param>
    /// <param name="state">The kind of change.</param>
    /// <param name="original">
    /// The entity as it was before the change, for a soft-deletable entity's update, so the commit can tell a soft
    /// delete or restore from a plain update.
    /// </param>
    protected LinqStagedChange(object entity, StagedChangeState state, IDeletableEntity? original)
        : base(entity, state)
    {
        _hasOriginalDeletedAt = original is not null;
        _originalDeletedAt = original?.DeletedAt;
    }

    /// <summary>Writes the change to <paramref name="store"/>.</summary>
    public abstract void ApplyTo(LinqConformanceStore store);

    /// <inheritdoc />
    protected internal override bool TryGetOriginalDeletedAt(out DateTime? originalDeletedAt)
    {
        originalDeletedAt = _originalDeletedAt;
        return _hasOriginalDeletedAt;
    }
}

/// <inheritdoc />
internal sealed class LinqStagedChange<TEntity, TKey>(
    TEntity entity,
    StagedChangeState state,
    IDeletableEntity? original = null)
    : LinqStagedChange(entity, state, original)
    where TEntity : BaseEntity<TKey>
    where TKey : notnull
{
    /// <inheritdoc />
    public override void ApplyTo(LinqConformanceStore store)
    {
        switch (State)
        {
            case StagedChangeState.Added:
                store.Insert<TEntity, TKey>(entity);
                break;
            case StagedChangeState.Modified:
                store.Replace<TEntity, TKey>(entity);
                break;
            case StagedChangeState.Deleted:
                store.Remove<TEntity, TKey>(entity);
                break;
        }
    }
}
