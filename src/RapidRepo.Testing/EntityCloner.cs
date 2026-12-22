using RapidRepo.Internal;
using RapidRepo.Testing.Internal;
using System.Collections;
using System.Reflection;

namespace RapidRepo.Testing;

/// <summary>
/// The default <see cref="IEntityCloner"/>: copies an entity's fields, so get-only properties and private state are
/// copied too.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>
/// Values (numbers, strings, dates, enums, structs without mutable references, and immutable framework types) are
/// copied as they are.
/// </item>
/// <item>
/// Owned members (other classes that are not entities, such as an <c>Address</c>, and structs holding mutable
/// references) are copied deeply, so changing them is detected and never reaches stored state.
/// </item>
/// <item>
/// Collections of values (arrays, <c>List&lt;string&gt;</c>, <c>List&lt;Address&gt;</c>) are copied into a new
/// collection of the same type, each element by these rules, keeping the collection's comparer. Immutable collections
/// of values are shared.
/// </item>
/// <item>
/// Navigations are left out: a reference to another entity is <see langword="null"/> on the copy, and a collection of
/// entities is empty (or <see langword="null"/> when it was <see langword="null"/>, or can't be created).
/// </item>
/// </list>
/// A member it can't copy safely, such as a mutable framework type, or a collection it can't rebuild, throws
/// <see cref="NotSupportedException"/>; set <see cref="InMemoryStoreOptions.Cloner"/> to an <see cref="IEntityCloner"/>
/// that can.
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
    /// <exception cref="NotSupportedException">The entity has a member that can't be copied safely.</exception>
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

                case FieldKind.ValueCollection or FieldKind.Owned when value is not null:
                    field.Info.SetValue(copy, CopyValue(value, field.Info.FieldType, field.Kind, copies));
                    break;
            }
        }

        return copy;
    }

    private static object? CopyValue(object? value, Type declaredType, FieldKind kind, Dictionary<object, object> copies) =>
        value is null
            ? null
            : kind switch
            {
                FieldKind.Owned => copies.TryGetValue(value, out var known) ? known : Copy(value, copies),
                FieldKind.ValueCollection => CopyCollection(value, declaredType, copies),
                FieldKind.Navigation or FieldKind.NavigationCollection => null,
                _ => value,
            };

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

    /// <summary>
    /// A new collection of the same type with a copy of each element, built the first way the type allows: with its
    /// comparer, from a sequence, by adding to an empty one, or from a list.
    /// </summary>
    private static object CopyCollection(object collection, Type declaredType, Dictionary<object, object> copies)
    {
        var type = collection.GetType();
        var elementType = EntityTypes.ElementType(type) ?? EntityTypes.ElementType(declaredType)!;
        var elementKind = TypeShape.KindOf(elementType);

        if (elementKind == FieldKind.Value && IsImmutableCollection(type))
            return collection;

        if (collection is Array array)
        {
            if (array.Rank != 1)
                throw CantCopy(type);

            var copy = Array.CreateInstance(elementType, array.Length);
            for (var i = 0; i < array.Length; i++)
                copy.SetValue(CopyValue(array.GetValue(i), elementType, elementKind, copies), i);

            return copy;
        }

        var items = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(elementType))!;
        foreach (var item in (IEnumerable)collection)
            items.Add(CopyValue(item, elementType, elementKind, copies));

        var sequence = typeof(IEnumerable<>).MakeGenericType(elementType);
        var addable = typeof(ICollection<>).MakeGenericType(elementType);

        if (type.GetProperty("Comparer", BindingFlags.Instance | BindingFlags.Public)?.GetValue(collection) is { } comparer)
        {
            if (Constructor(type, sequence, comparer) is { } withComparer)
                return withComparer.Invoke([items, comparer]);

            if (addable.IsAssignableFrom(type) && Constructor(type, comparer) is { } emptyWithComparer)
                return Fill(emptyWithComparer.Invoke([comparer]), items, addable);
        }

        if (type.GetConstructor([sequence]) is { } fromSequence)
            return fromSequence.Invoke([items]);

        if (addable.IsAssignableFrom(type) && type.GetConstructor(Type.EmptyTypes) is { } empty)
            return Fill(empty.Invoke([]), items, addable);

        if (type.GetConstructor([typeof(IList<>).MakeGenericType(elementType)]) is { } fromList)
            return fromList.Invoke([items]);

        if (declaredType.IsInstanceOfType(items))
            return items;

        throw CantCopy(type);
    }

    private static ConstructorInfo? Constructor(Type type, params object[] argumentsOrTypes)
    {
        var argumentTypes = argumentsOrTypes.Select(a => a as Type ?? a.GetType()).ToArray();

        return type.GetConstructors().FirstOrDefault(c =>
            c.GetParameters() is var parameters
            && parameters.Length == argumentTypes.Length
            && parameters.Zip(argumentTypes).All(p => p.First.ParameterType.IsAssignableFrom(p.Second)));
    }

    private static object Fill(object collection, IList items, Type addable)
    {
        var add = addable.GetMethod(nameof(ICollection<object>.Add))!;
        foreach (var item in items)
            add.Invoke(collection, [item]);

        return collection;
    }

    private static bool IsImmutableCollection(Type type) =>
        type.Namespace is "System.Collections.Immutable" or "System.Collections.Frozen";

    private static NotSupportedException CantCopy(Type type) => new(
        $"EntityCloner can't copy a {type.Name}: it has no constructor that rebuilds it from its items. Set " +
        "InMemoryStoreOptions.Cloner to an IEntityCloner that can.");
}
