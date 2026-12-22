using RapidRepo.Entities;

namespace RapidRepo.Repositories.Interfaces;

/// <summary>
/// Represents a generic read-only repository interface for querying entities.
/// </summary>
/// <remarks>
/// <para>
/// The contract is provider-neutral. What to read is a <see cref="Specification{TEntity}"/>: criteria, a
/// declarative <see cref="SortOrder{TEntity}"/> and, for <see cref="Specification{TEntity, TResult}"/>, a projection,
/// all expression trees. How to read travels in a <see cref="ReadOptions"/>, which a provider
/// may subclass to carry its own hints (for example <c>EfReadOptions&lt;TEntity&gt;</c> for includes, tracking and
/// split queries in RapidRepo.EntityFrameworkCore).
/// </para>
/// <para>
/// Unless <see cref="ReadOptions.IncludeDeleted"/> is set, soft-deleted entities are excluded.
/// </para>
/// <para>
/// Every provider translates a common set of conditions (comparisons, <c>&amp;&amp;</c>, <c>||</c>, <c>!</c>, null
/// checks, <see cref="string"/> <c>StartsWith</c>/<c>EndsWith</c>/<c>Contains</c> and <c>Contains</c> on an in-memory
/// collection) and throws <see cref="NotSupportedException"/> for conditions it cannot translate. Filtering, sorting
/// and paging always happen in the store. Selectors run in the store where the provider can translate them; otherwise
/// the provider applies them in memory to the rows it read.
/// </para>
/// <para>
/// Paging without a sort order orders by <c>Id</c>, so every provider returns the same, stable pages, and so does
/// a windowed specification (<see cref="Specification{TEntity}.Skip"/>, <see cref="Specification{TEntity}.Take"/>).
/// Other reads without a sort order return entities in whatever order the provider produces. The paged reads
/// (<c>GetAllPaged</c>, <c>GetSlice</c> and <c>GetSliceAfter</c>) set their own window, so they throw
/// <see cref="ArgumentException"/> for a windowed specification, and <see cref="NotSupportedException"/> for a
/// distinct one.
/// </para>
/// <para>
/// Each read comes in these forms:
/// <list type="bullet">
/// <item>a <see cref="Specification{TEntity}"/>, optional, so <c>GetAll()</c> reads every entity;</item>
/// <item>a builder lambda, <c>GetAll(spec =&gt; spec.Where(e =&gt; e.IsActive))</c>, where the repository supplies the
/// entity type;</item>
/// <item>a condition, for short filters without an order: <c>GetAll(e =&gt; e.IsActive)</c>;</item>
/// <item>a selector, for a projection of every entity without an order: <c>GetAll(e =&gt; new { e.Id })</c>.</item>
/// </list>
/// Anything ordered, or a projection that also filters, takes a specification.
/// </para>
/// <para>
/// Specification projections take any result type, including scalars:
/// <c>GetAll(new Specification&lt;Employee&gt;().Select(e =&gt; e.Id))</c>. The selector overloads require a
/// reference-type result, so that <c>GetAll(e =&gt; e.IsActive)</c> can only mean a condition, never a
/// <see langword="bool"/> projection.
/// </para>
/// </remarks>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
/// <typeparam name="TKey">The type of the entity identifier.</typeparam>
public partial interface IReadOnlyRepository<TEntity, in TKey>
    where TEntity : BaseEntity<TKey>
    where TKey : notnull
{
    // The members are split by area into partial files:
    // IReadOnlyRepository.ById.cs          ExistsById, GetById, GetByIds
    // IReadOnlyRepository.Aggregates.cs    Any, Count, Max, Min
    // IReadOnlyRepository.Sum.cs           Sum, one overload per numeric type
    // IReadOnlyRepository.Average.cs       Average, one overload per numeric type
    // IReadOnlyRepository.Grouped.cs       CountBy, SumBy
    // IReadOnlyRepository.FirstOrSingle.cs GetFirstOrDefault, GetFirst, GetSingleOrDefault, GetSingle
    // IReadOnlyRepository.GetAll.cs        GetAll
    // IReadOnlyRepository.Paging.cs        GetAllPaged, GetSlice, GetSliceAfter
}
