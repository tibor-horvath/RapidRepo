using RapidRepo.Testing.Conformance;

namespace RapidRepo.Tests.Conformance;

// The read conformance suites, run against a provider that implements only the specification reads and aggregates
// of ReadOnlyRepositoryBase. The other suites need versioning, transactions or tenancy, which LinqConformanceStore
// does not support.

public sealed class LinqQueryConformanceTests : QueryConformanceTests<LinqConformanceStore>;
public sealed class LinqQueryExpressionConformanceTests : QueryExpressionConformanceTests<LinqConformanceStore>;
public sealed class LinqSpecificationConformanceTests : SpecificationConformanceTests<LinqConformanceStore>;
public sealed class LinqWindowConformanceTests : WindowConformanceTests<LinqConformanceStore>;
public sealed class LinqSliceConformanceTests : SliceConformanceTests<LinqConformanceStore>;
