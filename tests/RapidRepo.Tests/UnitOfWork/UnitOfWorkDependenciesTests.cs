using AwesomeAssertions;
using RapidRepo.Auditing;
using RapidRepo.Entities;
using RapidRepo.Repositories.Interfaces;
using RapidRepo.Tenancy;
using RapidRepo.UnitOfWork;

namespace RapidRepo.Tests.UnitOfWork;

/// <summary>
/// <see cref="UnitOfWorkDependencies{TUserKey}"/>: what it defaults to, what it reads from a container and when, and
/// that <see cref="UnitOfWorkBase{TUserKey}"/> uses each of its members.
/// </summary>
public class UnitOfWorkDependenciesTests
{
    private static readonly Guid DefaultUser = new("00000000-0000-0000-0000-0000000000d0");
    private static readonly Guid Ambient = new("00000000-0000-0000-0000-0000000000a1");
    private static readonly DateTime Now = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void WithoutServices_HasNoProviders_AndTheSystemClock()
    {
        var dependencies = new UnitOfWorkDependencies<Guid>();

        dependencies.DefaultUserKey.Should().Be(Guid.Empty);
        dependencies.TimeProvider.Should().BeSameAs(TimeProvider.System);
        dependencies.CurrentUserProvider.Should().BeNull();
        dependencies.CurrentUserOptions.RequireCurrentUser.Should().BeFalse();
        dependencies.Services.Should().BeNull();
    }

    [Fact]
    public void FromServices_ReadsEachRegisteredService()
    {
        var clock = new FixedClock();
        var user = new FixedUser(Ambient);
        var options = new CurrentUserOptions { RequireCurrentUser = true };
        var services = new Services { [typeof(TimeProvider)] = clock, [typeof(ICurrentUserProvider<Guid>)] = user, [typeof(CurrentUserOptions)] = options };

        var dependencies = new UnitOfWorkDependencies<Guid>(services);

        dependencies.TimeProvider.Should().BeSameAs(clock);
        dependencies.CurrentUserProvider.Should().BeSameAs(user);
        dependencies.CurrentUserOptions.Should().BeSameAs(options);
        dependencies.Services.Should().BeSameAs(services);
    }

    [Fact]
    public void FromServices_WithNothingRegistered_FallsBackToTheDefaults()
    {
        var dependencies = new UnitOfWorkDependencies<Guid>(new Services());

        dependencies.TimeProvider.Should().BeSameAs(TimeProvider.System);
        dependencies.CurrentUserProvider.Should().BeNull();
        dependencies.CurrentUserOptions.RequireCurrentUser.Should().BeFalse();
    }

    [Fact]
    public void FromServices_ResolvesEachService_OnFirstUse_Once()
    {
        var services = new Services { [typeof(ICurrentUserProvider<Guid>)] = new FixedUser(Ambient) };

        var dependencies = new UnitOfWorkDependencies<Guid>(services);
        services.Requests.Should().BeEmpty();

        _ = dependencies.TimeProvider;
        _ = dependencies.TimeProvider;
        _ = dependencies.CurrentUserProvider;
        _ = dependencies.CurrentUserProvider;
        _ = dependencies.CurrentUserOptions;

        services.Requests.Should().BeEquivalentTo([typeof(TimeProvider), typeof(ICurrentUserProvider<Guid>), typeof(CurrentUserOptions)]);
    }

    [Fact]
    public void Initializer_ReplacesTheRegisteredServices()
    {
        var clock = new FixedClock();
        var user = new FixedUser(Ambient);
        var services = new Services { [typeof(ICurrentUserProvider<Guid>)] = new FixedUser(Guid.NewGuid()) };

        var dependencies = new UnitOfWorkDependencies<Guid>(services) { DefaultUserKey = DefaultUser, TimeProvider = clock, CurrentUserProvider = user };

        dependencies.DefaultUserKey.Should().Be(DefaultUser);
        dependencies.TimeProvider.Should().BeSameAs(clock);
        dependencies.CurrentUserProvider.Should().BeSameAs(user);
        services.Requests.Should().NotContain(typeof(ICurrentUserProvider<Guid>));
    }

    [Fact]
    public void With_KeepsTheServicesAndTheLookupsNotReplaced()
    {
        var user = new FixedUser(Ambient);
        var services = new Services { [typeof(ICurrentUserProvider<Guid>)] = user };

        var changed = new UnitOfWorkDependencies<Guid>(services) with { DefaultUserKey = DefaultUser };

        changed.DefaultUserKey.Should().Be(DefaultUser);
        changed.Services.Should().BeSameAs(services);
        changed.CurrentUserProvider.Should().BeSameAs(user);
    }

