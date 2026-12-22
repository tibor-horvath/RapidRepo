# Writing a provider

RapidRepo's core package defines the contracts and the rules; a provider implements them for one persistence technology. `RapidRepo.EntityFrameworkCore` is the reference provider. This page lists what a new one has to supply and what it gets from the core for free. The examples call the new provider `MyOrm`.

---

## What the core gives you

| Type | Namespace | What it holds |
|---|---|---|
| `IReadOnlyRepository<,>`, `IWriteRepository<,>`, `IRepository<,>`, `IUnitOfWork<>` | `RapidRepo.Repositories.Interfaces`, `RapidRepo.UnitOfWork` | The contracts application code depends on |
| `Specification<T>`, `ReadOptions`, `SortOrder<T>` | `RapidRepo.Repositories` | What to read (criteria, order, window, projection) and how, all inspectable |
| `SpecificationEvaluator` | `RapidRepo.Repositories` | Applies a specification's criteria, order, window and projection to an `IQueryable<T>`, with the order rules every provider follows |
| `Paging` | `RapidRepo.Repositories` | Page validation, the page offset, the default page order and building `Paged<T>` |
| `ReadOnlyRepositoryBase<TEntity, TKey>` | `RapidRepo.Repositories` | Every read except the specification reads: the id, condition, selector and builder overloads, with the contract's argument rules |
| `WriteRepositoryBase<TEntity, TKey>` | `RapidRepo.Repositories` | Soft vs. hard delete, restore, argument guards and error messages |
| `UnitOfWorkBase<TUserKey>` | `RapidRepo.UnitOfWork` | `Commit`/`CommitAsync`, the commit sequence (tenant rules, audit, versions, rollback on failure), `GetRepository`, `ResolveRepository`, and the auditor |
| `StagedChange`, `StagedChangeState` | `RapidRepo.UnitOfWork` | One staged change as the commit sequence sees it; your provider derives from it |
| `AuditStamper<TUserKey>`, `EntityChangeKind` | `RapidRepo.Auditing` | The audit rules, applied per entity and change kind |
| `EntityChangeClassifier` | `RapidRepo.Auditing` | Tells a soft delete or a restore from a plain update, from the original `DeletedAt` |
| `EntityTraits<TEntity>` | `RapidRepo.Entities` | Soft-delete support and a compiled `DeletedBy` setter, cached per entity type |

The core has no package dependencies. An architecture test keeps it free of EF Core.

---

## Repositories

### Writes

Derive from `WriteRepositoryBase<TEntity, TKey>` and implement its staging hooks:

| Hook | Called for |
|---|---|
| `StageInsert` / `StageInsertAsync` | `Add`, `AddAsync` |
| `StageUpdate` | `Update` |
| `StageRemove` | `HardDelete`, and `Delete` of a non-deletable entity |
| `StageDeletionChange(entity, kind, applyChange)` | Soft delete and restore. Call `applyChange` where your provider can observe the change; it sets or clears the deletion marks |
| `FindForWrite` / `FindForWriteAsync` | The by-id writes. Return the entity, including one staged for insertion, and honour `includeDeleted` |
| `StageInsertRange`, `StageUpdateRange`, `StageRemoveRange` | Optional; override to batch |

A change-tracking provider starts tracking the entity in `StageDeletionChange` before calling `applyChange`. A command-based provider calls `applyChange` and queues an update of the given `EntityChangeKind`.

### Reads

Derive from `ReadOnlyRepositoryBase<TEntity, TKey>` and implement its specification reads and aggregates: `Any`, `Count`, `Max`, `Min`, `GetFirst(OrDefault)`, `GetSingle(OrDefault)` and `GetAll`, each sync and async, and the reads that return items also for a `Specification<TEntity, TResult>` projection. That's 28 members. The base builds every other read on them.

The numeric and grouped aggregates, `Sum`, `Average`, `CountBy` and `SumBy`, are optional: their specification forms are `virtual` on the base and throw `NotSupportedException` until you override them, so a provider written before they were added keeps compiling. They also have default implementations on `IReadOnlyRepository<TEntity, TKey>`, for a repository that implements the interface without the base. Override the specification forms, sync and async, for each numeric type (`int`, `long`, `float`, `double`, `decimal` and their nullable forms); the builder forms forward to them. `AggregateConformanceTests` checks them.

