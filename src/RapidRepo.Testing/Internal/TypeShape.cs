using RapidRepo.Entities;
using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RapidRepo.Testing.Internal;

/// <summary>How <see cref="EntityCloner"/> treats a value of some type.</summary>
internal enum FieldKind
{
    /// <summary>Immutable, or a value without mutable references: copied and compared as it is.</summary>
    Value,

    /// <summary>A reference to another entity: not stored.</summary>
    Navigation,

    /// <summary>A collection of entities: not stored.</summary>
    NavigationCollection,

    /// <summary>A collection of values: copied into a new collection, each element by its own kind.</summary>
    ValueCollection,

    /// <summary>An object owned by the entity, or a struct holding mutable references: copied deeply.</summary>
    Owned,
}

/// <summary>A field of an entity or owned type, classified once.</summary>
/// <param name="Info">The field.</param>
/// <param name="Kind">How its value is copied.</param>
/// <param name="ElementType">The element type, for a collection.</param>
internal sealed record ShapeField(FieldInfo Info, FieldKind Kind, Type? ElementType);

/// <summary>The instance fields of a type, across its hierarchy, classified for copying. Cached per type.</summary>
internal sealed class TypeShape
{
    private static readonly ConcurrentDictionary<Type, TypeShape> Shapes = new();
    private static readonly ConcurrentDictionary<Type, FieldKind> Kinds = new();
    private static readonly ConcurrentDictionary<Type, bool> MutableStructs = new();

    // Framework classes known to be immutable, so sharing an instance is safe.
    private static readonly HashSet<Type> ImmutableFrameworkTypes =
    [
        typeof(string), typeof(object), typeof(Uri), typeof(Version), typeof(CultureInfo), typeof(TimeZoneInfo),
    ];

    private TypeShape(Type type) => Fields = [.. FieldsOf(type).Select(Classify)];

    public IReadOnlyList<ShapeField> Fields { get; }

    public static TypeShape Of(Type type) => Shapes.GetOrAdd(type, t => new TypeShape(t));

    /// <summary>
    /// How a value of <paramref name="type"/> is copied.
    /// </summary>
    /// <exception cref="NotSupportedException">The type is a mutable framework type the cloner can't copy safely.</exception>
    public static FieldKind KindOf(Type type) => Kinds.TryGetValue(type, out var kind) ? kind : Kinds[type] = Classify(type);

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

    /// <summary>The element type of a generic collection type, or <see langword="null"/> when it is not one.</summary>
    public static Type? ElementType(Type type)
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
        try
        {
            var kind = KindOf(field.FieldType);
            return new(field, kind, kind is FieldKind.ValueCollection or FieldKind.NavigationCollection ? ElementType(field.FieldType) : null);
        }
        catch (NotSupportedException exception)
        {
            throw new NotSupportedException(
                $"The field '{field.Name}' of {field.DeclaringType?.Name}: {exception.Message}", exception);
        }
    }

    private static FieldKind Classify(Type type)
    {
        if (type.IsValueType)
            return HasMutableReferences(type) ? FieldKind.Owned : FieldKind.Value;

        if (IsImmutableReference(type))
            return FieldKind.Value;

        if (IsEntity(type))
            return FieldKind.Navigation;

        if (ElementType(type) is { } element)
        {
            if (IsEntity(element))
                return FieldKind.NavigationCollection;

            KindOf(element);
            return FieldKind.ValueCollection;
        }

        // A framework class the cloner knows nothing about may be mutable in ways a field copy gets wrong.
        if (type.Assembly == typeof(object).Assembly)
        {
            throw new NotSupportedException(
                $"EntityCloner can't copy a {type.Name} safely. Set InMemoryStoreOptions.Cloner to an IEntityCloner " +
                "that can.");
        }

        return FieldKind.Owned;
    }

    /// <summary>
    /// Types whose instances are shared rather than copied: strings, delegates, reflection objects, known immutable
    /// framework classes, and <see cref="object"/> and non-collection interfaces, whose runtime type is unknown.
    /// </summary>
    private static bool IsImmutableReference(Type type) =>
        ImmutableFrameworkTypes.Contains(type)
        || typeof(Delegate).IsAssignableFrom(type)
        || typeof(MemberInfo).IsAssignableFrom(type)
        || (type.IsInterface && ElementType(type) is null);

    /// <summary>
    /// Whether a struct holds a reference that copying the struct would share, such as a list. A <c>readonly</c>
    /// struct is an immutable value by design and is copied as it is, except a key-value pair, which holds whatever
    /// its key and value are.
    /// </summary>
    private static bool HasMutableReferences(Type type) => MutableStructs.GetOrAdd(type, t =>
    {
        if (t.IsPrimitive || t.IsEnum || t.IsPointer)
            return false;

        if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(KeyValuePair<,>))
            return t.GetGenericArguments().Any(argument => KindOf(argument) != FieldKind.Value);

        if (t.IsDefined(typeof(IsReadOnlyAttribute), inherit: false))
            return false;

        return FieldsOf(t).Any(field => field.FieldType != t && KindOf(field.FieldType) != FieldKind.Value);
    });
}