    [Fact]
    public void NullTimeProviderOrOptions_Throw()
    {
        var clock = () => new UnitOfWorkDependencies<Guid> { TimeProvider = null! };
        var options = () => new UnitOfWorkDependencies<Guid> { CurrentUserOptions = null! };
        var services = () => new UnitOfWorkDependencies<Guid>(null!);

        clock.Should().Throw<ArgumentNullException>();
        options.Should().Throw<ArgumentNullException>();
        services.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void ToString_DoesNotResolveTheCurrentUserProvider()
    {
        var services = new Services { [typeof(ICurrentUserProvider<Guid>)] = new FixedUser(Ambient) };
        var dependencies = new UnitOfWorkDependencies<Guid>(services) { DefaultUserKey = DefaultUser };

        dependencies.ToString().Should().Contain(DefaultUser.ToString());
        services.Requests.Should().NotContain(typeof(ICurrentUserProvider<Guid>));
    }

    [Fact]
    public void UnitOfWork_WithoutDependencies_Throws()
    {
        var act = () => new RecordingUnitOfWork(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void UnitOfWork_StampsWithTheDependenciesClockUserAndDefaultUser()
    {
        var entity = new AuditedByUser();
        var withProvider = new RecordingUnitOfWork(new UnitOfWorkDependencies<Guid>
        {
            DefaultUserKey = DefaultUser,
            TimeProvider = new FixedClock(),
            CurrentUserProvider = new FixedUser(Ambient),
        });

        withProvider.Stage(entity);
        withProvider.Commit();

        entity.CreatedAt.Should().Be(Now);
        entity.CreatedBy.Should().Be(Ambient);

        var other = new AuditedByUser();
        var withoutProvider = new RecordingUnitOfWork(new UnitOfWorkDependencies<Guid> { DefaultUserKey = DefaultUser });

        withoutProvider.Stage(other);
        withoutProvider.Commit();

        other.CreatedBy.Should().Be(DefaultUser);
    }

    [Fact]
    public void UnitOfWork_InStrictModeFromTheOptions_RefusesToStampTheDefaultUser()
    {
        var uow = new RecordingUnitOfWork(new UnitOfWorkDependencies<Guid>
        {
            CurrentUserOptions = new CurrentUserOptions { RequireCurrentUser = true },
        });
        uow.Stage(new AuditedByUser());

        var act = () => uow.Commit();

        act.Should().Throw<InvalidOperationException>().WithMessage("*no ICurrentUserProvider<Guid> is configured*");
    }

    [Fact]
    public void UnitOfWork_ReadsTheTenantFromTheProviderInTheServices()
    {
        var tenant = Guid.NewGuid();
        var uow = new RecordingUnitOfWork(new UnitOfWorkDependencies<Guid>(
            new Services { [typeof(ICurrentTenantProvider<Guid>)] = new FixedTenant(tenant) }));

        uow.TenantFor(typeof(Guid)).Should().Be(tenant);
    }

    [Fact]
    public void UnitOfWork_ResolvesRepositoriesFromTheServices()
    {
        var repository = new object();
        var uow = new RecordingUnitOfWork(new UnitOfWorkDependencies<Guid>(new Services { [typeof(object)] = repository }));

        uow.Resolve<object>().Should().BeSameAs(repository);
    }

    public sealed class AuditedByUser : BaseAuditableEntity<int, Guid>;

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(Now);
    }

    private sealed class FixedUser(Guid? user) : ICurrentUserProvider<Guid>
    {
        public Guid? GetCurrentUserId() => user;
    }

    private sealed class FixedTenant(Guid tenant) : ICurrentTenantProvider<Guid>
    {
        public Guid GetCurrentTenantId() => tenant;
    }

    /// <summary>A service provider that records every type it is asked for.</summary>
    private sealed class Services : Dictionary<Type, object>, IServiceProvider
    {
        public List<Type> Requests { get; } = [];

        public object? GetService(Type serviceType)
        {
            Requests.Add(serviceType);
            return TryGetValue(serviceType, out var service) ? service : null;
        }
    }

    /// <summary>A unit of work over a list of added entities, which the commit sequence stamps.</summary>
    private sealed class RecordingUnitOfWork(UnitOfWorkDependencies<Guid> dependencies) : UnitOfWorkBase<Guid>(dependencies)
    {
        private readonly List<StagedChange> _staged = [];

        public void Stage(object entity) => _staged.Add(new AddedChange(entity));

        public object? TenantFor(Type tenantKeyType) => GetCurrentTenantId(tenantKeyType);

        public TRepo Resolve<TRepo>() where TRepo : class => ResolveRepository<TRepo>();

        protected override IReadOnlyList<StagedChange> GetStagedChanges() => _staged;

        protected override void PersistStagedChanges()
        {
        }

        protected override IRepository<TEntity, TKey> CreateRepository<TEntity, TKey>() => throw new NotSupportedException();
    }

    private sealed class AddedChange(object entity) : StagedChange(entity, StagedChangeState.Added);
}