| Overloads | Forward to | Overridable |
|---|---|---|
| Id reads | `ExistsById` → `Any`, `GetById` → `GetFirstOrDefault`, `GetByIds` → `GetAll`, each with an `Id` criterion. `GetByIds` with no ids returns an empty result without reading | Yes, for a cheaper primary-key lookup |
| Condition (`e => e.IsActive`) | The entity read, with the condition as its criteria. `null` means every entity, except for `Any`, which throws | Yes |
| Selector (`e => new { e.Id }`) | The projecting read, without criteria. A `null` selector throws | Yes |
| Builder (`spec => spec.Where(...)`) | The specification read. The lambda runs once; a `null` lambda or result throws | No: override the specification read instead |
| Paged (`GetAllPaged`, `GetSlice`, `GetSliceAfter`) | `Count` and a windowed `GetAll`. A slice reads one item more than the page; a keyset slice orders by the specification's order then `Id`, and seeks past the cursor with a criterion | Yes, when your store pages more cheaply |

The helpers behind them are `protected static` on the base, for your provider's own read methods: `Matching(condition)`, `Projecting(selector)`, `Build(build)`, `ById(id)` and `ByIds(ids)`. `ByIds` takes an `ICollection<TKey>`, so it can be translated to `IN`.

Ordering, windows, tracking, `ReadOptions` and query translation stay in your specification reads. A LINQ-based provider gets the specification rules from `SpecificationEvaluator.Apply` and `Project`; others follow them through `SpecificationEvaluator.OrderOf`:

- A `null` `Specification<TEntity>` means every entity; a `null` projecting specification throws `ArgumentNullException`.
- Apply the criteria, then the order, then the window (`Offset`, then `Limit`), then the projection, and `Distinct` when `IsDistinct` is set.
- Single reads, `Any`, `Count`, `Max` and `Min` use the specification's order only to place its window. A windowed specification without an order reads by `Paging.DefaultOrder<TEntity, TKey>()`.
- `Count` returns a `long` and throws `NotSupportedException` for a distinct projection; call `SpecificationEvaluator.EnsureCountable`.
- `Max` and `Min` follow LINQ on an empty set: `InvalidOperationException` for a non-nullable value, `null` for a nullable one.
- `Sum`, `Average`, `CountBy` and `SumBy` use the specification's order only to place its window, like `Count`, and throw `NotSupportedException` for a distinct projection; call `SpecificationEvaluator.EnsureAggregatable`. `Sum` follows LINQ: 0 for an empty set, `null` values skipped, the selector's type, and an exception on overflow. `Average` follows the `Max` rule on an empty set. `CountBy` and `SumBy` return one `Group<TKey, TValue>` per key, with `null` keys in one group.
- Translate `Expression<Func<TEntity, bool>>` conditions for your store. Throw `NotSupportedException` for expressions you cannot translate; never fall back to filtering on the client. Every provider must support at least the conditions below; `QueryExpressionConformanceTests` checks them.
- Run selectors in the store when you can. A provider that cannot translate them may load the matching rows and apply the compiled selector in memory: the result is the same, only more columns are read. Filtering, sorting and paging must still happen in the store.
- Translate `SortOrder<TEntity>.Keys` into your ordering. Each key is a direct access to a property holding a single value; throw `NotSupportedException` for anything else you cannot translate.
- `PortableExpressions.EnsureCondition`, `EnsureSortKey` and `EnsureSelector` check an expression against the subset every provider must translate, and throw `NotSupportedException` naming the part outside it. A provider that translates more than the subset doesn't need them; a test double that should fail where a database would, such as `RapidRepo.Testing`, calls them before running an expression.
- If you override a paged read, keep its rules: `Paging.EnsureValid` first, `Paging.DefaultOrder<TEntity, TKey>()` without a sort order, and `ArgumentException` for a windowed specification.
- Exclude soft-deleted entities unless `ReadOptions.IncludeDeleted` is set. Use only the `ReadOptions` and `ReadOptions<TEntity>` members of options meant for another provider, and only `IncludeDeleted` of `ReadOptions<TOther>` meant for another entity type.
- Honour `ReadOptions.Track` if your provider tracks changes, and `ReadOptions<TEntity>.Includes` if it loads navigations; otherwise ignore them. Each `IncludePath` lists its navigations from the entity outwards. A navigation continues from each element of a collection when the previous navigation's return type differs from its parameter type and is assignable to `IEnumerable<>` of that parameter type; otherwise it continues from the reference itself, whose type may derive from its parameter type, since `ThenInclude` accepts a base type.

#### Conditions every provider must translate

