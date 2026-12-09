using DotNet.Testcontainers.Containers;
using Testcontainers.MsSql;
using Testcontainers.PostgreSql;

namespace RapidRepo.EntityFrameworkCore.Tests.Conformance.Databases;

/// <summary>
/// The database servers the conformance suite runs against besides SQLite, each a Docker container started on first
/// use and shared by the whole test run. Every store creates its own database on it, so tests stay isolated.
/// </summary>
/// <remarks>
/// <para>
/// These tests are opt-in: set <c>RAPIDREPO_DATABASE_TESTS</c> to <c>all</c>, or to a comma-separated list of
/// <c>sqlserver</c> and <c>postgresql</c>, and have Docker running. Otherwise the tests are skipped, so a plain
/// <c>dotnet test</c> stays fast and needs no Docker. Every such test class carries
/// <c>[Trait("Category", "Database")]</c>, which the main CI build filters out; the Database Tests workflow runs them.
/// </para>
/// <para>
/// Testcontainers' resource reaper removes the containers when the test process exits.
/// </para>
/// </remarks>
public sealed class DatabaseServer
{
    /// <summary>The environment variable that opts in to the database tests.</summary>
    public const string OptInVariable = "RAPIDREPO_DATABASE_TESTS";

    /// <summary>The trait value that marks a test class as needing a database server.</summary>
    public const string Category = "Database";

    /// <summary>SQL Server 2022 (the developer edition's image).</summary>
    public static readonly DatabaseServer SqlServer = new(
        "sqlserver",
        () => new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build(),
        (container, database) => new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(container.GetConnectionString())
        {
            InitialCatalog = database,
        }.ConnectionString);

    /// <summary>PostgreSQL 17.</summary>
    public static readonly DatabaseServer PostgreSql = new(
        "postgresql",
        () => new PostgreSqlBuilder("postgres:17-alpine").Build(),
        (container, database) => new Npgsql.NpgsqlConnectionStringBuilder(container.GetConnectionString())
        {
            Database = database,
            // Every store drops its database when the test ends; pooled connections would keep it in use.
            Pooling = false,
        }.ConnectionString);

    private readonly string _name;
    private readonly Lazy<Task<IDatabaseContainer>> _container;
    private readonly Func<IDatabaseContainer, string, string> _connectionString;

    private DatabaseServer(
        string name,
        Func<IDatabaseContainer> build,
        Func<IDatabaseContainer, string, string> connectionString)
    {
        _name = name;
        _connectionString = connectionString;
        _container = new(async () =>
        {
            var container = build();
            await container.StartAsync();
            return container;
        });
    }

    /// <summary>
    /// Returns the connection string of a new, uniquely named database on this server, starting the server on first
    /// use. Skips the current test when this server is not opted in.
    /// </summary>
    /// <returns>The connection string. The database itself is created by the caller (EF Core's <c>EnsureCreated</c>).</returns>
    public string NewDatabase()
    {
        if (!IsEnabled)
        {
            Assert.Skip($"Database tests for {_name} are off. Set {OptInVariable}=all (or {_name}) and run Docker to run them.");
        }

        // The stores are created synchronously, by the conformance test's constructor.
        var container = _container.Value.GetAwaiter().GetResult();
        return _connectionString(container, $"rr_{Guid.NewGuid():N}");
    }

    private bool IsEnabled
    {
        get
        {
            var value = Environment.GetEnvironmentVariable(OptInVariable);
            if (string.IsNullOrWhiteSpace(value))
                return false;

            var names = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            return names.Any(n => n.Equals("all", StringComparison.OrdinalIgnoreCase) || n.Equals(_name, StringComparison.OrdinalIgnoreCase));
        }
    }
}
