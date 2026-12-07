using RapidRepo.Entities;
using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RapidRepo.Testing.Internal;

/// <summary>Reads and writes the <c>Id</c> of any entity without knowing its key type. Cached per entity type.</summary>
internal static class EntityKeys
{
    private static readonly ConcurrentDictionary<Type, Accessor> Accessors = new();

    /// <summary>The key type of <paramref name="entityType"/>.</summary>
    public static Type KeyType(Type entityType) => Of(entityType).KeyType;

    /// <summary>The key of <paramref name="entity"/>, boxed.</summary>
    public static object? Get(object entity) => Of(entity.GetType()).Property.GetValue(entity);

    /// <summary>Sets the key of <paramref name="entity"/>.</summary>
    public static void Set(object entity, object key) => Of(entity.GetType()).Property.SetValue(entity, key);

    /// <summary>Sets the key of <paramref name="entity"/> back to unset: the default of its key type.</summary>
    public static void Reset(object entity)
    {
        var accessor = Of(entity.GetType());
        accessor.Property.SetValue(entity, accessor.KeyType.IsValueType ? RuntimeHelpers.GetUninitializedObject(accessor.KeyType) : null);
    }

    /// <summary>
    /// Whether <paramref name="key"/> is unset: <see langword="null"/> or the default of a value type, which the store
    /// replaces with a generated key.
    /// </summary>
    public static bool IsUnset(object? key) =>
        key is null || (key.GetType().IsValueType && key.Equals(RuntimeHelpers.GetUninitializedObject(key.GetType())));

    private static Accessor Of(Type entityType) => Accessors.GetOrAdd(entityType, Build);

    private static Accessor Build(Type entityType)
    {
        for (var type = entityType; type is not null; type = type.BaseType)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(BaseEntity<>))
                return new Accessor(type.GetGenericArguments()[0], type.GetProperty(nameof(BaseEntity<int>.Id))!);
        }

        throw new ArgumentException(
            $"'{entityType.Name}' is not an entity: it doesn't derive from {nameof(BaseEntity<int>)}<TKey>.",
            nameof(entityType));
    }

    private sealed record Accessor(Type KeyType, PropertyInfo Property);
}

/// <summary>The identity of a row: its table (the entity type) and its key.</summary>
internal readonly record struct RowKey(Type Table, object Key);
