using RapidRepo.Entities;
using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;

namespace RapidRepo.Testing.Internal;

/// <summary>How <see cref="EntityCloner"/> treats a field.</summary>
internal enum FieldKind
{
    /// <summary>Copied and compared as it is.</summary>
    Value,

    /// <summary>A reference to another entity: not stored.</summary>
    Navigation,

    /// <summary>A collection of entities: not stored.</summary>
    NavigationCollection,

    /// <summary>A collection of values: copied into a new collection.</summary>
    ValueCollection,

    /// <summary>An object owned by the entity: copied deeply.</summary>
    Owned,
}

/// <summary>A field of an entity or owned type, classified once.</summary>
internal sealed record ShapeField(FieldInfo Info, FieldKind Kind, Type? ElementType);

/// <summary>The instance fields of a type, across its hierarchy, classified for copying. Cached per type.</summary>
internal sealed class TypeShape
{
    private static readonly ConcurrentDictionary<Type, TypeShape> Shapes = new();

    private TypeShape(Type type) => Fields = [.. FieldsOf(type).Select(Classify)];

    public IReadOnlyList<ShapeField> Fields { get; }

    public static TypeShape Of(Type type) => Shapes.GetOrAdd(type, t => new TypeShape(t));

    /// <summary>Whether <paramref name="type"/> derives from <see cref="BaseEntity{TId}"/>.</summary>
    public static bool IsEntity(Type type)
    {
        for (var current = type; current is not null && current != typeof(object); current = current.BaseType)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(BaseEntity<>))
                return true;
        }

        return false;
    }

    /// <summary>Whether <paramref name="type"/> is an entity or a collection of entities.</summary>
    public static bool IsNavigation(Type type) =>
        IsEntity(type) || (type != typeof(string) && ElementType(type) is { } element && IsEntity(element));

    private static IEnumerable<FieldInfo> FieldsOf(Type type)
    {
        for (var current = type; current is not null && current != typeof(object); current = current.BaseType)
        {
            foreach (var field in current.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                yield return field;
        }
    }

    private static ShapeField Classify(FieldInfo field)
    {
        var type = field.FieldType;

        if (type.IsValueType || IsShared(type))
            return new(field, FieldKind.Value, null);

        if (IsEntity(type))
            return new(field, FieldKind.Navigation, null);

        if (ElementType(type) is { } element)
            return new(field, IsEntity(element) ? FieldKind.NavigationCollection : FieldKind.ValueCollection, element);

        return new(field, FieldKind.Owned, null);
    }

    /// <summary>
    /// Types whose instances are shared rather than copied: strings, delegates, <see cref="object"/> and interfaces
    /// (whose runtime type is unknown), and framework classes, which are immutable or not owned by the entity.
    /// </summary>
    private static bool IsShared(Type type) =>
        type == typeof(string)
        || type == typeof(object)
        || typeof(Delegate).IsAssignableFrom(type)
        || (type.IsInterface && ElementType(type) is null)
        || (type.Assembly == typeof(object).Assembly && !typeof(IEnumerable).IsAssignableFrom(type));

    private static Type? ElementType(Type type)
    {
        if (type == typeof(string))
            return null;

        if (type.IsArray)
            return type.GetElementType();

        var enumerable = type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEnumerable<>)
            ? type
            : type.GetInterfaces().FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>));

        return enumerable?.GetGenericArguments()[0];
    }
}
