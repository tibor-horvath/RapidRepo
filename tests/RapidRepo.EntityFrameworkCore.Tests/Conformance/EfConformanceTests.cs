using RapidRepo.Testing.Conformance;

namespace RapidRepo.EntityFrameworkCore.Tests.Conformance;

// The provider-neutral conformance suite, run against EF Core on two databases.

public sealed class InMemoryCrudConformanceTests : CrudConformanceTests<EfInMemoryConformanceStore>;
public sealed class InMemoryStagedChangesConformanceTests : StagedChangesConformanceTests<EfInMemoryConformanceStore>;
public sealed class InMemoryTrackingConformanceTests : TrackingConformanceTests<EfInMemoryConformanceStore>;
public sealed class InMemorySoftDeleteConformanceTests : SoftDeleteConformanceTests<EfInMemoryConformanceStore>;
public sealed class InMemoryAuditConformanceTests : AuditConformanceTests<EfInMemoryConformanceStore>;
public sealed class InMemoryQueryConformanceTests : QueryConformanceTests<EfInMemoryConformanceStore>;
public sealed class InMemoryQueryExpressionConformanceTests : QueryExpressionConformanceTests<EfInMemoryConformanceStore>;
public sealed class InMemorySpecificationConformanceTests : SpecificationConformanceTests<EfInMemoryConformanceStore>;
public sealed class InMemoryWindowConformanceTests : WindowConformanceTests<EfInMemoryConformanceStore>;
public sealed class InMemoryAggregateConformanceTests : AggregateConformanceTests<EfInMemoryConformanceStore>;
public sealed class InMemorySliceConformanceTests : SliceConformanceTests<EfInMemoryConformanceStore>;
public sealed class InMemoryConcurrencyConformanceTests : ConcurrencyConformanceTests<EfInMemoryConformanceStore>;
public sealed class InMemoryWriteRoutingConformanceTests : WriteRoutingConformanceTests<EfInMemoryConformanceStore>;

// No InMemory ConcurrencyAtomicityConformanceTests: EF Core InMemory has no transactions, so rows written before the
// conflict stay written. SQLite covers atomicity. No InMemory TransactionConformanceTests either, for the same reason.
// No InMemory BulkWriteConformanceTests: EF Core InMemory can't run ExecuteUpdate or ExecuteDelete.

public sealed class SqliteCrudConformanceTests : CrudConformanceTests<EfSqliteConformanceStore>;
public sealed class SqliteStagedChangesConformanceTests : StagedChangesConformanceTests<EfSqliteConformanceStore>;
public sealed class SqliteTrackingConformanceTests : TrackingConformanceTests<EfSqliteConformanceStore>;
public sealed class SqliteSoftDeleteConformanceTests : SoftDeleteConformanceTests<EfSqliteConformanceStore>;
public sealed class SqliteAuditConformanceTests : AuditConformanceTests<EfSqliteConformanceStore>;
public sealed class SqliteQueryConformanceTests : QueryConformanceTests<EfSqliteConformanceStore>;
public sealed class SqliteQueryExpressionConformanceTests : QueryExpressionConformanceTests<EfSqliteConformanceStore>;
public sealed class SqliteSpecificationConformanceTests : SpecificationConformanceTests<EfSqliteConformanceStore>;
public sealed class SqliteWindowConformanceTests : WindowConformanceTests<EfSqliteConformanceStore>;
public sealed class SqliteAggregateConformanceTests : AggregateConformanceTests<EfSqliteConformanceStore>;
public sealed class SqliteSliceConformanceTests : SliceConformanceTests<EfSqliteConformanceStore>;
public sealed class SqliteConcurrencyConformanceTests : ConcurrencyConformanceTests<EfSqliteConformanceStore>;
public sealed class SqliteConcurrencyAtomicityConformanceTests : ConcurrencyAtomicityConformanceTests<EfSqliteConformanceStore>;
public sealed class SqliteTransactionConformanceTests : TransactionConformanceTests<EfSqliteConformanceStore>;
public sealed class SqliteWriteRoutingConformanceTests : WriteRoutingConformanceTests<EfSqliteConformanceStore>;
public sealed class SqliteBulkWriteConformanceTests : BulkWriteConformanceTests<EfSqliteConformanceStore>;

// Multi-tenancy, opt-in through ITenantConformanceStore.

public sealed class InMemoryTenantConformanceTests : TenantConformanceTests<EfInMemoryTenantConformanceStore>;
public sealed class SqliteTenantConformanceTests : TenantConformanceTests<EfSqliteTenantConformanceStore>;
public sealed class SqliteTenantBulkWriteConformanceTests : TenantBulkWriteConformanceTests<EfSqliteTenantConformanceStore>;
