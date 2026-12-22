using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace RapidRepo.Extensions.DependencyInjection.Internal;

/// <summary>
/// The warnings <c>AddRapidRepo</c> raised about the configuration. Each one is traced at once, for applications
/// without logging, and logged through <see cref="ILogger"/> when the host starts (see
/// <see cref="RegistrationWarningLogger"/>), because a typical ASP.NET Core application has no trace listener.
/// </summary>
internal sealed class RegistrationWarnings
{
    /// <summary>The log category of the warnings.</summary>
    public const string LogCategory = "RapidRepo";

    private readonly List<string> _messages = [];

    /// <summary>Gets the warnings raised so far, each once.</summary>
    public IReadOnlyList<string> Messages => _messages;

    /// <summary>
    /// Traces <paramref name="message"/>, and records it in <paramref name="services"/> for the host to log. The
    /// first warning registers the collection and its logger, so a configuration without warnings registers nothing.
    /// </summary>
    /// <param name="services">The services <c>AddRapidRepo</c> registers into.</param>
    /// <param name="message">The warning.</param>
    public static void Raise(IServiceCollection services, string message)
    {
        Trace.TraceWarning($"[RapidRepo] {message}");

        if (services.FirstOrDefault(d => d.ServiceType == typeof(RegistrationWarnings))?.ImplementationInstance
            is not RegistrationWarnings warnings)
        {
            warnings = new RegistrationWarnings();
            services.AddSingleton(warnings);
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, RegistrationWarningLogger>());
        }

        if (!warnings._messages.Contains(message))
            warnings._messages.Add(message);
    }
}

/// <summary>
/// Logs the <see cref="RegistrationWarnings"/> when the host starts, under the category
/// <see cref="RegistrationWarnings.LogCategory"/>. Without an <see cref="ILoggerFactory"/> it does nothing: the
/// warnings were already traced.
/// </summary>
internal sealed class RegistrationWarningLogger(RegistrationWarnings warnings, ILoggerFactory? loggerFactory = null)
    : IHostedService
{
    private static readonly Action<ILogger, string, Exception?> LogWarning = LoggerMessage.Define<string>(
        LogLevel.Warning,
        new EventId(1, "RegistrationWarning"),
        "{Warning}");

    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (loggerFactory is null)
            return Task.CompletedTask;

        var logger = loggerFactory.CreateLogger(RegistrationWarnings.LogCategory);

        foreach (var message in warnings.Messages)
            LogWarning(logger, message, null);

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
