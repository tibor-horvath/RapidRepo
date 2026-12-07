using System.Collections;

namespace RapidRepo.Testing.Internal;

/// <summary>
/// Compares rows field by field, the way <see cref="EntityCloner"/> copies them: navigations are ignored, owned
/// members are compared deeply and value collections item by item.
/// </summary>
internal static class RowComparer
{
    /// <summary>Whether <paramref name="current"/> holds the same row values as <paramref name="original"/>.</summary>
    public static bool Same(object original, object current) =>
        Same(original, current, new HashSet<object>(ReferenceEqualityComparer.Instance));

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

            if (!SameField(field, field.Info.GetValue(original), after, new HashSet<object>(ReferenceEqualityComparer.Instance)))
                field.Info.SetValue(target, after);
        }
    }

    private static bool Same(object original, object current, HashSet<object> compared)
    {
        if (ReferenceEquals(original, current))
            return true;

        if (original.GetType() != current.GetType())
            return false;

        // A cycle through owned members: the pair is already being compared further up.
        if (!compared.Add(original))
            return true;

        foreach (var field in TypeShape.Of(original.GetType()).Fields)
        {
            if (!SameField(field, field.Info.GetValue(original), field.Info.GetValue(current), compared))
                return false;
        }

        return true;
    }

    private static bool SameField(ShapeField field, object? before, object? after, HashSet<object> compared) => field.Kind switch
    {
        FieldKind.Navigation or FieldKind.NavigationCollection => true,
        _ when before is null || after is null => before == after,
        FieldKind.ValueCollection => ((IEnumerable)before).Cast<object?>().SequenceEqual(((IEnumerable)after).Cast<object?>()),
        FieldKind.Owned => Same(before, after, compared),
        _ => Equals(before, after),
    };
}