| Expression | Example |
|---|---|
| Comparisons `==`, `!=`, `<`, `<=`, `>`, `>=`, with the property on either side | `p => p.Price >= 10`, `p => 10 <= p.Price` |
| `&&`, `\|\|` and `!` | `p => p.InStock && !(p.Price > 100)` |
| Captured variables, members of captured objects and method calls on them, evaluated once before translation | `p => p.Name == name`, `p => p.Price > filter.MinPrice` |
| `== null` and `!= null` on nullable properties, including a captured value that is `null` | `p => p.DeletedAt != null`, `p => p.ModifiedBy == userId` |
| `string.StartsWith`, `EndsWith` and `Contains` with a value argument, which match literally (`%` and `_` are not wildcards) | `p => p.Name.StartsWith("Pro")` |
| `Contains` on an in-memory collection of values | `p => ids.Contains(p.Id)`, `p => names.Contains(p.Name)` |
| Comparisons of `DateTime` properties, in chronological order | `p => p.CreatedAt >= since` |
| An instance `Equals` with one argument, compared for equality. `ById` builds one | `p => id.Equals(p.Id)` |
| `string.Compare(a, b)`, and a `CompareTo` that implements `IComparable<T>` or `IComparable`, compared against a value. Keyset reads build them | `p => string.Compare(p.Name, after) > 0` |
| Property access on the entity and its non-entity members, but not navigation to another entity | `p => p.Name.Length > 3` |
| Conversions, such as lifting a value to its nullable type | `p => p.ParentId == id` with a nullable `ParentId` |

Watch for `Contains` on an array: since C# 14 it binds to `MemoryExtensions.Contains(ReadOnlySpan<T>, T)` through an implicit array-to-span conversion, so a hand-written translator has to unwrap that conversion and evaluate the array instead.

---

## Unit of work

Derive from `UnitOfWorkBase<TUserKey>`. The commit sequence lives in its `CommitCore` / `CommitCoreAsync`: tenant rules, then the staged changes, audit fields with one timestamp for the whole commit, versions, and persisting; on any failure the versions are restored. `userId` arrives already resolved from the commit's argument and the current-user provider. Your provider implements the steps only it can do:

