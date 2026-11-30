using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using RapidRepo.Attributes;
using RapidRepo.Entities;
using RapidRepo.Entities.Interfaces;
using RapidRepo.Extensions;
using RapidRepo.Tenancy;

namespace RapidRepo.EntityFrameworkCore.Tests.Tenancy;

/// <summary>
/// EF Core specifics of a tenant key with a domain name, declared on the entity or on an interface: foreign keys
/// between entities whose tenant keys are named differently, and the model-building errors for an invalid key. The conformance suite covers the filter, stamping
/// and guards.
/// </summary>
public sealed class RenamedTenantKeyTests : IDisposable
{
    private static readonly Guid TenantA = Guid.NewGuid();
    private static readonly Guid TenantB = Guid.NewGuid();

    private readonly SqliteDatabase _database = new();
    private readonly TestTenant _tenant = new();

    public RenamedTenantKeyTests()
    {
        using var context = NewContext();
        context.Database.EnsureCreated();
    }

    public void Dispose() => _database.Dispose();

    [Fact]
    public void Validate_TreatsACompositeKeyBetweenDifferentlyNamedTenantKeys_AsScoped()
    {
        using var context = NewContext();

        var result = TenancyValidator.Validate(context);

        result.IsValid.Should().BeTrue(string.Join("; ", result.Errors));
        result.Warnings.Should().ContainSingle("only Reminder's plain foreign key can point across tenants")
            .Which.Should().Contain("from Reminder to Plan (PlanId)")
            .And.Contain("alternate key (TenantId, Id) on Plan")
            .And.Contain("foreign key (HouseholdId, PlanId) on Reminder");
    }

    [Fact]
    public void Commit_ChecksAPlainForeignKey_FromARenamedTenantKey()
    {
        var theirs = SeedPlan(TenantB);

        _tenant.Current = TenantA;
        using var context = NewContext();
        new EfRepository<Reminder, int>(context).Add(new Reminder { PlanId = theirs });

        var commit = () => new TestUnitOfWork(context).Commit();

        commit.Should().Throw<TenantViolationException>();
    }

    [Fact]
    public void Commit_StampsTheRenamedKey_OfAScopedReference()
    {
        var mine = SeedPlan(TenantA);

        _tenant.Current = TenantA;
        using (var context = NewContext())
        {
            new EfRepository<Visit, int>(context).Add(new Visit { PlanId = mine });
            new TestUnitOfWork(context).Commit();
        }

        using var check = NewContext();
        check.Set<Visit>().IgnoreQueryFilters().Single().HouseholdId.Should().Be(TenantA);
    }

    [Theory]
    [InlineData(typeof(TwoKeysContext), "*more than one tenant key*")]
    [InlineData(typeof(NullableKeyContext), "*nullable Guid*")]
    [InlineData(typeof(WrongTypeContext), "*tenant key type 'String'*context's tenant key type is 'Guid'*")]
    public void BuildingTheModel_RejectsAnInvalidTenantKey(Type contextType, string message)
    {
        using var context = (DbContext)Activator.CreateInstance(contextType, _database.Options)!;

        var build = () => context.Model;

        build.Should().Throw<InvalidOperationException>().WithMessage(message);
    }

    private int SeedPlan(Guid tenantId)
    {
        _tenant.Current = tenantId;
        using var context = NewContext();
        var plan = new Plan();
        new EfRepository<Plan, int>(context).Add(plan);
        new TestUnitOfWork(context).Commit();
        return plan.Id;
    }

    private RenamedKeyContext NewContext() => new(_database.Options, _tenant);

    public class Plan : BaseEntity<int>, ITenantEntity<Guid>
    {
        public Guid TenantId { get; set; }
    }

    /// <summary>Declares the tenant key once, for the entities that implement it.</summary>
    public interface IHouseholdOwned
    {
        [TenantKey]
        Guid HouseholdId { get; set; }
    }

    /// <summary>
    /// Refers to a <see cref="Plan"/> through (HouseholdId, PlanId) to (TenantId, Id): kept in the tenant by the
    /// database. Its tenant key comes from <see cref="IHouseholdOwned"/>.
    /// </summary>
    public class Visit : BaseEntity<int>, IHouseholdOwned
    {
        public Guid HouseholdId { get; set; }

        public int PlanId { get; set; }
    }

    /// <summary>Refers to a <see cref="Plan"/> by PlanId alone: the commit has to check it.</summary>
    public class Reminder : BaseEntity<int>
    {
        [TenantKey]
        public Guid HouseholdId { get; set; }

        public int PlanId { get; set; }
    }

    public class TwoKeys : BaseEntity<int>
    {
        [TenantKey]
        public Guid HouseholdId { get; set; }

        [TenantKey]
        public Guid CompanyId { get; set; }
    }

    public class NullableKey : BaseEntity<int>
    {
        [TenantKey]
        public Guid? HouseholdId { get; set; }
    }

    /// <summary>A string key in a context whose tenant key is a <see cref="Guid"/>.</summary>
    public class WrongType : BaseEntity<int>
    {
        [TenantKey]
        public string HouseholdId { get; set; } = "";
    }

    public sealed class RenamedKeyContext(DbContextOptions options, ICurrentTenantProvider<Guid> tenants)
        : DbContext(options), ITenantDbContext<Guid>
    {
        public Guid CurrentTenantId => tenants.GetCurrentTenantId();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Visit>().HasOne<Plan>().WithMany()
                .HasForeignKey(v => new { v.HouseholdId, v.PlanId })
                .HasPrincipalKey(p => new { p.TenantId, p.Id });
            modelBuilder.Entity<Reminder>().HasOne<Plan>().WithMany().HasForeignKey(r => r.PlanId);
            modelBuilder.AddTenantQueryFilters(this);
        }
    }

    public sealed class NullableKeyContext(DbContextOptions options) : InvalidKeyContext<NullableKey>(options);

    public sealed class TwoKeysContext(DbContextOptions options) : InvalidKeyContext<TwoKeys>(options);

    public sealed class WrongTypeContext(DbContextOptions options) : InvalidKeyContext<WrongType>(options);

    public abstract class InvalidKeyContext<TEntity>(DbContextOptions options) : DbContext(options), ITenantDbContext<Guid>
        where TEntity : class
    {
        public Guid CurrentTenantId => Guid.Empty;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TEntity>();
            modelBuilder.AddTenantQueryFilters(this);
        }
    }
}
