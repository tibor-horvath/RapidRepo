using RapidRepo.Testing.Conformance;

namespace RapidRepo.EntityFrameworkCore.Tests.Conformance.Databases;

// The provider-neutral conformance suite, run against EF Core on SQL Server and PostgreSQL in Docker containers.
// Opt-in: see DatabaseServer. The Category trait lets the main CI build leave these out (--filter "Category!=Database").

[Trait("Category", DatabaseServer.Category)] public sealed class SqlServerCrudConformanceTests : CrudConformanceTests<EfSqlServerConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class SqlServerStagedChangesConformanceTests : StagedChangesConformanceTests<EfSqlServerConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class SqlServerTrackingConformanceTests : TrackingConformanceTests<EfSqlServerConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class SqlServerSoftDeleteConformanceTests : SoftDeleteConformanceTests<EfSqlServerConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class SqlServerAuditConformanceTests : AuditConformanceTests<EfSqlServerConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class SqlServerQueryConformanceTests : QueryConformanceTests<EfSqlServerConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class SqlServerQueryExpressionConformanceTests : QueryExpressionConformanceTests<EfSqlServerConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class SqlServerSpecificationConformanceTests : SpecificationConformanceTests<EfSqlServerConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class SqlServerWindowConformanceTests : WindowConformanceTests<EfSqlServerConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class SqlServerAggregateConformanceTests : AggregateConformanceTests<EfSqlServerConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class SqlServerSliceConformanceTests : SliceConformanceTests<EfSqlServerConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class SqlServerConcurrencyConformanceTests : ConcurrencyConformanceTests<EfSqlServerConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class SqlServerConcurrencyAtomicityConformanceTests : ConcurrencyAtomicityConformanceTests<EfSqlServerConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class SqlServerTransactionConformanceTests : TransactionConformanceTests<EfSqlServerConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class SqlServerWriteRoutingConformanceTests : WriteRoutingConformanceTests<EfSqlServerConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class SqlServerBulkWriteConformanceTests : BulkWriteConformanceTests<EfSqlServerConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class SqlServerTenantConformanceTests : TenantConformanceTests<EfSqlServerTenantConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class SqlServerTenantBulkWriteConformanceTests : TenantBulkWriteConformanceTests<EfSqlServerTenantConformanceStore>;

[Trait("Category", DatabaseServer.Category)] public sealed class PostgreSqlCrudConformanceTests : CrudConformanceTests<EfPostgreSqlConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class PostgreSqlStagedChangesConformanceTests : StagedChangesConformanceTests<EfPostgreSqlConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class PostgreSqlTrackingConformanceTests : TrackingConformanceTests<EfPostgreSqlConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class PostgreSqlSoftDeleteConformanceTests : SoftDeleteConformanceTests<EfPostgreSqlConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class PostgreSqlAuditConformanceTests : AuditConformanceTests<EfPostgreSqlConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class PostgreSqlQueryConformanceTests : QueryConformanceTests<EfPostgreSqlConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class PostgreSqlQueryExpressionConformanceTests : QueryExpressionConformanceTests<EfPostgreSqlConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class PostgreSqlSpecificationConformanceTests : SpecificationConformanceTests<EfPostgreSqlConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class PostgreSqlWindowConformanceTests : WindowConformanceTests<EfPostgreSqlConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class PostgreSqlAggregateConformanceTests : AggregateConformanceTests<EfPostgreSqlConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class PostgreSqlSliceConformanceTests : SliceConformanceTests<EfPostgreSqlConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class PostgreSqlConcurrencyConformanceTests : ConcurrencyConformanceTests<EfPostgreSqlConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class PostgreSqlConcurrencyAtomicityConformanceTests : ConcurrencyAtomicityConformanceTests<EfPostgreSqlConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class PostgreSqlTransactionConformanceTests : TransactionConformanceTests<EfPostgreSqlConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class PostgreSqlWriteRoutingConformanceTests : WriteRoutingConformanceTests<EfPostgreSqlConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class PostgreSqlBulkWriteConformanceTests : BulkWriteConformanceTests<EfPostgreSqlConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class PostgreSqlTenantConformanceTests : TenantConformanceTests<EfPostgreSqlTenantConformanceStore>;
[Trait("Category", DatabaseServer.Category)] public sealed class PostgreSqlTenantBulkWriteConformanceTests : TenantBulkWriteConformanceTests<EfPostgreSqlTenantConformanceStore>;
