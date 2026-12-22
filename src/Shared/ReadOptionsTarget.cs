using RapidRepo.Repositories;
using System.Collections.Concurrent;

namespace RapidRepo.Internal;

/// <summary>
/// Finds the entity type a <see cref="ReadOptions"/> instance is typed for, if any.
/// </summary>
/// <remarks>Linked into every provider package; there is no InternalsVisibleTo between packages.</remarks>
internal static class ReadOptionsTarget
{
    private static readonly ConcurrentDictionary<Type, Type?> Targets = new();

    /// <summary>
    /// Whether <paramref name="options"/> derive from <see cref="ReadOptions{TEntity}"/> for an entity type other
    /// than <paramref name="entityType"/>. Such options carry nothing a read of <paramref name="entityType"/> uses
    /// but <see cref="ReadOptions.IncludeDeleted"/>.
    /// </summary>
    /// <param name="options">The read options.</param>
    /// <param name="entityType">The entity type being read.</param>
    /// <returns><see langword="true"/> when the options are typed for another entity.</returns>
    public static bool IsForOtherEntity(ReadOptions options, Type entityType) =>
        Targets.GetOrAdd(options.GetType(), FindTarget) is { } target && target != entityType;

    private static Type? FindTarget(Type optionsType)
    {
        for (var type = optionsType; type is not null; type = type.BaseType)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ReadOptions<>))
                return type.GetGenericArguments()[0];
        }

        return null;
    }
}
