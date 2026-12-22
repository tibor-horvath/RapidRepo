# Changelog

## [10.2.0](https://github.com/tibor-horvath/RapidRepo/compare/10.1.0...10.2.0) (2026-12-22)


### Features

* **repositories:** add Sum, Average, CountBy and SumBy aggregates  ([#234](https://github.com/tibor-horvath/RapidRepo/issues/234)) ([0a16787](https://github.com/tibor-horvath/RapidRepo/commit/0a167876ffb815bcbab57f5edf7bd4d59eaa21b4))


### Bug Fixes

* **deps:** Bump googleapis/release-please-action from 5.0.3 to 5.0.4 in the actions group ([#238](https://github.com/tibor-horvath/RapidRepo/issues/238)) ([6513170](https://github.com/tibor-horvath/RapidRepo/commit/65131703b16349d44b56d07e20ac981fa13bf37d))

## [10.1.0](https://github.com/tibor-horvath/RapidRepo/compare/10.0.0...10.1.0) (2026-12-09)


### Features

* add bulk ExecuteUpdate/Delete/HardDelete/Restore that keep soft delete, auditing, versioning and tenancy ([#169](https://github.com/tibor-horvath/RapidRepo/issues/169)) ([cebc94b](https://github.com/tibor-horvath/RapidRepo/commit/cebc94b114c8903eb5aa37ca1b93050416b25f6b))
* allow the generated unit-of-work interface outside the DbContext's assembly ([#208](https://github.com/tibor-horvath/RapidRepo/issues/208)) ([#209](https://github.com/tibor-horvath/RapidRepo/issues/209)) ([15ea0da](https://github.com/tibor-horvath/RapidRepo/commit/15ea0da1bc511fd2b102af5c801ee168c5865cf0))
* **testing:** add RapidRepo.Testing, an in-memory provider for unit tests ([#178](https://github.com/tibor-horvath/RapidRepo/issues/178)) ([#211](https://github.com/tibor-horvath/RapidRepo/issues/211)) ([e74bb23](https://github.com/tibor-horvath/RapidRepo/commit/e74bb23a3cf1df40578f8498c819d99f59fe4a41))

## [10.0.0](https://github.com/tibor-horvath/RapidRepo/compare/9.6.0...10.0.0) (2026-11-30)


### ⚠ BREAKING CHANGES

* **efcore:** code that still uses an 8.x name stops compiling (CS0246). Rename it to its Ef* type and add using RapidRepo.EntityFrameworkCore;. A unit of work interface that extends IDisposable stops compiling once its class derives from EfUnitOfWork<TUserKey>: remove IDisposable from the interface or implement Dispose(). Code that builds on 9.x without RRMIG001 warnings is not affected.
* **repositories:** Count and CountAsync return long (Task<long>); code that stores a count in an int no longer compiles. Custom providers implement Max, MaxAsync, Min and MinAsync, and return long from their Count overrides; GetAllPaged is no longer abstract. Specifications that are windowed can't change their criteria or order.
* **dtos:** make Paged<T> immutable and widen TotalCount to long ([#189](https://github.com/tibor-horvath/RapidRepo/issues/189))
* **repositories:** the id reads now go through the specification reads. A repository that overrides Any, GetFirstOrDefault or GetAll with a specification (for example to add includes) now also changes ExistsById, GetById and GetByIds. Override the id read to keep its old behaviour. Subclasses that declare their own Matching, Projecting, Build, ById or ByIds now get a CS0108 hiding warning.
* **repositories:** replace condition/orderBy/selector reads with specifications ([#184](https://github.com/tibor-horvath/RapidRepo/issues/184))
* **repositories:** a read called with a single lambda whose body fits both a condition and a specification builder no longer compiles (CS0121). This happens when the entity has its own bool-returning member named Where, OrderBy, OrderByDescending or All, as in `GetAll(a => a.All())`, or when the body is `default`, as in `GetAll(p => default)`. Name the parameter (`GetAll(condition: p => default)`), type the lambda (`(SpecificationBuilder<Archive> spec) => spec.All()`), or pass `Specification<Archive>.Where(...)`.

### Features

* **analyzers:** add a code fix that rewrites RRMIG002 reads as specifications ([#196](https://github.com/tibor-horvath/RapidRepo/issues/196)) ([4940e20](https://github.com/tibor-horvath/RapidRepo/commit/4940e2055831b4cad07d8a4eb50d49e5764dde8a))
* **dtos:** make Paged&lt;T&gt; immutable and widen TotalCount to long ([#189](https://github.com/tibor-horvath/RapidRepo/issues/189)) ([502eb12](https://github.com/tibor-horvath/RapidRepo/commit/502eb129ad26a842414282725209006034686f16))
* **efcore:** remove the obsolete 8.x type names (RRMIG001) ([#194](https://github.com/tibor-horvath/RapidRepo/issues/194)) ([df360c2](https://github.com/tibor-horvath/RapidRepo/commit/df360c2fdc105fadd54e0ccc7c225e7e641ae7e4))
* **repositories:** add ReadOnlyRepositoryBase&lt;TEntity, TKey&gt; so providers implement only the specification reads ([#188](https://github.com/tibor-horvath/RapidRepo/issues/188)) ([d911ec2](https://github.com/tibor-horvath/RapidRepo/commit/d911ec20e7862d6402df9f7b6caf3914e5eb38c5))
* **repositories:** add windows, Distinct, Max/Min, slices and keyset paging to the read contract ([#193](https://github.com/tibor-horvath/RapidRepo/issues/193)) ([1635535](https://github.com/tibor-horvath/RapidRepo/commit/163553532fcb7e6e62dc0789d8f63d4e6742dd85))
* **repositories:** infer the entity type in specification reads with builder-lambda overloads ([#180](https://github.com/tibor-horvath/RapidRepo/issues/180)) ([5177339](https://github.com/tibor-horvath/RapidRepo/commit/51773397b9b3cc38e524cc4b9c3dd6f4e442c04a))
* **repositories:** replace condition/orderBy/selector reads with specifications ([#184](https://github.com/tibor-horvath/RapidRepo/issues/184)) ([eb19d61](https://github.com/tibor-horvath/RapidRepo/commit/eb19d61e699d9b2b6069175bc6d06a32b23618ac))
* **tenancy:** let a tenant entity name its tenant key with [TenantKey] ([#197](https://github.com/tibor-horvath/RapidRepo/issues/197)) ([ca6912e](https://github.com/tibor-horvath/RapidRepo/commit/ca6912e02b3f2bceafba049ca1cf2360325e0e07))


### Performance Improvements

* **efcore:** parameterize the stored-tenant query instead of inlining keys and tenant as SQL literals ([#191](https://github.com/tibor-horvath/RapidRepo/issues/191)) ([5cd6971](https://github.com/tibor-horvath/RapidRepo/commit/5cd6971d60562773d6b7fca71dcd4d8d0aa4c7e3))

## [9.6.0](https://github.com/tibor-horvath/RapidRepo/compare/9.5.0...9.6.0) (2026-11-29)


### Features

* add specification-based reads to the repository contract ([#176](https://github.com/tibor-horvath/RapidRepo/issues/176)) ([cbc5e4b](https://github.com/tibor-horvath/RapidRepo/commit/cbc5e4b4e68297420406cd094c323ab86d7482c4))

## [9.5.0](https://github.com/tibor-horvath/RapidRepo/compare/9.4.0...9.5.0) (2026-11-22)


### Features

* **core:** move the commit sequence into UnitOfWorkBase ([#168](https://github.com/tibor-horvath/RapidRepo/issues/168)) ([0b8c01d](https://github.com/tibor-horvath/RapidRepo/commit/0b8c01d843e93709a94d2dab41a09c64e4980711))

## [9.4.0](https://github.com/tibor-horvath/RapidRepo/compare/9.3.0...9.4.0) (2026-11-22)


### Features

* **tenancy:** add provider-neutral multi-tenancy ([#163](https://github.com/tibor-horvath/RapidRepo/issues/163)) ([20941b7](https://github.com/tibor-horvath/RapidRepo/commit/20941b7f26e9f9c75d138f164b2d4ff640523bfa))

## [9.3.0](https://github.com/tibor-horvath/RapidRepo/compare/9.2.0...9.3.0) (2026-11-22)


### Features

* **uow:** add explicit transaction support to IUnitOfWork ([#158](https://github.com/tibor-horvath/RapidRepo/issues/158)) ([7bb2ccf](https://github.com/tibor-horvath/RapidRepo/commit/7bb2ccfe5b1a47614e951138674769f93177adc8))

## [9.2.0](https://github.com/tibor-horvath/RapidRepo/compare/9.1.1...9.2.0) (2026-11-22)


### Features

* **concurrency:** add opt-in optimistic concurrency via IVersionedEntity ([#156](https://github.com/tibor-horvath/RapidRepo/issues/156)) ([2328ad5](https://github.com/tibor-horvath/RapidRepo/commit/2328ad5f00ec92e20ab637a45086a7f25bb83423))

## [9.1.1](https://github.com/tibor-horvath/RapidRepo/compare/9.1.0...9.1.1) (2026-11-20)


### Performance Improvements

* speed up by-id writes and make generator output cacheable ([#150](https://github.com/tibor-horvath/RapidRepo/issues/150)) ([8853dd1](https://github.com/tibor-horvath/RapidRepo/commit/8853dd1a93517e2f821684a7c8ad8543ae05641f))

## [9.1.0](https://github.com/tibor-horvath/RapidRepo/compare/9.0.0...9.1.0) (2026-11-19)


### Features

* **uow:** resolve the audit user from an ambient current-user provider ([#143](https://github.com/tibor-horvath/RapidRepo/issues/143)) ([198725c](https://github.com/tibor-horvath/RapidRepo/commit/198725c2f4d6df17106d5e0084546939ac7d2ad2))

## [9.0.0](https://github.com/tibor-horvath/RapidRepo/compare/8.0.0...9.0.0) (2026-11-19)


### ⚠ BREAKING CHANGES

* EF Core types moved to the RapidRepo.EntityFrameworkCore package and namespace

### Features

* separate the provider-neutral core from EF Core ([#137](https://github.com/tibor-horvath/RapidRepo/issues/137)) ([8443f90](https://github.com/tibor-horvath/RapidRepo/commit/8443f90cfa3572b5b2fd0d26260c8e5f3f12eeb6))

## [8.0.0](https://github.com/tibor-horvath/RapidRepo/compare/7.0.1...8.0.0) (2026-11-13)


### ⚠ BREAKING CHANGES

* Dropped support for .NET 8 and 9

### Features

* upgrade to .NET 11 ([7462f62](https://github.com/tibor-horvath/RapidRepo/commit/7462f6235a50cb1877405e0305b4d2f4b99f0230))

## [7.0.1](https://github.com/tibor-horvath/RapidRepo/compare/7.0.0...7.0.1) (2026-08-23)


### Bug Fixes

* pin Roslyn to 4.13.0 so the source generator loads on shipped SDKs ([#95](https://github.com/tibor-horvath/RapidRepo/issues/95)) ([e2acf11](https://github.com/tibor-horvath/RapidRepo/commit/e2acf11ee188762c9a693f666c4a55088e23633d))

## [7.0.0](https://github.com/tibor-horvath/RapidRepo/compare/6.3.0...7.0.0) (2026-08-23)


### ⚠ BREAKING CHANGES

* IWriteRepository<TEntity, TKey> gains eight members. Types deriving from WriteRepository or BaseRepository are unaffected and generated mocks pick them up automatically, but hand-written implementations of the interface must add them.

### Features

* add restore and hard delete escape hatch for soft-deletable entities ([#90](https://github.com/tibor-horvath/RapidRepo/issues/90)) ([5a28c7d](https://github.com/tibor-horvath/RapidRepo/commit/5a28c7d177e13c7f00781a5f915b720e5da9db73))

## [6.3.0](https://github.com/tibor-horvath/RapidRepo/compare/6.2.1...6.3.0) (2026-08-16)


### Features

* add UseDbContext for DbContext binding and multi-context support ([#88](https://github.com/tibor-horvath/RapidRepo/issues/88)) ([008f800](https://github.com/tibor-horvath/RapidRepo/commit/008f800258dadf2a6f4f8271ec739ecdb876c6b5))

## [6.2.1](https://github.com/tibor-horvath/RapidRepo/compare/6.2.0...6.2.1) (2026-06-24)


### Bug Fixes

* correct RapidRepo.SourceGenerators NuGet analyzer packaging ([#84](https://github.com/tibor-horvath/RapidRepo/issues/84)) ([8164faa](https://github.com/tibor-horvath/RapidRepo/commit/8164faa5074f41a4d9b66f959b3b9d97ab0e2d60))

## [6.2.0](https://github.com/tibor-horvath/RapidRepo/compare/6.1.0...6.2.0) (2026-06-24)


### Features

* Add source generator for UoW repo properties & docs ([#82](https://github.com/tibor-horvath/RapidRepo/issues/82)) ([1be308d](https://github.com/tibor-horvath/RapidRepo/commit/1be308d4fa534b9f46cc918269c7b632d913425b))

## [6.1.0](https://github.com/tibor-horvath/RapidRepo/compare/6.0.0...6.1.0) (2026-05-28)


### Features

* add convenience methods to RapidRepoOptions to reduce configurtion boilerplate ([#76](https://github.com/tibor-horvath/RapidRepo/issues/76)) ([ee7165b](https://github.com/tibor-horvath/RapidRepo/commit/ee7165be0f1f284615ae6f982784acbd1fe214d6))

## [6.0.0](https://github.com/tibor-horvath/RapidRepo/compare/5.0.0...6.0.0) (2026-05-27)


### ⚠ BREAKING CHANGES

* **uow:** remove public DefaultUserKey property ([#69](https://github.com/tibor-horvath/RapidRepo/issues/69))

### Features

* **uow:** remove public DefaultUserKey property ([#69](https://github.com/tibor-horvath/RapidRepo/issues/69)) ([217fe77](https://github.com/tibor-horvath/RapidRepo/commit/217fe77b1ab4ead1f543eb0658a6d996268b5180))

## [5.0.0](https://github.com/tibor-horvath/RapidRepo/compare/4.2.0...5.0.0) (2026-05-27)


### ⚠ BREAKING CHANGES

* **uow:** allow DefaultUserKey to be supplied via constructor ([#67](https://github.com/tibor-horvath/RapidRepo/issues/67))

### Features

* add ExistsById, GetByIds, and GetAllPaged projection overloads ([#63](https://github.com/tibor-horvath/RapidRepo/issues/63)) ([50fa0af](https://github.com/tibor-horvath/RapidRepo/commit/50fa0afd82372fd026b82e02e1d1226a0dc1682a))
* **uow:** allow DefaultUserKey to be supplied via constructor ([#67](https://github.com/tibor-horvath/RapidRepo/issues/67)) ([c558aa3](https://github.com/tibor-horvath/RapidRepo/commit/c558aa3ab28d5ab21f80f598a5aa3973584b62cc))

## Changelog
