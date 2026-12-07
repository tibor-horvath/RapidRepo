namespace RapidRepo.Attributes;

/// <summary>
/// Instructs <c>RapidRepo.SourceGenerators</c> to generate a repository-properties interface
/// and matching partial-class implementations for the attributed Unit of Work class, or to add repository
/// properties to the attributed unit-of-work interface.
/// </summary>
/// <remarks>
/// <para>The attributed class or interface must be <c>partial</c>.</para>
/// <para>
/// On an interface, the generator adds the repository properties to the interface itself, so it can live in another
/// assembly than the DbContext and the unit-of-work class, such as the application layer. Its sources are entity
/// types only. A class with <c>[GenerateUnitOfWork]</c> that implements such an interface, directly or through
/// another interface, implements its repository properties, wherever the interface is declared.
/// </para>
/// <para>
/// Each source is either a type with <c>DbSet&lt;TEntity&gt;</c> properties, such as an EF Core <c>DbContext</c>, or
/// an entity type deriving from <see cref="Entities.BaseEntity{TId}"/>. Entities from either kind of source get
/// <c>IRepository&lt;TEntity, TKey&gt;</c> properties backed by <c>GetRepository&lt;TEntity, TKey&gt;()</c> (zero DI
/// overhead). An entity source's property is named after the entity in plural, for example <c>Product</c> becomes
/// <c>Products</c>.
/// </para>
/// <para>Custom repository interfaces are resolved via <c>ResolveRepository&lt;TRepo&gt;()</c> (DI-backed).</para>
/// </remarks>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface, AllowMultiple = false)]
public sealed class GenerateUnitOfWorkAttribute(params Type[] sources) : Attribute
{
    /// <summary>
    /// The DbContext types and entity types whose entities get generic repository properties.
    /// </summary>
    public Type[] Sources { get; } = sources;

    /// <summary>
    /// Override the generated interface name. Default: <c>I{ClassName}Repositories</c>. Has no effect on an interface,
    /// which receives the properties itself.
    /// </summary>
    public string? RepositoriesInterfaceName { get; set; }

    /// <summary>
    /// Namespace prefixes to include when scanning for custom repository interfaces (empty = all).
    /// Mirrors the <c>RapidRepoOptions</c> include filters in RapidRepo.Extensions.DependencyInjection.
    /// </summary>
    public string[] IncludeNamespaces { get; set; } = [];

    /// <summary>Namespace prefixes to exclude when scanning for custom repository interfaces.</summary>
    public string[] ExcludeNamespaces { get; set; } = [];
}
