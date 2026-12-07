using RapidRepo.Auditing;
using RapidRepo.Entities;
using RapidRepo.Repositories.Interfaces;
using RapidRepo.Tenancy;
using RapidRepo.Testing.Conformance;
using RapidRepo.UnitOfWork;

namespace RapidRepo.Testing.Tests.Conformance;

/// <summary>
/// The in-memory provider, set up the way a test project would set it up: strict modes on (the default), and the
/// foreign key from <see cref="Payment"/> to <see cref="Invoice"/> declared, as the EF stores map it.
/// </summary>
public sealed class InMemoryConformanceStore : ITenantConformanceStore, IWriteRoutingConformanceStore
{
    private readonly InMemoryStore _store = new(options => options.ForeignKey<Payment, Invoice>(p => p.InvoiceId));

    public IConformanceSession OpenSession(TimeProvider clock, ICurrentUserProvider<Guid>? currentUserProvider = null) =>
        new InMemoryConformanceSession(new InMemoryUnitOfWork<Guid>(
            _store, ConformanceDefaults.DefaultUser, serviceProvider: null, clock, currentUserProvider));

    public IConformanceSession OpenSession(TimeProvider clock, ICurrentTenantProvider<Guid> tenantProvider) =>
        new InMemoryConformanceSession(new InMemoryUnitOfWork<Guid>(
            _store, ConformanceDefaults.DefaultUser, new TenantServices(tenantProvider), clock));

    public IRepository<TEntity, TKey> CreateRecordingRepository<TEntity, TKey>(IConformanceSession session, ICollection<string> calls)
        where TEntity : BaseEntity<TKey>
        where TKey : notnull
        => new RecordingRepository<TEntity, TKey>(((InMemoryConformanceSession)session).Session, calls);

    public void Dispose()
    {
    }

    /// <summary>A service provider that only knows the tenant provider, the way the application's container would.</summary>
    private sealed class TenantServices(ICurrentTenantProvider<Guid> tenantProvider) : IServiceProvider
    {
        public object? GetService(Type serviceType) =>
            serviceType == typeof(ICurrentTenantProvider<Guid>) ? tenantProvider : null;
    }

    private sealed class RecordingRepository<TEntity, TKey>(InMemorySession session, ICollection<string> calls)
        : InMemoryRepository<TEntity, TKey>(session)
        where TEntity : BaseEntity<TKey>
        where TKey : notnull
    {
        public override void Delete(TEntity entity)
        {
            calls.Add(nameof(Delete));
            base.Delete(entity);
        }

        public override void HardDelete(TEntity entity)
        {
            calls.Add(nameof(HardDelete));
            base.HardDelete(entity);
        }

        public override void HardDeleteRange(IEnumerable<TEntity> entities)
        {
            calls.Add(nameof(HardDeleteRange));
            base.HardDeleteRange(entities);
        }

        public override void Restore(TEntity entity)
        {
            calls.Add(nameof(Restore));
            base.Restore(entity);
        }
    }
}

/// <summary>A session: one in-memory unit of work and its repositories.</summary>
public sealed class InMemoryConformanceSession(InMemoryUnitOfWork<Guid> unitOfWork) : IConformanceSession
{
    public IUnitOfWork<Guid> UnitOfWork => unitOfWork;

    public InMemorySession Session => unitOfWork.Session;

    public IRepository<TEntity, TKey> Repository<TEntity, TKey>()
        where TEntity : BaseEntity<TKey>
        where TKey : notnull
        => unitOfWork.Repository<TEntity, TKey>();

    public void Dispose() => unitOfWork.Dispose();
}
