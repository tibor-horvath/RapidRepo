using RapidRepo.Entities.Interfaces;
using RapidRepo.Tenancy;
using System.Collections.Concurrent;

namespace RapidRepo.Entities;

/// <summary>
/// The properties of an entity type that RapidRepo writes itself: the audit columns, the soft-delete marks, the
/// version and the tenant key. Only the ones the type actually has through its interfaces count, so an entity's own
/// property that happens to be called <c>Version</c> is not one.
/// </summary>
internal static class ManagedProperties
{
    private static readonly ConcurrentDictionary<Type, IReadOnlySet<string>> Cache = new();

    /// <summary>Gets whether <paramref name="propertyName"/> is managed by RapidRepo on <paramref name="entityType"/>.</summary>
    public static bool Contains(Type entityType, string propertyName) =>
        Cache.GetOrAdd(entityType, Build).Contains(propertyName);

    private static IReadOnlySet<string> Build(Type entityType)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);

        if (typeof(IAuditableEntity).IsAssignableFrom(entityType))
        {
            names.Add(nameof(IAuditableEntity.CreatedAt));
            names.Add(nameof(IAuditableEntity.ModifiedAt));
        }

        if (Implements(entityType, typeof(IAuditableEntity<>)))
        {
            names.Add(nameof(IAuditableEntity<int>.CreatedBy));
            names.Add(nameof(IAuditableEntity<int>.ModifiedBy));
        }

        if (typeof(IDeletableEntity).IsAssignableFrom(entityType))
            names.Add(nameof(IDeletableEntity.DeletedAt));

        if (Implements(entityType, typeof(IDeletableEntity<>)))
            names.Add(nameof(IDeletableEntity<int>.DeletedBy));

        if (typeof(IVersionedEntity).IsAssignableFrom(entityType))
            names.Add(nameof(IVersionedEntity.Version));

        if (TenantTraits.GetTenantKeyPropertyName(entityType) is { } tenantKey)
            names.Add(tenantKey);

        return names;
    }

    private static bool Implements(Type entityType, Type genericInterface) =>
        entityType.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == genericInterface);
}
