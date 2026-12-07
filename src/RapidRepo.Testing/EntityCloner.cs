using RapidRepo.Testing.Internal;
using System.Reflection;

namespace RapidRepo.Testing;

/// <summary>
/// The default <see cref="IEntityCloner"/>: copies an entity's fields, so get-only properties and private state are
/// copied too.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Values (numbers, strings, dates, enums, structs and immutable framework types) are copied as they are.</item>
/// <item>
/// Owned members (other classes that are not entities, such as an <c>Address</c>) are copied deeply, so changing them
/// is detected and never reaches stored state.
/// </item>
/// <item>Collections of values (arrays, <c>List&lt;string&gt;</c>) are copied into a new collection.</item>
/// <item>
/// Navigations are left out: a reference to another entity is <see langword="null"/> on the copy, and a collection of
/// entities is empty (or <see langword="null"/> when it was <see langword="null"/>, or can't be created).
/// </item>
/// </list>
/// </remarks>
public sealed class EntityCloner : IEntityCloner
{
    private static readonly Func<object, object> ShallowCopy = (Func<object, object>)Delegate.CreateDelegate(
        typeof(Func<object, object>),
        typeof(object).GetMethod(nameof(MemberwiseClone), BindingFlags.Instance | BindingFlags.NonPublic)!);

    private EntityCloner()
    {
    }

    /// <summary>Gets the shared instance.</summary>
    public static EntityCloner Default { get; } = new();

    /// <inheritdoc />
    public object Clone(object entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        return Copy(entity, new Dictionary<object, object>(ReferenceEqualityComparer.Instance));
    }

    /// <inheritdoc />
    public bool AreEqual(object original, object current)
    {
        ArgumentNullException.ThrowIfNull(original);
        ArgumentNullException.ThrowIfNull(current);
        return RowComparer.Same(original, current);
    }

    private static object Copy(object source, Dictionary<object, object> copies)
    {
        var copy = ShallowCopy(source);
        copies[source] = copy;

        foreach (var field in TypeShape.Of(source.GetType()).Fields)
        {
            var value = field.Info.GetValue(source);

            switch (field.Kind)
            {
                case FieldKind.Navigation:
                    field.Info.SetValue(copy, null);
                    break;

                case FieldKind.NavigationCollection:
                    field.Info.SetValue(copy, value is null ? null : EmptyLike(value, field));
                    break;

                case FieldKind.ValueCollection when value is not null:
                    field.Info.SetValue(copy, CopyCollection(value, field));
                    break;

                case FieldKind.Owned when value is not null:
                    field.Info.SetValue(copy, copies.TryGetValue(value, out var known) ? known : Copy(value, copies));
                    break;
            }
        }

        return copy;
    }

    private static object? EmptyLike(object collection, ShapeField field)
    {
        if (collection is Array)
            return Array.CreateInstance(field.ElementType!, 0);

        var type = collection.GetType();

        if (type.GetConstructor(Type.EmptyTypes) is not null)
            return Activator.CreateInstance(type);

        var list = typeof(List<>).MakeGenericType(field.ElementType!);
        return field.Info.FieldType.IsAssignableFrom(list) ? Activator.CreateInstance(list) : null;
    }

    private static object CopyCollection(object collection, ShapeField field)
    {
        if (collection is Array array)
            return array.Clone();

        var type = collection.GetType();
        var fromSequence = type.GetConstructor([typeof(IEnumerable<>).MakeGenericType(field.ElementType!)]);

        // A collection that can't be rebuilt from its items is shared, and compared by its items.
        return fromSequence is null ? collection : fromSequence.Invoke([collection]);
    }
}
