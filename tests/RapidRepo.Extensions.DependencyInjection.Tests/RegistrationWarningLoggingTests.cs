using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RapidRepo.Extensions.DependencyInjection.Internal;
using RapidRepo.Extensions.DependencyInjection.Tests.TestData;
using RapidRepo.Extensions.DependencyInjection.Tests.TestData.Ambiguous.Provider;

namespace RapidRepo.Extensions.DependencyInjection.Tests;

/// <summary>
/// The warnings <c>AddRapidRepo</c> traces are also logged through <see cref="ILogger"/> when the host starts, so an
/// application without a trace listener sees them.
/// </summary>
/// <remarks>Each warning is also traced, which the trace listener tests would see, so these run apart from them.</remarks>
[Collection(nameof(TraceCollection))]
public sealed class RegistrationWarningLoggingTests
{
    [Fact]
    public async Task MissingProvider_IsLoggedAtStartup_UnderTheRapidRepoCategory()
    {
        var loggers = new RecordingLoggerFactory();
        var services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory>(loggers);

        services.AddRapidRepo(o => o.UseUnitOfWork<TestUnitOfWork>());
        await StartHostedServicesAsync(services);

        loggers.Entries.Should().ContainSingle().Which.Should().Be(
            (RegistrationWarnings.LogCategory, LogLevel.Warning, RapidRepoServiceCollectionExtensions.MissingProviderMessage));
    }

    [Fact]
    public async Task SingletonLifetime_IsLoggedAtStartup()
    {
        var loggers = new RecordingLoggerFactory();
        var services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory>(loggers);

        services.AddRapidRepo(o =>
        {
            o.Lifetime = ServiceLifetime.Singleton;
            o.UseProvider(new FakeProvider());
        });
        await StartHostedServicesAsync(services);

        loggers.Entries.Should().ContainSingle(e => e.Message.Contains("registered as Singleton", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TheSameWarning_FromTwoCalls_IsLoggedOnce()
    {
        var loggers = new RecordingLoggerFactory();
        var services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory>(loggers);

        services.AddRapidRepo(o => o.UseUnitOfWork<TestUnitOfWork>());
        services.AddRapidRepo(o => o.UseUnitOfWork<TestUnitOfWork>());
        await StartHostedServicesAsync(services);

        services.Where(d => d.ServiceType == typeof(RegistrationWarnings)).Should().ContainSingle();
        loggers.Entries.Should().ContainSingle();
    }

    [Fact]
    public async Task WithoutLogging_StartingTheHostDoesNothing()
    {
        var services = new ServiceCollection();
        services.AddRapidRepo(o => o.UseUnitOfWork<TestUnitOfWork>());

        var act = () => StartHostedServicesAsync(services);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public void WithoutWarnings_NothingIsRegisteredToLogThem()
    {
        var services = new ServiceCollection();

        services.AddRapidRepo(o =>
        {
            o.UseUnitOfWork<TestUnitOfWork>();
            o.UseProvider(new FakeProvider());
        });

        services.Should().NotContain(d => d.ServiceType == typeof(RegistrationWarnings));
        services.Should().NotContain(d => d.ImplementationType == typeof(RegistrationWarningLogger));
    }

    private static async Task StartHostedServicesAsync(IServiceCollection services)
    {
        await using var provider = services.BuildServiceProvider();

        foreach (var hostedService in provider.GetServices<IHostedService>())
            await hostedService.StartAsync(CancellationToken.None);
    }

    private sealed class RecordingLoggerFactory : ILoggerFactory
    {
        public List<(string Category, LogLevel Level, string Message)> Entries { get; } = [];

        public ILogger CreateLogger(string categoryName) => new Logger(this, categoryName);

        public void AddProvider(ILoggerProvider provider)
        {
        }

        public void Dispose()
        {
        }

        private sealed class Logger(RecordingLoggerFactory factory, string category) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
                factory.Entries.Add((category, logLevel, formatter(state, exception)));
        }
    }
}
