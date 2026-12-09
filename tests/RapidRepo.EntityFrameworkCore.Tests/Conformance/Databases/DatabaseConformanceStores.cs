using Microsoft.EntityFrameworkCore;
using RapidRepo.Auditing;
using RapidRepo.Entities;
using RapidRepo.Repositories.Interfaces;
using RapidRepo.Testing.Conformance;

namespace RapidRepo.EntityFrameworkCore.Tests.Conformance.Databases;

/// <summary>
/// A conformance store on a database server: a new database per store (so per test), created by
/// <c>EnsureCreated</c> and dropped when the test ends. Derived stores only choose the server and the EF Core
/// provider.
/// </summary>
public abstract class EfServerConformanceStore : IWriteRoutingConformanceStore
{
    private readonly DbContextOptions<ConformanceDbContext> _options;

    protected EfServerConformanceStore(DatabaseServer server)
    {
        var builder = new DbContextOptionsBuilder<ConformanceDbContext>();
        Configure(builder, server.NewDatabase());
        _options = builder.Options;

        using var dbContext = new ConformanceDbContext(_options);
        dbContext.Database.EnsureCreated();
    }

    /// <summary>Sets the EF Core provider and the connection string.</summary>
    protected abstract void Configure(DbContextOptionsBuilder builder, string connectionString);

    public IConformanceSession OpenSession(TimeProvider clock, ICurrentUserProvider<Guid>? currentUserProvider = null) =>
        new EfConformanceSession(new ConformanceDbContext(_options), clock, currentUserProvider);

    public IRepository<TEntity, TKey> CreateRecordingRepository<TEntity, TKey>(IConformanceSession session, ICollection<string> calls)
        where TEntity : BaseEntity<TKey>
        where TKey : notnull
        => ((EfConformanceSession)session).CreateRecordingRepository<TEntity, TKey>(calls);

    public void Dispose()
    {
        using var dbContext = new ConformanceDbContext(_options);
        dbContext.Database.EnsureDeleted();
        GC.SuppressFinalize(this);
    }
}

/// <summary>The tenancy counterpart of <see cref="EfServerConformanceStore"/>.</summary>
public abstract class EfServerTenantConformanceStore : EfTenantConformanceStore
{
    protected EfServerTenantConformanceStore(DatabaseServer server)
    {
        var builder = new DbContextOptionsBuilder<TenantConformanceDbContext>();
        Configure(builder, server.NewDatabase());
        Options = builder.Options;

        using var dbContext = new TenantConformanceDbContext(Options);
        dbContext.Database.EnsureCreated();
    }

    protected override DbContextOptions<TenantConformanceDbContext> Options { get; }

    /// <summary>Sets the EF Core provider and the connection string.</summary>
    protected abstract void Configure(DbContextOptionsBuilder builder, string connectionString);

    public override void Dispose()
    {
        using var dbContext = new TenantConformanceDbContext(Options);
        dbContext.Database.EnsureDeleted();
    }
}

/// <summary>EF Core on SQL Server.</summary>
public sealed class EfSqlServerConformanceStore() : EfServerConformanceStore(DatabaseServer.SqlServer)
{
    protected override void Configure(DbContextOptionsBuilder builder, string connectionString) =>
        builder.UseSqlServer(connectionString);
}

/// <summary>EF Core on SQL Server, with tenancy.</summary>
public sealed class EfSqlServerTenantConformanceStore() : EfServerTenantConformanceStore(DatabaseServer.SqlServer)
{
    protected override void Configure(DbContextOptionsBuilder builder, string connectionString) =>
        builder.UseSqlServer(connectionString);
}

/// <summary>EF Core on PostgreSQL (Npgsql).</summary>
public sealed class EfPostgreSqlConformanceStore() : EfServerConformanceStore(DatabaseServer.PostgreSql)
{
    protected override void Configure(DbContextOptionsBuilder builder, string connectionString) =>
        builder.UseNpgsql(connectionString);
}

/// <summary>EF Core on PostgreSQL (Npgsql), with tenancy.</summary>
public sealed class EfPostgreSqlTenantConformanceStore() : EfServerTenantConformanceStore(DatabaseServer.PostgreSql)
{
    protected override void Configure(DbContextOptionsBuilder builder, string connectionString) =>
        builder.UseNpgsql(connectionString);
}
