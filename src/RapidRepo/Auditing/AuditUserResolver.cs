using RapidRepo.UnitOfWork;

namespace RapidRepo.Auditing;

/// <summary>
/// Resolves a unit of work's audit user from its <see cref="UnitOfWorkDependencies{TUserKey}"/>, and builds the
/// error raised in strict mode when there is no user.
/// </summary>
/// <typeparam name="TUserKey">The type of the user key recorded in audit fields.</typeparam>
/// <param name="dependencies">Supplies the current-user provider and the strict-mode setting, each on first use.</param>
internal sealed class AuditUserResolver<TUserKey>(UnitOfWorkDependencies<TUserKey> dependencies)
    where TUserKey : struct
{
    /// <summary>Gets the current-user provider, or <see langword="null"/> when there is none.</summary>
    public ICurrentUserProvider<TUserKey>? CurrentUserProvider => dependencies.CurrentUserProvider;

    /// <summary>Gets the strict-mode setting of <see cref="CurrentUserOptions"/>.</summary>
    public bool RequireCurrentUser => dependencies.CurrentUserOptions.RequireCurrentUser;

    /// <summary>
    /// Resolves the commit's audit user: the explicit <paramref name="userId"/>, else the current-user provider,
    /// else <see langword="null"/>, which the audit stamper stamps as the default user key (or rejects in strict mode).
    /// </summary>
    public TUserKey? Resolve(TUserKey? userId) => userId ?? CurrentUserProvider?.GetCurrentUserId();

    /// <summary>The error a strict-mode commit raises when it has no user to stamp.</summary>
    public InvalidOperationException MissingUserException() => new(
        $"The commit has no audit user to stamp: no userId was passed to Commit/CommitAsync, and " +
        (CurrentUserProvider is null
            ? $"no ICurrentUserProvider<{typeof(TUserKey).Name}> is configured. "
            : $"the ICurrentUserProvider<{typeof(TUserKey).Name}> returned null. ") +
        "RequireCurrentUser is set, so the default user key is not used. Pass a userId, configure a " +
        "current-user provider, or turn RequireCurrentUser off for commits that run without a user.");
}
