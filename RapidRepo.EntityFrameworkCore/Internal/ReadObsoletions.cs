namespace RapidRepo.EntityFrameworkCore.Internal;

/// <summary>
/// Messages and the diagnostic ID for the read API that RapidRepo 10.0 replaces with specifications.
/// </summary>
/// <remarks>
/// The ID is shared with the RRMIG002 analyzer in the RapidRepo package, which flags the repository read overloads
/// that take an <c>orderBy</c>, or a <c>selector</c> together with a <c>condition</c>. One ID lets an application
/// silence the whole migration at once (<c>&lt;NoWarn&gt;RRMIG002&lt;/NoWarn&gt;</c>).
/// </remarks>
internal static class ReadObsoletions
{
    public const string DiagnosticId = "RRMIG002";

    public const string UrlFormat =
        "https://github.com/tibor-horvath/RapidRepo/blob/master/docs/migration/9.x-to-10.0.md";

    private const string Suffix = " It will be removed in RapidRepo 10.0.";

    public const string OrderBy =
        "Set the order on the Specification<TEntity> instead (Specification<TEntity>.OrderBy or SortOrder<TEntity>)." +
        Suffix;

    public const string BuildQuery = "Use BuildQuery(Specification<TEntity>?, ReadOptions?) instead." + Suffix;
}
