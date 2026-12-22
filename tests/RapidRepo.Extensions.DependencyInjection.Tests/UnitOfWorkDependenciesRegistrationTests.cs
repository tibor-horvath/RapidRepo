using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using RapidRepo.Auditing;
using RapidRepo.Extensions.DependencyInjection.Tests.TestData;
using RapidRepo.UnitOfWork;

namespace RapidRepo.Extensions.DependencyInjection.Tests;

/// <summary>
/// <c>AddRapidRepo</c> registers <see cref="UnitOfWorkDependencies{TUserKey}"/>, which units of work take as a
/// constructor parameter.
/// </summary>
public class UnitOfWorkDependenciesRegistrationTests
{
    [Fact]
    public void IsRegistered_ForEveryUserKey_AsTransient()
    {
        var services = new ServiceCollection();

        services.AddRapidRepo(o =>
        {
            o.UseUnitOfWork<ITestUnitOfWork, TestUnitOfWork>();
            o.Lifetime = ServiceLifetime.Singleton;
        });

        services.Should().ContainSingle(d => d.ServiceType == typeof(UnitOfWorkDependencies<>))
            .Which.Should().Match<ServiceDescriptor>(d =>
                d.ImplementationType == typeof(UnitOfWorkDependencies<>) && d.Lifetime == ServiceLifetime.Transient);
    }

    [Fact]
    public void IsRegistered_WhenTheCallConfiguresOnlyACurrentUser()
    {
        var services = new ServiceCollection();

        services.AddRapidRepo(o => o.RequireCurrentUser = true);

        services.Should().Contain(d => d.ServiceType == typeof(UnitOfWorkDependencies<>));
    }

    [Fact]
    public void IsRegistered_WhenTheApplicationAlreadyRegisteredEverythingTheCallConfigures()
    {
        var services = new ServiceCollection();
        services.AddSingleton(new CurrentUserOptions { RequireCurrentUser = true });
        services.AddScoped<ITestUnitOfWork, TestUnitOfWork>();

        services.AddRapidRepo(o => o.RequireCurrentUser = true);

        services.Should().Contain(d => d.ServiceType == typeof(UnitOfWorkDependencies<>));
    }

    [Fact]
    public void TheApplicationsOwnRegistration_Wins()
    {
        var own = new UnitOfWorkDependencies<Guid> { DefaultUserKey = Guid.NewGuid() };
        var services = new ServiceCollection();
        services.AddSingleton(own);
        services.AddSingleton(typeof(UnitOfWorkDependencies<>), typeof(UnitOfWorkDependencies<>));

        services.AddRapidRepo(o => o.UseUnitOfWork<ITestUnitOfWork, TestUnitOfWork>());

        services.Where(d => d.ServiceType == typeof(UnitOfWorkDependencies<>)).Should().ContainSingle()
            .Which.Lifetime.Should().Be(ServiceLifetime.Singleton);

        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<UnitOfWorkDependencies<Guid>>().Should().BeSameAs(own);
    }

    [Fact]
    public void Resolved_CarriesTheScopesServicesAndCurrentUser()
    {
        var user = Guid.NewGuid();
        var services = new ServiceCollection();
        services.AddRapidRepo(o =>
        {
            o.UseUnitOfWork<ITestUnitOfWork, TestUnitOfWork>();
            o.UseCurrentUser<Guid>(_ => user);
            o.RequireCurrentUser = true;
        });

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        using var scope = provider.CreateScope();
        var dependencies = scope.ServiceProvider.GetRequiredService<UnitOfWorkDependencies<Guid>>();

        dependencies.Services.Should().BeSameAs(scope.ServiceProvider);
        dependencies.CurrentUserProvider!.GetCurrentUserId().Should().Be(user);
        dependencies.CurrentUserOptions.RequireCurrentUser.Should().BeTrue();
        dependencies.DefaultUserKey.Should().Be(Guid.Empty);
        dependencies.TimeProvider.Should().BeSameAs(TimeProvider.System);
    }

    [Fact]
    public void Resolved_UsesARegisteredTimeProvider()
    {
        var clock = new FixedClock();
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(clock);
        services.AddRapidRepo(o => o.UseUnitOfWork<ITestUnitOfWork, TestUnitOfWork>());

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<UnitOfWorkDependencies<int>>().TimeProvider.Should().BeSameAs(clock);
    }

    [Fact]
    public void Resolved_WithoutACurrentUser_HasNone()
    {
        var services = new ServiceCollection();
        services.AddRapidRepo(o => o.UseUnitOfWork<ITestUnitOfWork, TestUnitOfWork>());

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var dependencies = scope.ServiceProvider.GetRequiredService<UnitOfWorkDependencies<Guid>>();

        dependencies.CurrentUserProvider.Should().BeNull();
        dependencies.CurrentUserOptions.Should().BeEquivalentTo(new CurrentUserOptions());
    }

    [Fact]
    public void AnEarlierSingletonCall_DoesNotMakeAScopedUnitOfWorkUseTheRootProvider()
    {
        var services = new ServiceCollection();
        services.AddRapidRepo(o => { o.RequireCurrentUser = true; o.Lifetime = ServiceLifetime.Singleton; });
        services.AddRapidRepo(o => o.UseUnitOfWork<ITestUnitOfWork, TestUnitOfWork>());

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<UnitOfWorkDependencies<Guid>>().Services
            .Should().BeSameAs(scope.ServiceProvider);
    }

    private sealed class FixedClock : TimeProvider;
}
