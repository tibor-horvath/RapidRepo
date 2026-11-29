using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using RapidRepo.EntityFrameworkCore.Internal;
using System.Data.Common;

namespace RapidRepo.EntityFrameworkCore.Tests.Tenancy;

/// <summary>
/// The stored-tenant query runs on every commit that writes tenant entities, so its keys and tenant must reach the
/// database as parameters: literals would compile a new query, and add a database plan, for every distinct value.
/// </summary>
public sealed class StoredTenantQueryTests : IDisposable
{
    private static readonly Guid TenantA = Guid.NewGuid();
    private static readonly Guid TenantB = Guid.NewGuid();

    private readonly SqliteDatabase _database = new();
    private int _compilations;

    public StoredTenantQueryTests()
    {
        using var context = NewContext();
        context.Database.EnsureCreated();
    }

    public void Dispose() => _database.Dispose();

    [Fact]
    public void ASingleColumnKey_AndTheTenant_AreParameters()
    {
        using var context = NewContext();

        using var command = Command<Order>(context, [Key(7001), Key(7002), Key(7003)], TenantA);

        command.CommandText.Should().NotContain("7001").And.NotContain("7002").And.NotContain("7003");
        command.CommandText.Should().NotContainEquivalentOf(TenantA.ToString());
        ParameterValues(command).Should().Contain([7001, 7002, 7003, TenantA]);
    }

    [Fact]
    public void ACompositeKey_IsParameters()
    {
        using var context = NewContext();

        using var command = Command<Membership>(context, [Key(7001, 8001), Key(7002, 8002)], TenantA);

        command.CommandText.Should().NotContain("7001").And.NotContain("8001")
            .And.NotContain("7002").And.NotContain("8002");
        command.CommandText.Should().NotContainEquivalentOf(TenantA.ToString());
        ParameterValues(command).Should().Contain([7001, 8001, 7002, 8002, TenantA]);
    }

    [Fact]
    public void OtherKeysAndTenants_ReuseTheCompiledQuery()
    {
        using var context = NewContext();

        Run<Order>(context, [Key(1), Key(2)], TenantA);
        Run<Order>(context, [Key(3), Key(4), Key(5)], TenantB);
        Run<Membership>(context, [Key(1, 1), Key(2, 2)], TenantA);
        Run<Membership>(context, [Key(3, 3), Key(4, 4)], TenantB);

        _compilations.Should().Be(2, "one query per entity hierarchy and key shape, whatever the values");
    }

    [Fact]
    public void TheQuery_FindsTheRowsOfOtherTenants()
    {
        using (var seed = NewContext())
        {
            seed.Orders.AddRange(
                new Order { Id = 1, TenantId = TenantA },
                new Order { Id = 2, TenantId = TenantB },
                new Order { Id = 3, TenantId = TenantB });
            seed.SaveChanges();
        }

        using var context = NewContext();

        var rows = Run<Order>(context, [Key(1), Key(2), Key(4)], TenantA);

        rows.Should().ContainSingle().Which.Should().Equal(2, TenantB);
    }

    /// <summary>
    /// A context with its own internal service provider, so its compiled-query cache and logger are not shared with
    /// other tests.
    /// </summary>
    private OrderContext NewContext() =>
        new(new DbContextOptionsBuilder()
            .UseSqlite(_database.Connection)
            .EnableServiceProviderCaching(false)
            .LogTo(_ => _compilations++, [CoreEventId.QueryCompilationStarting])
            .Options);

    private static KeyValues Key(params object?[] values) => new(values);

    private static DbCommand Command<TRoot>(DbContext context, KeyValues[] keys, Guid otherThanTenant) =>
        CreateQuery<TRoot>(context, keys, otherThanTenant).CreateDbCommand();

    private static IEnumerable<object?> ParameterValues(DbCommand command) =>
        command.Parameters.Cast<DbParameter>().Select(p => p.Value);

    private static List<object?[]> Run<TRoot>(DbContext context, KeyValues[] keys, Guid otherThanTenant) =>
        CreateQuery<TRoot>(context, keys, otherThanTenant).ToList();

    private static IQueryable<object?[]> CreateQuery<TRoot>(DbContext context, KeyValues[] keys, Guid otherThanTenant)
    {
        var root = context.Model.FindEntityType(typeof(TRoot))!.GetRootType();

        return StoredTenantQuery.CreateQuery(context, root, root.FindPrimaryKey()!.Properties, keys, otherThanTenant);
    }
}
