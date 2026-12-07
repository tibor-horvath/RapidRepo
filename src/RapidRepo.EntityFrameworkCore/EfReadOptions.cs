using Microsoft.EntityFrameworkCore.Query;
using RapidRepo.Repositories;

namespace RapidRepo.EntityFrameworkCore;

/// <summary>
/// <see cref="ReadOptions{TEntity}"/> with the EF Core specific hints: EF includes, split queries and query filters.
/// </summary>
/// <remarks>
/// <para>
/// Pass it wherever the repository contract takes a <see cref="ReadOptions"/>. Other providers ignore the EF
/// members, and EF repositories for a different <typeparamref name="TEntity"/> honour only
/// <see cref="ReadOptions.IncludeDeleted"/>.
/// </para>
/// <para>
/// For includes and tracking, <see cref="ReadOptions{TEntity}"/> needs no EF Core reference:
/// <see cref="ReadOptions{TEntity}.Includes"/> and <see cref="ReadOptions.Track"/> work with any provider. When both
/// <see cref="ReadOptions{TEntity}.Includes"/> and <see cref="Include"/> are set, both are applied.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// repository.GetAll(
///     Specification&lt;Employee&gt;.Where(e =&gt; e.IsActive).OrderBy(e =&gt; e.LastName),
///     new EfReadOptions&lt;Employee&gt; { Include = q =&gt; q.Include(e =&gt; e.Company), Track = false });
/// </code>
/// </example>
/// <typeparam name="TEntity">The type of the entity being read.</typeparam>
public sealed class EfReadOptions<TEntity> : ReadOptions<TEntity>
    where TEntity : class
{
    /// <summary>
    /// Gets the related data to load, for example <c>q =&gt; q.Include(e =&gt; e.Company)</c>.
    /// </summary>
    public Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? Include { get; init; }

    /// <summary>
    /// Gets a value indicating whether collection includes load through split queries. See
    /// <see href="https://learn.microsoft.com/ef/core/querying/single-split-queries"/>.
    /// </summary>
    public bool SplitQuery { get; init; }

    /// <summary>
    /// Gets a value indicating whether returned entities are tracked by the <c>DbContext</c>. Defaults to
    /// <see langword="true"/>. Projections and aggregates are never tracked.
    /// </summary>
    /// <remarks>
    /// The same value as <see cref="ReadOptions.Track"/>, which it is declared over so that code compiled against
    /// earlier versions keeps working.
    /// </remarks>
    public new bool Track
    {
        get => base.Track;
        init => base.Track = value;
    }

    /// <summary>
    /// Gets a value indicating whether every global query filter is bypassed, not only the soft-delete one.
    /// </summary>
    /// <remarks>
    /// The tenant filter of <c>AddTenantQueryFilters</c> is the exception: it stays in the query, on the root and on
    /// the tenant entities reached through navigations, and lifts itself only while the query runs inside a host
    /// scope. On a tenant entity, this option throws outside a host scope.
    /// </remarks>
    public bool IgnoreAllQueryFilters { get; init; }
}
