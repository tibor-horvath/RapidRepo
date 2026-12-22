using RapidRepo.Repositories;
using RapidRepo.Tenancy;
using RapidRepo.Tenancy.Host;

namespace RapidRepo.Testing.Conformance;

/// <summary>
/// The tenants, scopes and helpers the tenant conformance suites share: sessions for a tenant or none, and seeding and
/// reading rows across tenants.
/// </summary>
/// <typeparam name="TStore">The provider's store.</typeparam>
public abstract class TenantConformanceFixture<TStore> : ConformanceTests<TStore>
    where TStore : ITenantConformanceStore, new()
{
    /// <summary>A tenant.</summary>
    protected static readonly Guid TenantA = new("00000000-0000-0000-0000-0000000000aa");

    /// <summary>Another tenant.</summary>
    protected static readonly Guid TenantB = new("00000000-0000-0000-0000-0000000000bb");

    /// <summary>Read options that include soft-deleted rows.</summary>
    protected static readonly ReadOptions IncludeDeleted = new() { IncludeDeleted = true };

    /// <summary>Opens tenant overrides.</summary>
    protected ITenantScope<Guid> TenantScopes { get; } = new TenantScope<Guid>();

    /// <summary>Opens host scopes.</summary>
    protected ITenantHostScope HostScopes { get; } = new TenantHostScope();

    // ── Helpers ────────────────────────────────────────────────────────────────

    /// <summary>Opens a session whose provider returns <paramref name="tenantId"/>.</summary>
    protected IConformanceSession As(Guid tenantId) => Track(Store.OpenSession(Clock, new ConformanceTenant(tenantId)));

    /// <summary>Opens a session whose provider returns no tenant.</summary>
    protected IConformanceSession WithoutTenant() => Track(Store.OpenSession(Clock, new ConformanceTenant(null)));

    /// <summary>Adds an invoice as <paramref name="tenantId"/>, optionally soft-deleting it, and returns its id.</summary>
    protected int SeedInvoice(Guid tenantId, string title = "", bool deleted = false)
    {
        var invoice = new Invoice { Title = title };

        var session = As(tenantId);
        session.Invoices().Add(invoice);
        session.UnitOfWork.Commit();

        if (deleted)
        {
            var delete = As(tenantId);
            delete.Invoices().DeleteById(invoice.Id);
            delete.UnitOfWork.Commit();
        }

        return invoice.Id;
    }

    /// <summary>Reads an invoice of any tenant, deleted or not.</summary>
    protected Invoice? ReadAsHost(int id)
    {
        using var host = HostScopes.BeginHostScope();
        return WithoutTenant().Invoices().GetById(id, IncludeDeleted);
    }

    /// <summary>
    /// Adds a payment of <paramref name="amount"/> to <paramref name="invoiceId"/> as <paramref name="tenantId"/> and
    /// returns its id.
    /// </summary>
    protected int SeedPayment(Guid tenantId, int invoiceId, decimal amount = 0)
    {
        var payment = new Payment { InvoiceId = invoiceId, Amount = amount };

        var session = As(tenantId);
        session.Payments().Add(payment);
        session.UnitOfWork.Commit();

        return payment.Id;
    }

    /// <summary>Reads a payment of any tenant.</summary>
    protected Payment? ReadPaymentAsHost(int id)
    {
        using var host = HostScopes.BeginHostScope();
        return WithoutTenant().Payments().GetById(id);
    }

    /// <summary>Counts every tenant's payments.</summary>
    protected long CountPaymentsAsHost()
    {
        using var host = HostScopes.BeginHostScope();
        return WithoutTenant().Payments().Count();
    }

    /// <summary>Adds a chore as <paramref name="tenantId"/> and returns its id.</summary>
    protected int SeedChore(Guid tenantId, string title = "")
    {
        var chore = new Chore { Title = title };

        var session = As(tenantId);
        session.Chores().Add(chore);
        session.UnitOfWork.Commit();

        return chore.Id;
    }

    /// <summary>Reads a chore of any tenant.</summary>
    protected Chore? ReadChoreAsHost(int id)
    {
        using var host = HostScopes.BeginHostScope();
        return WithoutTenant().Chores().GetById(id);
    }

    /// <summary>Counts every tenant's chores.</summary>
    protected long CountChoresAsHost()
    {
        using var host = HostScopes.BeginHostScope();
        return WithoutTenant().Chores().Count();
    }

    /// <summary>Counts every tenant's invoices, deleted or not.</summary>
    protected long CountAsHost()
    {
        using var host = HostScopes.BeginHostScope();
        return WithoutTenant().Invoices().Count(options: IncludeDeleted);
    }
}
