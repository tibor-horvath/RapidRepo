using RapidRepo.Testing.Conformance;

namespace RapidRepo.Testing.Tests.Conformance;

// The whole provider-neutral conformance suite, run against the in-memory provider: every suite, including the ones
// EF Core InMemory can't pass (atomicity, transactions).

public sealed class CrudConformanceTests : CrudConformanceTests<InMemoryConformanceStore>;
public sealed class StagedChangesConformanceTests : StagedChangesConformanceTests<InMemoryConformanceStore>;
public sealed class TrackingConformanceTests : TrackingConformanceTests<InMemoryConformanceStore>;
public sealed class SoftDeleteConformanceTests : SoftDeleteConformanceTests<InMemoryConformanceStore>;
public sealed class AuditConformanceTests : AuditConformanceTests<InMemoryConformanceStore>;
public sealed class QueryConformanceTests : QueryConformanceTests<InMemoryConformanceStore>;
public sealed class QueryExpressionConformanceTests : QueryExpressionConformanceTests<InMemoryConformanceStore>;
public sealed class SpecificationConformanceTests : SpecificationConformanceTests<InMemoryConformanceStore>;
public sealed class WindowConformanceTests : WindowConformanceTests<InMemoryConformanceStore>;
public sealed class AggregateConformanceTests : AggregateConformanceTests<InMemoryConformanceStore>;
public sealed class SliceConformanceTests : SliceConformanceTests<InMemoryConformanceStore>;
public sealed class ConcurrencyConformanceTests : ConcurrencyConformanceTests<InMemoryConformanceStore>;
public sealed class ConcurrencyAtomicityConformanceTests : ConcurrencyAtomicityConformanceTests<InMemoryConformanceStore>;
public sealed class TransactionConformanceTests : TransactionConformanceTests<InMemoryConformanceStore>;
public sealed class WriteRoutingConformanceTests : WriteRoutingConformanceTests<InMemoryConformanceStore>;
public sealed class TenantConformanceTests : TenantConformanceTests<InMemoryConformanceStore>;
public sealed class BulkWriteConformanceTests : BulkWriteConformanceTests<InMemoryConformanceStore>;
public sealed class TenantBulkWriteConformanceTests : TenantBulkWriteConformanceTests<InMemoryConformanceStore>;
