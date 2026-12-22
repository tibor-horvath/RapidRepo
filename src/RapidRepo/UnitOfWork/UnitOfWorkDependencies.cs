using RapidRepo.Auditing;
using RapidRepo.Tenancy;
using System.Text;

namespace RapidRepo.UnitOfWork;

/// <summary>
/// Everything a unit of work needs besides its data source: the default audit user, the clock, the current-user
/// provider and its options, and the services that custom repositories and tenant providers are resolved from.
/// </summary>
/// <remarks>
/// <para>
/// <c>AddRapidRepo</c> registers it with the lifetime of the units of work, so a unit of work takes it as a
/// constructor parameter and passes it to its base:
/// <c>public partial class ShopUnitOfWork(ShopDbContext db, UnitOfWorkDependencies&lt;Guid&gt; dependencies)
/// : EfUnitOfWork&lt;Guid&gt;(db, dependencies)</c>. A new dependency becomes a new property here, so the
/// constructors of the units of work never change.
/// </para>
/// <para>
/// Without a container, create one with an object initializer, or change one with a <see langword="with"/>
/// expression, for example <c>dependencies with { DefaultUserKey = SystemUserId }</c>.
/// </para>
/// </remarks>
/// <typeparam name="TUserKey">The type of the user key recorded in audit fields.</typeparam>
public sealed record UnitOfWorkDependencies<TUserKey>
    where TUserKey : struct
{
    private Lazy<TimeProvider> _timeProvider = Known(TimeProvider.System);
    private Lazy<ICurrentUserProvider<TUserKey>?> _currentUserProvider = Known<ICurrentUserProvider<TUserKey>?>(null);
    private Lazy<CurrentUserOptions> _currentUserOptions = Known(new CurrentUserOptions());

    /// <summary>
    /// Initializes a new instance of the <see cref="UnitOfWorkDependencies{TUserKey}"/> record with no services:
    /// the system clock, no current-user provider, and no strict mode. Set the properties to change them.
    /// </summary>
    public UnitOfWorkDependencies()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="UnitOfWorkDependencies{TUserKey}"/> record from the services
    /// of a container. This is the constructor the container uses.
    /// </summary>
    /// <remarks>
    /// Each service is resolved on first use, so a unit of work can be created before the request has a user. A
    /// property set in an object initializer replaces the registered service, which is then never resolved.
    /// </remarks>
    /// <param name="services">
    /// The services that the <see cref="System.TimeProvider"/>, the <see cref="ICurrentUserProvider{TUserKey}"/>,
    /// the <see cref="Auditing.CurrentUserOptions"/>, custom repositories and the
    /// <see cref="ICurrentTenantProvider{TTenantKey}"/> of each tenant key type are resolved from. Each one is
    /// optional.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    public UnitOfWorkDependencies(IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);

        Services = services;
        _timeProvider = new(() => Resolve<TimeProvider>(services) ?? TimeProvider.System);
        _currentUserProvider = new(() => Resolve<ICurrentUserProvider<TUserKey>>(services));
        _currentUserOptions = new(() => Resolve<CurrentUserOptions>(services) ?? new CurrentUserOptions());
    }

    /// <summary>
    /// Gets the user recorded in audit fields when neither the commit nor the current-user provider names one.
    /// Default: <see langword="default"/>(<typeparamref name="TUserKey"/>).
    /// </summary>
    public TUserKey DefaultUserKey { get; init; }

    /// <summary>
    /// Gets the clock for audit timestamps. Default: the one registered in <see cref="Services"/>, otherwise
    /// <see cref="TimeProvider.System"/>.
    /// </summary>
    public TimeProvider TimeProvider
    {
        get => _timeProvider.Value;
        init => _timeProvider = Known(value ?? throw new ArgumentNullException(nameof(value)));
    }

    /// <summary>
    /// Gets the provider asked for the audit user when a commit names none, or <see langword="null"/> for none.
    /// Default: the one registered in <see cref="Services"/>, if any.
    /// </summary>
    public ICurrentUserProvider<TUserKey>? CurrentUserProvider
    {
        get => _currentUserProvider.Value;
        init => _currentUserProvider = Known(value);
    }

    /// <summary>
    /// Gets how a commit without an audit user is treated. Default: the options registered in
    /// <see cref="Services"/>, otherwise <see cref="Auditing.CurrentUserOptions.RequireCurrentUser"/> off.
    /// </summary>
    public CurrentUserOptions CurrentUserOptions
    {
        get => _currentUserOptions.Value;
        init => _currentUserOptions = Known(value ?? throw new ArgumentNullException(nameof(value)));
    }

    /// <summary>
    /// Gets the services passed to the constructor, or <see langword="null"/> for none. A unit of work resolves
    /// custom repositories from them, and by default the <see cref="ICurrentTenantProvider{TTenantKey}"/> of each
    /// tenant key type, which is known only when a commit stages a tenant entity.
    /// </summary>
    public IServiceProvider? Services { get; }

    /// <summary>
    /// Asks the <see cref="ICurrentTenantProvider{TTenantKey}"/> for <paramref name="tenantKeyType"/> registered in
    /// <see cref="Services"/>, and returns its answer as it is.
    /// </summary>
    /// <returns>The tenant, boxed, or <see langword="null"/> when no provider is registered.</returns>
    internal object? GetCurrentTenantId(Type tenantKeyType) =>
        ServiceProviderTenantSource.GetCurrentTenantId(Services, tenantKeyType);

    /// <summary>
    /// Prints the default user key only: printing the other properties would resolve them.
    /// </summary>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append(nameof(DefaultUserKey)).Append(" = ").Append(DefaultUserKey);
        return true;
    }

    private static T? Resolve<T>(IServiceProvider services) where T : class => services.GetService(typeof(T)) as T;

    private static Lazy<T> Known<T>(T value) => new(value);
}
