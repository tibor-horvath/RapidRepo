using RapidRepo.Testing.Conformance;

namespace RapidRepo.Tests.Conformance;

// The read conformance suites, run against a provider that implements only the specification reads of
// ReadOnlyRepositoryBase. The other suites need versioning, transactions or tenancy, which LinqConformanceStore
// does not support.

public sealed class LinqQueryConformanceTests : QueryConformanceTests<LinqConformanceStore>;
public sealed class LinqQueryExpressionConformanceTests : QueryExpressionConformanceTests<LinqConformanceStore>;
public sealed class LinqSpecificationConformanceTests : SpecificationConformanceTests<LinqConformanceStore>;
