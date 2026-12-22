using RapidRepo.Entities;

namespace RapidRepo.Internal;

/// <summary>
/// Recognizes entity types, classes derived from <see cref="BaseEntity{TId}"/>, and the collections of them.
/// </summary>
/// <remarks>Linked into every package that needs it; there is no InternalsVisibleTo between packages.</remarks>
internal static class EntityTypes
{
    /// <summary>
    /// Finds the closed <see cref="BaseEntity{TId}"/> that <paramref name="type"/> derives from.
    /// </summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns>The base entity type, or <see langword="null"/> when <paramref name="type"/> is not an entity.</returns>
    public static Type? FindBaseEntity(Type type)
    {
        for (var current = type; current is not null && current != typeof(object); current = current.BaseType)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(BaseEntity<>))
                return current;
        }

        return null;
    }

    /// <summary>Whether <paramref name="type"/> derives from <see cref="BaseEntity{TId}"/>.</summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns><see langword="true"/> for an entity type.</returns>
    public static bool IsEntity(Type type) => FindBaseEntity(type) is not null;

    /// <summary>The key type of an entity type.</summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns>The <c>TId</c> of its <see cref="BaseEntity{TId}"/>, or <see langword="null"/> when it is not an entity.</returns>
    public static Type? KeyTypeOf(Type type) => FindBaseEntity(type)?.GenericTypeArguments[0];

    /// <summary>Whether <paramref name="type"/> is an entity or a collection of entities.</summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns><see langword="true"/> for a navigation type.</returns>
    public static bool IsNavigation(Type type) =>
        IsEntity(type) || (ElementType(type) is { } element && IsEntity(element));

    /// <summary>
    /// The element type of an array or a generic collection type. A <see cref="string"/> is a value, not a collection
    /// of characters.
    /// </summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns>The element type, or <see langword="null"/> when <paramref name="type"/> is not a collection.</returns>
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
}