| Member | Responsibility |
|---|---|
| `CreateRepository<TEntity, TKey>()` | Your generic repository, bound to this unit of work. Generated code reaches it through `GetRepository` |
| `GetStagedChanges()` | Every entity to insert, update or remove, as your own `StagedChange` subclass. Override its `TryGetOriginalDeletedAt` so soft deletes and restores are told apart from edits (see below) |
| `PersistStagedChanges()` / `PersistStagedChangesAsync` | Write everything, ideally in one transaction. The async one falls back to the sync one if you don't override it |
| `TranslateCommitFailure(exception)` | Optional. Return a `ConcurrencyException` for your store's conflict error, or `null` to rethrow |
| `EnforceTenantRules()` / `EnforceTenantRulesAsync` | Only with [multi-tenancy](#multi-tenancy). The default refuses any staged tenant entity rather than write one unchecked |

A unit of work that overrides `CommitCore` / `CommitCoreAsync` itself takes over the whole commit and none of the hooks run; units of work written before the sequence moved into the core keep working that way.

Offer a constructor that takes a `UnitOfWorkDependencies<TUserKey>` and passes it to the `UnitOfWorkBase` constructor, as `EfUnitOfWork` does. It carries the default user key, the clock, the current-user provider and its options, and the services that `ResolveRepository<TRepo>()` and the default tenant source read; `AddRapidRepo` registers it. A new dependency becomes a property of it, so your constructor never needs another overload.

### Optimistic concurrency

The commit sequence increments the `Version` of every updated `IVersionedEntity`, and restores it if the commit fails. For each modified or deleted one it calls your `StagedChange.ExpectVersion(expected)`; the default throws `NotSupportedException`, so a provider that ignores versions refuses them rather than lose writes silently. A provider must:

1. **Update** (`Modified`, including soft delete and restore): write the row only `WHERE Version = expected`.
2. **Hard delete:** delete only `WHERE Version = expected`.
3. **Insert:** write `Version` as it is; `ExpectVersion` is not called.
4. Treat zero affected rows as a conflict and throw `new ConcurrencyException(entities, yourException)`, from `PersistStagedChanges` or through `TranslateCommitFailure`. That constructor writes the message from the entity types, so every provider reports a conflict the same way.
5. Persist nothing from a commit that conflicts, so run the commit in one transaction.
6. Undo whatever `ExpectVersion` set up in `RevertExpectedVersion`, which the sequence calls on failure, so a retried commit checks the version again.

These predicates identify a row by key and version, so they cannot tell a row from a later one that reuses its key and has reached the same version. RapidRepo leaves key reuse for versioned entities unsupported and documents it as such ([Optimistic Concurrency](concurrency.md#how-the-version-changes)); a provider for a store that reuses keys must add its own row discriminator to the predicates.

The entity's current `Version` is the expected one, whether the entity was loaded or built from a request, so a provider needs no record of the version it read. The `ConcurrencyConformanceTests` check all of this, and `ConcurrencyAtomicityConformanceTests` check step 5.

### Transactions

Transactions are optional: without an override, the transaction members throw `NotSupportedException`, so a provider compiles and passes the rest of the suite without them. To support them:

| Member | Responsibility |
|---|---|
| `BeginTransactionCoreAsync(isolationLevel, cancellationToken)` | Required. Open a transaction and return it as an `IUnitOfWorkTransaction` that rolls back when disposed without `CommitAsync`. When a transaction is already open, return `JoinedTransaction.Instance` instead, and throw `InvalidOperationException` if `isolationLevel` is stricter than the open transaction's. Pass `isolationLevel` through, and leave the database's default when it is `null` |
| `ExecuteInTransactionCoreAsync(operation, isolationLevel, cancellationToken)` | Optional. The default opens a transaction with `BeginTransactionCoreAsync` and runs `operation` through `RunInTransactionAsync`, which commits when it completes. Override it to add retries, as `EfUnitOfWork` does with the execution strategy; reuse `RunInTransactionAsync` inside |

While a transaction is open, `PersistStagedChanges` / `PersistStagedChangesAsync` must write in it rather than open their own. The `TransactionConformanceTests` check commit, rollback, joining and the hand-opened form.

### Bulk operations

Bulk operations are optional as well: without an override, `ExecuteUpdate`, `ExecuteDelete`, `ExecuteHardDelete` and `ExecuteRestore` throw `NotSupportedException`. The core applies the soft-delete, audit, version and tenant rules and passes a `BulkUpdatePlan<TEntity>` or `BulkDeletePlan<TEntity>` to `ExecuteBulkUpdateCore` / `ExecuteBulkDeleteCore` (and their async variants), which only translate it. See [Bulk Operations — Implementing it in a provider](bulk-operations.md#implementing-it-in-a-provider). The `BulkWriteConformanceTests` and `TenantBulkWriteConformanceTests` check the rules.

### Multi-tenancy

Tenancy is optional too. A tenant entity has one property marked `[TenantKey]`, on the class or on an interface it implements; `ITenantEntity<TTenantKey>` is such an interface, with `TenantId` as the key. Read the key's type and name from `TenantTraits.GetTenantKeyType` and `GetTenantKeyPropertyName`, and its value with `GetTenantId`: never assume the name `TenantId`. Below, `TenantId` means the entity's tenant key. A provider that supports it:

1. Filters reads of tenant entities to the current tenant, and throws `TenantViolationException.MissingTenant(...)` before reading without one. Resolve the current tenant with `AmbientTenant.ResolveCurrentTenant(keyType, source, sourceName)`, which applies the innermost override before asking your own source, and only asks it when no override applies. Where throwing is not possible, such as inside a query filter, use `ResolveCurrentTenantOrNull`, which treats a misconfigured empty string as no tenant. `TenantKeys` holds what counts as "no tenant" (`IsNone`, `Normalize`), so every source is read the same way. Inside `AmbientTenant.IsHostScope`, nothing is filtered.
2. Overrides `EnforceTenantRules` / `EnforceTenantRulesAsync`, which the commit sequence runs before stamping or writing anything. There it gets one guard from `CreateTenantGuard()` and runs every staged tenant entity through it: `ApplyToAdded` for inserts, and `VerifyExisting` for updates and deletes: `VerifyExisting(entity, kind, storedTenantId)` with the `TenantId` **stored** in the database when you found the row for another tenant, `VerifyExisting(entity, kind)` otherwise. Read the stored tenants with one query per entity type. Never use the instance's `TenantId` for that: an instance built from a request can carry any value.
3. Still before writing, verifies the **references**: the guard's tenant-entity checks don't cover them. For every foreign key to a tenant entity that an added entity sets, or that an update changes, find the referenced row and, when it belongs to another tenant, call `guard.VerifyReference(entity, principalType, foreignKeyProperties, storedPrincipalTenantId)`, which throws. This applies to staged entities of **every** type, including link entities that are not tenant entities themselves, so collect them separately from the tenant entities. A composite foreign key that includes `TenantId` exempts only a tenant-entity dependent: on a link entity nothing checks `TenantId`, so verify its references like any other. Use `guard.RequireCurrentTenant(principalType)` for the tenant to compare against. Skip references to rows added in the same commit, foreign keys of a **tenant entity** that map its `TenantId` to the principal's `TenantId` (the guard checks that `TenantId`, and the store keeps the reference within it), and everything when `guard.IsHostScope` is set.
4. Writes each update and delete of a tenant entity only `WHERE TenantId` still holds the tenant it checked (in a host scope, the tenant stored when the commit started), so a row moved to another tenant between the check and the write is not written. Treat zero affected rows of an `IVersionedEntity` as a conflict and throw `ConcurrencyException`, as in [Optimistic concurrency](#optimistic-concurrency); for other entities, raise the store's usual "row not found" error.
5. Overrides `GetCurrentTenantId(Type)`, returning the source's raw answer, and `GetTenantSourceName(Type)`, naming it for error messages, if the tenant comes from somewhere other than the `ICurrentTenantProvider<TTenantKey>` in the service provider. `EfUnitOfWork` reads it from the context. `GetTenantSourceName` is called even while an override applies, so it must not read the tenant: decide the name from types alone, or the application's provider would run inside background jobs that have no request.

`CreateTenantGuard`, `GetCurrentTenantId` and `GetTenantSourceName` are `protected` members of `UnitOfWorkBase` with working defaults, so a provider that does nothing about tenancy keeps compiling; its commits refuse tenant entities through the default `EnforceTenantRules`. `TenantConformanceTests` (opt-in through `ITenantConformanceStore`) check the rules, including hostile updates and deletes that carry another tenant's id.

A soft delete is stamped as `SoftDeleted` only on the transition from not deleted to deleted, so an edit to an already deleted entity keeps its deletion stamp. The commit sequence applies this rule through `EntityChangeClassifier`; it needs the `DeletedAt` the entity had before the change, which your `StagedChange.TryGetOriginalDeletedAt` returns. A change-tracking provider reads its original value. A command-based provider records it the first time it stages the entity, before `StageDeletionChange` calls `applyChange`.

---

## Dependency injection

Implement `IRapidRepoProvider` from `RapidRepo.Extensions.DependencyInjection`, and expose it through an extension on `RapidRepoOptions` that calls `UseProvider`:

```csharp
public static RapidRepoOptions UseMyOrm(this RapidRepoOptions options, Action<MyOrmOptions> configure)
    => options.UseProvider(new MyOrmProvider(configure));
```

| Member | Responsibility |
|---|---|
| `Name` | Shown in diagnostics |
| `AdditionalRootInterfaces` | Your own open generic repository interfaces, for example `IMyOrmRepository<,>`. Scanning registers repositories against interfaces derived from them, never against them |
| `Register(services, context)` | Your registrations: the generic repository when `context.RegisterGenericRepositories` is set, against `context.RootInterfaces` (the core interfaces followed by yours), and your data source. `context` lists the scanned repositories and units of work |

See [Dependency Injection — providers](../RapidRepo.Extensions.DependencyInjection/dependency-injection.md#providers).

---

## Source generator

`[GenerateUnitOfWork]` accepts entity types directly, so a provider without a `DbContext` gets the same generated properties:

```csharp
[GenerateUnitOfWork(typeof(Product), typeof(Order))]
public partial class AppUnitOfWork : MyOrmUnitOfWork<Guid>, IAppUnitOfWork { ... }
```

The generated code calls only `GetRepository` and `ResolveRepository` on `UnitOfWorkBase<TUserKey>`.

---

## Conformance suite

`RapidRepo.Testing.Conformance` (in this repository; not published) holds provider-neutral xUnit tests for the contract: CRUD, staged changes, soft delete and restore, audit stamping, optimistic concurrency, transactions, querying, aggregates, and the condition expressions every provider must translate. To run them against a provider:

1. Implement `IConformanceStore`: a parameterless constructor that creates an empty store holding the conformance entities `Widget`, `Note` and `Ticket`, with soft-deleted `Note`s excluded from reads and `Ticket.Version` checked on update and delete; and `OpenSession(TimeProvider clock, ICurrentUserProvider<Guid>? currentUserProvider = null)`.
2. Implement `IConformanceSession`: a unit of work whose default user is `ConformanceDefaults.DefaultUser` and which stamps with `clock`, plus `Repository<TEntity, TKey>()` returning repositories that stage changes in it. Pass `clock` and `currentUserProvider` in the `UnitOfWorkDependencies<Guid>` given to the `UnitOfWorkBase` constructor, which resolves the audit user. The audit tests check that order: explicit user, then the provider, then the default user.

```csharp
public IConformanceSession OpenSession(TimeProvider clock, ICurrentUserProvider<Guid>? currentUserProvider = null)
{
    var unitOfWork = new MyOrmUnitOfWork(connection, new UnitOfWorkDependencies<Guid>
    {
        DefaultUserKey = ConformanceDefaults.DefaultUser,
        TimeProvider = clock,
        CurrentUserProvider = currentUserProvider,
    });
    return new MyOrmConformanceSession(unitOfWork);
}
```
3. Add one class per test area to the provider's test project:

```csharp
public sealed class MyOrmCrudConformanceTests : CrudConformanceTests<MyOrmConformanceStore>;
public sealed class MyOrmStagedChangesConformanceTests : StagedChangesConformanceTests<MyOrmConformanceStore>;
public sealed class MyOrmSoftDeleteConformanceTests : SoftDeleteConformanceTests<MyOrmConformanceStore>;
public sealed class MyOrmAuditConformanceTests : AuditConformanceTests<MyOrmConformanceStore>;
public sealed class MyOrmQueryConformanceTests : QueryConformanceTests<MyOrmConformanceStore>;
public sealed class MyOrmQueryExpressionConformanceTests : QueryExpressionConformanceTests<MyOrmConformanceStore>;
public sealed class MyOrmSpecificationConformanceTests : SpecificationConformanceTests<MyOrmConformanceStore>;
public sealed class MyOrmWindowConformanceTests : WindowConformanceTests<MyOrmConformanceStore>;
public sealed class MyOrmSliceConformanceTests : SliceConformanceTests<MyOrmConformanceStore>;
public sealed class MyOrmConcurrencyConformanceTests : ConcurrencyConformanceTests<MyOrmConformanceStore>;
public sealed class MyOrmConcurrencyAtomicityConformanceTests : ConcurrencyAtomicityConformanceTests<MyOrmConformanceStore>;
public sealed class MyOrmWriteRoutingConformanceTests : WriteRoutingConformanceTests<MyOrmConformanceStore>; // store implements IWriteRoutingConformanceStore
public sealed class MyOrmTransactionConformanceTests : TransactionConformanceTests<MyOrmConformanceStore>;   // if it supports transactions
public sealed class MyOrmTenantConformanceTests : TenantConformanceTests<MyOrmTenantConformanceStore>;       // if it supports tenancy
public sealed class MyOrmTrackingConformanceTests : TrackingConformanceTests<MyOrmConformanceStore>;         // if reads track changes
```

For the write-routing suite, implement `IWriteRoutingConformanceStore`: `CreateRecordingRepository` returns a subclass of your repository class that overrides `Delete`, `HardDelete`, `HardDeleteRange` and `Restore` to record each call before calling the base. The suite checks that the write rules reach those overrides, so a custom repository sees every hard delete, not only direct calls.

For the tenant suite, implement `ITenantConformanceStore` as well: the store also holds `Invoice` and `Payment`, both isolated by tenant, with `Payment.InvoiceId` mapped as a foreign key to `Invoice`, and `OpenSession(clock, ICurrentTenantProvider<Guid> tenantProvider)` opens a session whose current tenant comes from that provider. The EF Core store maps them like this:

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Payment>().HasOne<Invoice>().WithMany().HasForeignKey(p => p.InvoiceId);
    modelBuilder.AddSoftDeleteQueryFilters();
    modelBuilder.AddTenantQueryFilters(this);   // the context implements ITenantDbContext<Guid>
}
```

The suite reads persisted state through a fresh session, so a provider's own caching or change tracking cannot hide a difference. The EF provider runs it against EF Core InMemory and SQLite; see `RapidRepo.EntityFrameworkCore.Tests/Conformance`. The [in-memory provider](../RapidRepo.Testing/in-memory-provider.md) runs it too, in `RapidRepo.Testing.Tests/Conformance`. It is a complete provider without an ORM underneath, so it is a good one to read before writing your own.
