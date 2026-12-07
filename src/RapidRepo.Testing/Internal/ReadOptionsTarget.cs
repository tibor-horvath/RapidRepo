using RapidRepo.Repositories;
using System.Collections.Concurrent;

namespace RapidRepo.Testing.Internal;

/// <summary>The entity type a <see cref="ReadOptions"/> instance is typed for, if any.</summary>
internal static class ReadOptionsTarget
{
    private static readonly ConcurrentDictionary<Type, Type?> Targets = new();

    /// <summary>
    /// Whether <paramref name="options"/> derive from <see cref="ReadOptions{TEntity}"/> for an entity type other than
    /// <paramref name="entityType"/>. A read of <paramref name="entityType"/> uses only their
    /// <see cref="ReadOptions.IncludeDeleted"/>.
    /// </summary>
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
