using Microsoft.EntityFrameworkCore.Query;
using RapidRepo.EntityFrameworkCore.Internal;
using RapidRepo.Repositories;

namespace RapidRepo.EntityFrameworkCore;

/// <summary>
/// <see cref="ReadOptions"/> with the EF Core specific hints: includes, tracking, split queries and query filters.
/// </summary>
/// <remarks>
/// Pass it wherever the repository contract takes a <see cref="ReadOptions"/>. Other providers ignore the EF
/// members and honour only <see cref="ReadOptions.IncludeDeleted"/>, as do EF repositories for a different
/// <typeparamref name="TEntity"/>.
/// </remarks>
/// <example>
/// <code>
/// repository.GetAll(
///     Specification&lt;Employee&gt;.Where(e =&gt; e.IsActive).OrderBy(e =&gt; e.LastName),
///     new EfReadOptions&lt;Employee&gt; { Include = q =&gt; q.Include(e =&gt; e.Company), Track = false });
/// </code>
/// </example>
/// <typeparam name="TEntity">The type of the entity being read.</typeparam>
public sealed class EfReadOptions<TEntity> : ReadOptions
    where TEntity : class
{
    /// <summary>
    /// Gets the related data to load, for example <c>q =&gt; q.Include(e =&gt; e.Company)</c>.
    /// </summary>
    public Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? Include { get; init; }

    /// <summary>
    /// Gets an ordering applied directly to the query. When set, it replaces the <see cref="SortOrder{TEntity}"/>
    /// passed to the repository method.
    /// </summary>
    /// <remarks>
    /// Superseded by <see cref="Specification{TEntity}.Order"/>, which providers can inspect and translate, rejecting
    /// sort keys they cannot translate rather than sorting in memory. A
    /// specification read that sets both throws <see cref="ArgumentException"/>; the other reads keep giving this
    /// option precedence. For an ordering a <see cref="SortOrder{TEntity}"/> cannot express, sort the query from
    /// <see cref="IEfReadOnlyRepository{TEntity, TKey}.Query"/> instead.
    /// </remarks>
    [Obsolete(ReadObsoletions.OrderBy, DiagnosticId = ReadObsoletions.DiagnosticId, UrlFormat = ReadObsoletions.UrlFormat)]
    public Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? OrderBy { get; init; }

    /// <summary>
    /// Gets a value indicating whether collection includes load through split queries. See
    /// <see href="https://learn.microsoft.com/ef/core/querying/single-split-queries"/>.
    /// </summary>
    public bool SplitQuery { get; init; }

    /// <summary>
    /// Gets a value indicating whether returned entities are tracked by the <c>DbContext</c>. Defaults to
    /// <see langword="true"/>. Projections and aggregates are never tracked.
    /// </summary>
    public bool Track { get; init; } = true;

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
