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
/// A tenant entity implements <see cref="ITenantEntity{TTenantKey}"/>, whose tenant key is <c>TenantId</c>, or marks
/// one property with <see cref="TenantKeyAttribute"/>, whose type is then the tenant key type.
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
    /// Gets the tenant key type of <paramref name="entityType"/>: the <c>TTenantKey</c> of the
    /// <see cref="ITenantEntity{TTenantKey}"/> it implements, or the type of its <see cref="TenantKeyAttribute"/>
    /// property.
    /// </summary>
    /// <param name="entityType">The entity type.</param>
    /// <returns>The tenant key type, or <see langword="null"/> when the type is not a tenant entity.</returns>
    /// <exception cref="InvalidOperationException">
    /// The type implements <see cref="ITenantEntity{TTenantKey}"/> more than once, has more than one tenant key, or
    /// has one that can't be read and written or is a nullable value type.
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
    /// Gets a value indicating whether <paramref name="entityType"/> is a tenant entity: it implements
    /// <see cref="ITenantEntity{TTenantKey}"/>, or marks a property with <see cref="TenantKeyAttribute"/>.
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
            $"'{entityType.Name}' is not a tenant entity: it neither implements " +
            $"{nameof(ITenantEntity<int>)}<TTenantKey> nor marks a property with {KeyAttribute}.",
            paramName);

    private static Accessor? GetAccessor(Type entityType)
    {
        ArgumentNullException.ThrowIfNull(entityType);
        return Accessors.GetOrAdd(entityType, BuildAccessor);
    }

    private static Accessor? BuildAccessor(Type entityType) =>
        FindKeyProperty(entityType) is { } property ? Accessor.For(property) : null;

    /// <summary>
    /// Finds the tenant key: <c>TenantId</c> through <see cref="ITenantEntity{TTenantKey}"/>, otherwise the one
    /// readable and writable property marked with <see cref="TenantKeyAttribute"/>.
    /// </summary>
    /// <returns>The key property, or <see langword="null"/> when the type is not a tenant entity.</returns>
    /// <exception cref="InvalidOperationException">The type has more than one key, or one that doesn't fit.</exception>
    private static PropertyInfo? FindKeyProperty(Type entityType)
    {
        var tenantEntities = entityType
            .GetInterfaces()
            .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ITenantEntity<>))
            .ToList();

        if (tenantEntities.Count > 1)
        {
            throw new InvalidOperationException(
                $"'{entityType.Name}' implements {nameof(ITenantEntity<int>)}<TTenantKey> more than once " +
                $"({string.Join(", ", tenantEntities.Select(i => i.GenericTypeArguments[0].Name))}). An entity belongs to " +
                "one tenant, so it must have one tenant key type.");
        }

        var marked = entityType
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.IsDefined(typeof(TenantKeyAttribute), inherit: true))
            .ToList();

        if (tenantEntities.Count == 1)
        {
            if (marked.FirstOrDefault(p => p.Name != DefaultKeyName) is { } other)
            {
                throw new InvalidOperationException(
                    $"'{entityType.Name}' implements {nameof(ITenantEntity<int>)}<TTenantKey>, whose tenant key is " +
                    $"{DefaultKeyName}, and also marks '{other.Name}' with {KeyAttribute}. An entity has one tenant key: " +
                    $"remove {nameof(ITenantEntity<int>)}<TTenantKey> to keep the name '{other.Name}'.");
            }

            return tenantEntities[0].GetProperty(DefaultKeyName)!;
        }

        if (marked.Count == 0)
            return null;

        if (marked.Count > 1)
        {
            throw new InvalidOperationException(
                $"'{entityType.Name}' marks more than one property with {KeyAttribute} " +
                $"({string.Join(", ", marked.Select(p => p.Name))}). An entity has one tenant key.");
        }

        var property = marked[0];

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
