using RapidRepo.Attributes;
using RapidRepo.Entities.Interfaces;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Linq.Expressions;
using System.Reflection;

namespace RapidRepo.Tenancy;

/// <summary>
/// Facts about tenant entities, resolved once per type and shared by every provider.
/// </summary>
/// <remarks>
/// A tenant entity has one property marked with <see cref="TenantKeyAttribute"/>, on the class itself or on an
/// interface it implements; the property's type is the tenant key type. <see cref="ITenantEntity{TTenantKey}"/> is
/// such an interface, with <c>TenantId</c> as the key.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Advanced)]
public static class TenantTraits
{
    /// <summary>
    /// The name of the <see cref="ITenantEntity{TTenantKey}.TenantId"/> property.
    /// </summary>
    [Obsolete("An entity can name its tenant key with [TenantKey]. Use GetTenantKeyPropertyName(entityType) instead.")]
    public const string TenantIdPropertyName = DefaultKeyName;

    private const string DefaultKeyName = nameof(ITenantEntity<int>.TenantId);

    private const string KeyAttribute = "[TenantKey]";

    private static readonly ConcurrentDictionary<Type, Accessor?> Accessors = new();

    /// <summary>
    /// Gets the tenant key type of <paramref name="entityType"/>: the type of its <see cref="TenantKeyAttribute"/>
    /// property, such as the <c>TTenantKey</c> of an <see cref="ITenantEntity{TTenantKey}"/>.
    /// </summary>
    /// <param name="entityType">The entity type.</param>
    /// <returns>The tenant key type, or <see langword="null"/> when the type is not a tenant entity.</returns>
    /// <exception cref="InvalidOperationException">
    /// The type has more than one tenant key, or one that is implemented explicitly, can't be read and written, or is
    /// a nullable value type.
    /// </exception>
    public static Type? GetTenantKeyType(Type entityType) => GetAccessor(entityType)?.KeyType;

    /// <summary>
    /// Gets the name of the tenant key property of <paramref name="entityType"/>, such as <c>TenantId</c> or
    /// <c>HouseholdId</c>.
    /// </summary>
    /// <param name="entityType">The entity type.</param>
    /// <returns>The property name, or <see langword="null"/> when the type is not a tenant entity.</returns>
    /// <exception cref="InvalidOperationException">The type's tenant key is invalid; see <see cref="GetTenantKeyType"/>.</exception>
    public static string? GetTenantKeyPropertyName(Type entityType) => GetAccessor(entityType)?.PropertyName;

    /// <summary>
    /// Gets a value indicating whether <paramref name="entityType"/> is a tenant entity: it has a property marked with
    /// <see cref="TenantKeyAttribute"/>, on the class or on an interface such as <see cref="ITenantEntity{TTenantKey}"/>.
    /// </summary>
    /// <param name="entityType">The entity type.</param>
    /// <returns><see langword="true"/> for a tenant entity.</returns>
    public static bool IsTenantEntity(Type entityType) => GetTenantKeyType(entityType) is not null;

    /// <summary>
    /// Reads the tenant key of a tenant entity, boxed.
    /// </summary>
    /// <param name="entity">The entity.</param>
    /// <returns>The tenant id.</returns>
    /// <exception cref="ArgumentException"><paramref name="entity"/> is not a tenant entity.</exception>
    public static object? GetTenantId(object entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        return RequireAccessor(entity.GetType(), nameof(entity)).Get(entity);
    }

    /// <summary>
    /// Sets the tenant key of a tenant entity.
    /// </summary>
    /// <param name="entity">The entity.</param>
    /// <param name="tenantId">The tenant id, of the entity's tenant key type.</param>
    /// <exception cref="ArgumentException"><paramref name="entity"/> is not a tenant entity.</exception>
    public static void SetTenantId(object entity, object tenantId)
    {
        ArgumentNullException.ThrowIfNull(entity);
        RequireAccessor(entity.GetType(), nameof(entity)).Set(entity, tenantId);
    }

    private static Accessor RequireAccessor(Type entityType, string paramName) =>
        GetAccessor(entityType)
        ?? throw new ArgumentException(
            $"'{entityType.Name}' is not a tenant entity: it has no property marked with {KeyAttribute}, on the class " +
            $"or on an interface such as {nameof(ITenantEntity<int>)}<TTenantKey>.",
            paramName);

    private static Accessor? GetAccessor(Type entityType)
    {
        ArgumentNullException.ThrowIfNull(entityType);
        return Accessors.GetOrAdd(entityType, BuildAccessor);
    }

    private static Accessor? BuildAccessor(Type entityType) =>
        FindKeyProperty(entityType) is { } property ? Accessor.For(property) : null;

    /// <summary>
    /// Finds the tenant key: the one property marked with <see cref="TenantKeyAttribute"/>, on the class or on an
    /// interface it implements, such as <see cref="ITenantEntity{TTenantKey}"/>.
    /// </summary>
    /// <returns>The key property, or <see langword="null"/> when the type is not a tenant entity.</returns>
    /// <exception cref="InvalidOperationException">The type has more than one key, or one that doesn't fit.</exception>
    private static PropertyInfo? FindKeyProperty(Type entityType)
    {
        EnsureKeyInterfacesNotRepeated(entityType);

        var keys = MarkedOnClass(entityType)
            .Concat(MarkedOnInterfaces(entityType))
            .GroupBy(p => (p.Module, p.MetadataToken))
            .Select(g => g.First())
            .ToList();

        if (keys.Count == 0)
            return null;

        if (keys.Count > 1)
        {
            throw new InvalidOperationException(
                $"'{entityType.Name}' has more than one tenant key ({string.Join(", ", keys.Select(p => p.Name))}). An " +
                $"entity has one tenant key: mark one property with {KeyAttribute}, on the class or on an interface it " +
                $"implements, such as {nameof(ITenantEntity<int>)}<TTenantKey>.");
        }

        var property = keys[0];

        if (Nullable.GetUnderlyingType(property.PropertyType) is { } underlying)
        {
            throw new InvalidOperationException(
                $"The tenant key '{entityType.Name}.{property.Name}' is a nullable {underlying.Name}. Make it a " +
                $"{underlying.Name}: an unset key is its default value, which the unit of work stamps with the current " +
                "tenant.");
        }

        if (property.GetMethod is not { IsPublic: true } || property.SetMethod is not { IsPublic: true })
        {
            throw new InvalidOperationException(
                $"The tenant key '{entityType.Name}.{property.Name}' needs a public getter and setter: the unit of " +
                "work stamps the current tenant on insert.");
        }

        return property;
    }

