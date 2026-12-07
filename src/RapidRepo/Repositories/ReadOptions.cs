namespace RapidRepo.Repositories;

/// <summary>
/// Provider-neutral options for a read through <see cref="Interfaces.IReadOnlyRepository{TEntity, TKey}"/>.
/// </summary>
/// <remarks>
/// <para>
/// Providers may accept a subclass that carries provider-specific hints, such as <c>EfReadOptions&lt;TEntity&gt;</c>
/// in RapidRepo.EntityFrameworkCore. A provider that receives a subclass it does not recognise honours the members
/// declared here and ignores the rest, so passing another provider's options is never an error.
/// </para>
/// <para>
/// New options are added as properties, so adding one never changes a repository signature.
/// </para>
/// </remarks>
public class ReadOptions
{
    /// <summary>
    /// The default options: soft-deleted entities are excluded.
    /// </summary>
    public static readonly ReadOptions Default = new();

    /// <summary>
    /// Gets a value indicating whether soft-deleted entities (those implementing
    /// <see cref="Entities.Interfaces.IDeletableEntity"/> with a <c>DeletedAt</c> value) are included in the results.
    /// </summary>
    /// <remarks>
    /// This only concerns soft delete. Other provider-level filters, such as tenant isolation, are meant to stay in
    /// force; a provider that cannot separate the two documents what it bypasses.
    /// </remarks>
    public bool IncludeDeleted { get; init; }

    /// <summary>
    /// Gets a value indicating whether returned entities are tracked for changes, so that changes to them are saved
    /// when the unit of work commits. Defaults to <see langword="true"/>.
    /// </summary>
    /// <remarks>
    /// Set it to <see langword="false"/> for reads that only display data. Projections, counts and existence checks
    /// are never tracked, and a provider without change tracking ignores it.
    /// </remarks>
    public bool Track { get; init; } = true;
}

/// <summary>
/// <see cref="ReadOptions"/> for reads of <typeparamref name="TEntity"/>, with the related data to load.
/// </summary>
/// <remarks>
/// <para>
/// Pass it wherever the repository contract takes a <see cref="ReadOptions"/>. The members of this class concern
/// <typeparamref name="TEntity"/> only: a repository for another entity type honours
/// <see cref="ReadOptions.IncludeDeleted"/> and ignores the rest, <see cref="ReadOptions.Track"/> included.
/// </para>
/// <para>
/// Providers may accept a subclass that carries provider-specific hints, such as <c>EfReadOptions&lt;TEntity&gt;</c>
/// in RapidRepo.EntityFrameworkCore.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// repository.GetById(id, new ReadOptions&lt;FuelEntry&gt;
/// {
///     Includes = Includes&lt;FuelEntry&gt;.Of(f =&gt; f.Vehicle).ThenInclude(v =&gt; v.Household),
///     Track = false,
/// });
/// </code>
/// </example>
/// <typeparam name="TEntity">The type of the entity being read.</typeparam>
public class ReadOptions<TEntity> : ReadOptions
    where TEntity : class
{
    /// <summary>
    /// Gets the related data to load with the entities, or <see langword="null"/> to load none.
    /// </summary>
    public Includes<TEntity>? Includes { get; init; }
}
