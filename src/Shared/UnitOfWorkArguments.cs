using RapidRepo.Auditing;
using RapidRepo.UnitOfWork;

namespace RapidRepo.Internal;

/// <summary>
/// Turns the arguments of the unit-of-work constructors that take each dependency on its own into a
/// <see cref="UnitOfWorkDependencies{TUserKey}"/>, so every provider gives them the same meaning.
/// </summary>
/// <remarks>Linked into every package that has such a constructor; there is no InternalsVisibleTo between packages.</remarks>
internal static class UnitOfWorkArguments
{
    /// <summary>
    /// Builds the dependencies those constructors stand for: the clock passed, never the registered one, and the
    /// current-user provider passed, otherwise the one registered in <paramref name="services"/>.
    /// </summary>
    /// <typeparam name="TUserKey">The type of the user key recorded in audit fields.</typeparam>
    /// <param name="defaultUserKey">The user recorded in audit fields when a commit names none.</param>
    /// <param name="services">
    /// Where custom repositories, the current-user provider, its options and tenant providers are resolved from,
    /// if anywhere.
    /// </param>
    /// <param name="timeProvider">The clock, or <see langword="null"/> for <see cref="TimeProvider.System"/>.</param>
    /// <param name="currentUserProvider">The current-user provider, or <see langword="null"/> to resolve one from <paramref name="services"/>.</param>
    /// <returns>The dependencies.</returns>
    public static UnitOfWorkDependencies<TUserKey> ToDependencies<TUserKey>(
        TUserKey defaultUserKey,
        IServiceProvider? services,
        TimeProvider? timeProvider,
        ICurrentUserProvider<TUserKey>? currentUserProvider)
        where TUserKey : struct
    {
        var dependencies = services is null ? new UnitOfWorkDependencies<TUserKey>() : new UnitOfWorkDependencies<TUserKey>(services);
        dependencies = dependencies with { DefaultUserKey = defaultUserKey, TimeProvider = timeProvider ?? TimeProvider.System };

        return currentUserProvider is null ? dependencies : dependencies with { CurrentUserProvider = currentUserProvider };
    }
}