    /// <summary>
    /// Rejects a generic key interface implemented more than once with keys of different types, such as
    /// <c>ITenantEntity&lt;Guid&gt;</c> and <c>ITenantEntity&lt;int&gt;</c>: an entity has one tenant key type. Closed
    /// forms whose keys have the same type, such as <c>IOwned&lt;int&gt;</c> and <c>IOwned&lt;string&gt;</c> with one
    /// <c>Guid HouseholdId</c>, share one key and are accepted.
    /// </summary>
    private static void EnsureKeyInterfacesNotRepeated(Type entityType)
    {
        var repeated = entityType
            .GetInterfaces()
            .Where(i => i.IsGenericType && MarkedKeys(i).Any())
            .GroupBy(i => i.GetGenericTypeDefinition())
            .FirstOrDefault(g => g.SelectMany(i => MarkedKeys(i).Select(k => (k.Name, k.PropertyType))).Distinct().Count() > 1);

        if (repeated is null)
            return;

        var name = repeated.Key.Name.Substring(0, repeated.Key.Name.IndexOf('`'));

        throw new InvalidOperationException(
            $"'{entityType.Name}' implements {name}<TTenantKey> more than once " +
            $"({string.Join(", ", repeated.Select(i => i.GenericTypeArguments[0].Name))}). An entity belongs to one " +
            "tenant, so it must have one tenant key type.");
    }

    private static IEnumerable<PropertyInfo> MarkedKeys(Type contract) =>
        contract.GetProperties().Where(p => p.IsDefined(typeof(TenantKeyAttribute), inherit: false));

    private static IEnumerable<PropertyInfo> MarkedOnClass(Type entityType) =>
        entityType
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.IsDefined(typeof(TenantKeyAttribute), inherit: true));

    /// <summary>
    /// The class properties that implement a <see cref="TenantKeyAttribute"/> property of an interface the type
    /// implements.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The key is implemented explicitly, which a provider such as EF Core can't map.
    /// </exception>
    private static IEnumerable<PropertyInfo> MarkedOnInterfaces(Type entityType)
    {
        if (entityType.IsInterface || entityType.ContainsGenericParameters)
            yield break;

        foreach (var contract in entityType.GetInterfaces())
        {
            var marked = MarkedKeys(contract).ToList();
            if (marked.Count == 0)
                continue;

            var map = entityType.GetInterfaceMap(contract);

            foreach (var key in marked)
                yield return ImplementingProperty(entityType, contract, map, key);
        }
    }

    /// <summary>
    /// The public class property that implements the interface key <paramref name="key"/>, which a provider maps to a
    /// column.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The interface key has no getter, or the class doesn't implement it with a public property: it implements it
    /// explicitly, or relies on the interface's default implementation.
    /// </exception>
    private static PropertyInfo ImplementingProperty(Type entityType, Type contract, InterfaceMapping map, PropertyInfo key)
    {
        if (key.GetMethod is null)
        {
            throw new InvalidOperationException(
                $"The tenant key '{contract.Name}.{key.Name}' has no getter. A tenant key needs a public getter and " +
                "setter: the unit of work reads it to check the tenant, and stamps it on insert.");
        }

        var getter = map.TargetMethods[Array.IndexOf(map.InterfaceMethods, key.GetMethod)];

        if (getter.DeclaringType == contract)
        {
            throw new InvalidOperationException(
                $"'{entityType.Name}' doesn't declare the tenant key '{contract.Name}.{key.Name}': it uses the " +
                $"interface's default implementation. Declare a public property named {key.Name} on the entity, so the " +
                "provider can map its column.");
        }

        return entityType
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(p => p.GetMethod == getter)
            ?? throw new InvalidOperationException(
                $"'{entityType.Name}' implements the tenant key '{contract.Name}.{key.Name}' explicitly. " +
                $"Implement it with a public property named {key.Name}, so the provider can map its column.");
    }

    private sealed record Accessor(Type KeyType, string PropertyName, Func<object, object?> Get, Action<object, object> Set)
    {
        /// <summary>Compiles the accessors of <paramref name="property"/>, read and written on any instance of its type.</summary>
        public static Accessor For(PropertyInfo property)
        {
            var entity = Expression.Parameter(typeof(object), "entity");
            var value = Expression.Parameter(typeof(object), "value");
            var typed = Expression.Convert(entity, property.DeclaringType!);

            var get = Expression.Lambda<Func<object, object?>>(
                Expression.Convert(Expression.Property(typed, property), typeof(object)), entity).Compile();

            var set = Expression.Lambda<Action<object, object>>(
                Expression.Assign(Expression.Property(typed, property), Expression.Convert(value, property.PropertyType)),
                entity,
                value).Compile();

            return new Accessor(property.PropertyType, property.Name, get, set);
        }
    }
}
