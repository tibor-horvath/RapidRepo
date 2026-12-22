using RapidRepo.Internal;
using System.Collections;
using System.Runtime.CompilerServices;

namespace RapidRepo.Testing.Internal;

/// <summary>
/// Compares rows field by field, the way <see cref="EntityCloner"/> copies them: navigations are ignored, owned
/// members are compared deeply and value collections element by element, each element by its own kind.
/// </summary>
internal static class RowComparer
{
    /// <summary>Whether <paramref name="current"/> holds the same row values as <paramref name="original"/>.</summary>
    public static bool Same(object original, object current) => Same(original, current, new HashSet<(object, object)>(PairComparer.Instance));

    /// <summary>
    /// Copies onto <paramref name="target"/> every field in which <paramref name="current"/> differs from
    /// <paramref name="original"/>: an update that writes only the changed columns, as a change-tracking provider
    /// does. The three are copies of the same type, owned by the caller.
    /// </summary>
    public static void CopyChanges(object original, object current, object target)
    {
        foreach (var field in TypeShape.Of(current.GetType()).Fields)
        {
            if (field.Kind is FieldKind.Navigation or FieldKind.NavigationCollection)
                continue;

            var after = field.Info.GetValue(current);

            if (!SameValue(field.Info.GetValue(original), after, field.Kind, field.ElementType, new HashSet<(object, object)>(PairComparer.Instance)))
                field.Info.SetValue(target, after);
        }
    }

    private static bool Same(object original, object current, HashSet<(object, object)> compared)
    {
        if (ReferenceEquals(original, current))
            return true;

        if (original.GetType() != current.GetType())
            return false;

        // A cycle through owned members: this pair is already being compared further up.
        if (!compared.Add((original, current)))
            return true;

        foreach (var field in TypeShape.Of(original.GetType()).Fields)
        {
            if (!SameValue(field.Info.GetValue(original), field.Info.GetValue(current), field.Kind, field.ElementType, compared))
                return false;
        }

        return true;
    }

    private static bool SameValue(object? before, object? after, FieldKind kind, Type? elementType, HashSet<(object, object)> compared) => kind switch
    {
        FieldKind.Navigation or FieldKind.NavigationCollection => true,
        _ when before is null || after is null => before == after,
        FieldKind.ValueCollection => SameElements((IEnumerable)before, (IEnumerable)after, elementType!, compared),
        FieldKind.Owned => Same(before, after, compared),
        _ => Equals(before, after),
    };

    private static bool SameElements(IEnumerable before, IEnumerable after, Type elementType, HashSet<(object, object)> compared)
    {
        var kind = TypeShape.KindOf(elementType);
        var nested = kind == FieldKind.ValueCollection ? EntityTypes.ElementType(elementType) : null;
        var left = before.GetEnumerator();
        var right = after.GetEnumerator();

        while (true)
        {
            var hasLeft = left.MoveNext();
            if (hasLeft != right.MoveNext())
                return false;

            if (!hasLeft)
                return true;

            if (!SameValue(left.Current, right.Current, kind, nested, compared))
                return false;
        }
    }

    /// <summary>Compares pairs of objects by reference.</summary>
    private sealed class PairComparer : IEqualityComparer<(object, object)>
    {
        public static readonly PairComparer Instance = new();

        public bool Equals((object, object) x, (object, object) y) =>
            ReferenceEquals(x.Item1, y.Item1) && ReferenceEquals(x.Item2, y.Item2);

        public int GetHashCode((object, object) pair) =>
            HashCode.Combine(RuntimeHelpers.GetHashCode(pair.Item1), RuntimeHelpers.GetHashCode(pair.Item2));
    }
}
