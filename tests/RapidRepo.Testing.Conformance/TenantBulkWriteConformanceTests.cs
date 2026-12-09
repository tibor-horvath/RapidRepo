using AwesomeAssertions;
using RapidRepo.Tenancy;
using Xunit;

namespace RapidRepo.Testing.Conformance;

/// <summary>
/// The tenant rules of set-based writes: they write the current tenant's rows only, fail closed without a tenant, can't
/// move rows between tenants, and write across tenants only in a host scope. Opt-in, like
/// <see cref="BulkWriteConformanceTests{TStore}"/>, for providers with an <see cref="ITenantConformanceStore"/>.
/// </summary>
/// <typeparam name="TStore">The provider's store.</typeparam>
public abstract class TenantBulkWriteConformanceTests<TStore> : TenantConformanceFixture<TStore>
    where TStore : ITenantConformanceStore, new()
{
    [Fact]
    public void ExecuteUpdate_WritesOnlyTheCurrentTenantsRows()
    {
        var mine = SeedInvoice(TenantA, "a");
        var theirs = SeedInvoice(TenantB, "b");

        var count = As(TenantA).UnitOfWork.ExecuteUpdate<Invoice>(i => true, s => s.Set(i => i.Title, "x"));

        count.Should().Be(1);
        ReadAsHost(mine)!.Title.Should().Be("x");
        ReadAsHost(theirs)!.Title.Should().Be("b");
    }

    [Fact]
    public async Task ExecuteDeleteAsync_SoftDeletesOnlyTheCurrentTenantsRows()
    {
        var mine = SeedInvoice(TenantA);
        var theirs = SeedInvoice(TenantB);

        var count = await As(TenantA).UnitOfWork.ExecuteDeleteAsync<Invoice>(i => true);

        count.Should().Be(1);
        ReadAsHost(mine)!.DeletedAt.Should().NotBeNull();
        ReadAsHost(theirs)!.DeletedAt.Should().BeNull();
    }

    [Fact]
    public void ExecuteDelete_OfAnEntityWithoutSoftDelete_RemovesOnlyTheCurrentTenantsRows()
    {
        SeedPayment(TenantA, SeedInvoice(TenantA));
        var theirs = SeedPayment(TenantB, SeedInvoice(TenantB));

        var count = As(TenantA).UnitOfWork.ExecuteDelete<Payment>(p => true);

        count.Should().Be(1);
        CountPaymentsAsHost().Should().Be(1);
        ReadPaymentAsHost(theirs).Should().NotBeNull();
    }

    [Fact]
    public void ExecuteHardDelete_IncludeDeleted_KeepsTheTenantFilter()
    {
        SeedInvoice(TenantA, deleted: true);
        var theirs = SeedInvoice(TenantB, deleted: true);

        var count = As(TenantA).UnitOfWork.ExecuteHardDelete<Invoice>(i => true, includeDeleted: true);

        count.Should().Be(1);
        CountAsHost().Should().Be(1);
        ReadAsHost(theirs).Should().NotBeNull();
    }

    [Fact]
    public void ExecuteRestore_RestoresOnlyTheCurrentTenantsRows()
    {
        var mine = SeedInvoice(TenantA, deleted: true);
        var theirs = SeedInvoice(TenantB, deleted: true);

        var count = As(TenantA).UnitOfWork.ExecuteRestore<Invoice>(i => true);

        count.Should().Be(1);
        ReadAsHost(mine)!.DeletedAt.Should().BeNull();
        ReadAsHost(theirs)!.DeletedAt.Should().NotBeNull();
    }

    [Fact]
    public void BulkWrites_WithoutATenant_Throw_AndWriteNothing()
    {
        var invoice = SeedInvoice(TenantA, "a");
        var unitOfWork = WithoutTenant().UnitOfWork;

        var actions = new Action[]
        {
            () => unitOfWork.ExecuteUpdate<Invoice>(i => true, s => s.Set(i => i.Title, "x")),
            () => unitOfWork.ExecuteDelete<Invoice>(i => true),
            () => unitOfWork.ExecuteHardDelete<Invoice>(i => true, includeDeleted: true),
            () => unitOfWork.ExecuteRestore<Invoice>(i => true),
        };

        foreach (var action in actions)
            action.Should().Throw<TenantViolationException>();

        ReadAsHost(invoice)!.Title.Should().Be("a");
        CountAsHost().Should().Be(1);
    }

    [Fact]
    public void BulkWrites_WithoutATenant_OfNonTenantEntities_Succeed()
    {
        SeedWidgets(new Widget { Name = "shared" });

        var count = WithoutTenant().UnitOfWork.ExecuteUpdate<Widget>(w => true, s => s.Set(w => w.Rank, 1));

        count.Should().Be(1);
    }

    [Fact]
    public void ExecuteUpdate_CannotSetTheTenantKey()
    {
        var invoice = SeedInvoice(TenantA);
        var chore = SeedChore(TenantA);
        var unitOfWork = As(TenantA).UnitOfWork;

        var invoiceKey = () => unitOfWork.ExecuteUpdate<Invoice>(i => true, s => s.Set(i => i.TenantId, TenantB));
        var choreKey = () => unitOfWork.ExecuteUpdate<Chore>(c => true, s => s.Set(c => c.HouseholdId, TenantB));

        invoiceKey.Should().Throw<ArgumentException>();
        choreKey.Should().Throw<ArgumentException>();
        ReadAsHost(invoice)!.TenantId.Should().Be(TenantA);
        ReadChoreAsHost(chore)!.HouseholdId.Should().Be(TenantA);
    }

    [Fact]
    public void ExecuteUpdate_AReferenceToAnotherTenantsRow_Throws_AndWritesNothing()
    {
        var mine = SeedInvoice(TenantA);
        var theirs = SeedInvoice(TenantB);
        var payment = SeedPayment(TenantA, mine);

        var update = () => As(TenantA).UnitOfWork.ExecuteUpdate<Payment>(p => true, s => s.Set(p => p.InvoiceId, theirs));

        update.Should().Throw<TenantViolationException>().Which.EntityType.Should().Be<Payment>();
        ReadPaymentAsHost(payment)!.InvoiceId.Should().Be(mine);
    }

    [Fact]
    public async Task ExecuteUpdateAsync_AReferenceToTheCurrentTenantsRow_Succeeds()
    {
        var first = SeedInvoice(TenantA);
        var second = SeedInvoice(TenantA);
        var payment = SeedPayment(TenantA, first);

        await As(TenantA).UnitOfWork.ExecuteUpdateAsync<Payment>(p => true, s => s.Set(p => p.InvoiceId, second));

        ReadPaymentAsHost(payment)!.InvoiceId.Should().Be(second);
    }

    [Fact]
    public void ExecuteUpdate_AReferenceComputedFromTheRow_Throws_AndWritesNothing()
    {
        var mine = SeedInvoice(TenantA);
        SeedInvoice(TenantB);
        var payment = SeedPayment(TenantA, mine);

        var update = () => As(TenantA).UnitOfWork.ExecuteUpdate<Payment>(p => true, s => s.SetFrom(p => p.InvoiceId, p => p.InvoiceId + 1));

        update.Should().Throw<TenantViolationException>();
        ReadPaymentAsHost(payment)!.InvoiceId.Should().Be(mine);
    }

    [Fact]
    public void ExecuteUpdate_InAHostScope_MaySetAReferenceToAnyTenantsRow()
    {
        var mine = SeedInvoice(TenantA);
        var theirs = SeedInvoice(TenantB);
        var payment = SeedPayment(TenantA, mine);

        using (HostScopes.BeginHostScope())
            WithoutTenant().UnitOfWork.ExecuteUpdate<Payment>(p => p.Id == payment, s => s.Set(p => p.InvoiceId, theirs));

        ReadPaymentAsHost(payment)!.InvoiceId.Should().Be(theirs);
    }

    [Fact]
    public void BulkWrites_InAHostScope_WriteEveryTenantsRows()
    {
        var a = SeedInvoice(TenantA, "a");
        var b = SeedInvoice(TenantB, "b");

        using (HostScopes.BeginHostScope())
            WithoutTenant().UnitOfWork.ExecuteUpdate<Invoice>(i => true, s => s.Set(i => i.Title, "x")).Should().Be(2);

        ReadAsHost(a)!.Title.Should().Be("x");
        ReadAsHost(b)!.Title.Should().Be("x");
    }

    [Fact]
    public void BulkWrites_InATenantOverride_WriteThatTenantsRows()
    {
        var a = SeedInvoice(TenantA, "a");
        var b = SeedInvoice(TenantB, "b");

        using (TenantScopes.Override(TenantB))
            As(TenantA).UnitOfWork.ExecuteUpdate<Invoice>(i => true, s => s.Set(i => i.Title, "x")).Should().Be(1);

        ReadAsHost(a)!.Title.Should().Be("a");
        ReadAsHost(b)!.Title.Should().Be("x");
    }
}
