# EF Core

`RapidRepo.EntityFrameworkCore` implements the RapidRepo contracts on top of an EF Core `DbContext`. It targets .NET 10 (EF Core 10) and .NET 11 (EF Core 11).

```bash
dotnet add package RapidRepo.EntityFrameworkCore
```

The package depends on `RapidRepo` (entities and contracts) and `RapidRepo.Extensions.DependencyInjection` (`AddRapidRepo`), so it is the only package an EF Core application needs, plus `RapidRepo.SourceGenerators` if you want generated unit of work properties.

This page covers what is specific to EF Core. The feature rules themselves (soft delete, concurrency, tenancy, transactions) are on the feature pages, linked from each section.

---

## Setting up the `DbContext`

Map your entities as usual, then add two lines: one for [optimistic concurrency](#optimistic-concurrency), one for [soft delete](#soft-delete-and-query-filters).

```csharp
using RapidRepo.Extensions;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.AddConcurrencyTokens();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ... entity configuration ...

        modelBuilder.AddSoftDeleteQueryFilters();   // after the entity types are configured
    }
}
```

Then register the context and RapidRepo:

```csharp
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlServer(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddRapidRepo(options =>
{
    options.UseEntityFrameworkCore<AppDbContext>();
    options.UseUnitOfWork<AppUnitOfWork>();
});
```

With the [source generator](../RapidRepo.SourceGenerators/generate-unit-of-work.md), `AppUnitOfWork` is a three-line `partial` class. For registration options, see [EF Core registration](ef-core-registration.md); for tenant isolation, add [tenant query filters](#tenant-query-filters).

---

## Repositories

| Type | Purpose |
|---|---|
| `EfRepository<TEntity, TId>` | Full read and write repository. Use it directly, or derive from it for a custom repository |
| `EfRepository<TEntity, TId, TContext>` | The same, bound to a specific context type; registered by `UseEntityFrameworkCore<TContext>()` |
| `EfReadOnlyRepository<TEntity, TId>` | Read-only base class |
| `EfWriteRepository<TEntity, TId>` | Write-only base class |
| `IEfRepository<TEntity, TId>` / `IEfReadOnlyRepository<TEntity, TId>` | The contracts plus `Query()` |

```csharp
using RapidRepo.EntityFrameworkCore;

public interface IProductRepository : IRepository<Product, long>
{
    Task<IEnumerable<Product>> GetByCategoryAsync(long categoryId);
}

public class ProductRepository(AppDbContext context) : EfRepository<Product, long>(context), IProductRepository
{
    public Task<IEnumerable<Product>> GetByCategoryAsync(long categoryId)
        => GetAllAsync(spec => spec.Where(p => p.CategoryId == categoryId).OrderBy(p => p.Name));
}
```

The write methods of `EfRepository` are virtual, and the write rules call them through the repository. An override of `HardDelete`, for example, also sees the hard deletes that `Delete`, `DeleteById` and `HardDeleteById` make. To change how changes are staged in the `DbContext` rather than what an operation does, derive from `EfWriteRepository<TEntity, TId>` and override its `Stage*` hooks.

### Which context to take

Take your derived context (`AppDbContext`): it resolves with no further setup, because `AddDbContext<AppDbContext>()` registers `AppDbContext` and not the base `DbContext` type. Taking the base `DbContext` keeps a repository reusable across contexts, but needs a forwarder, which [`UseEntityFrameworkCore<TContext>()`](ef-core-registration.md) registers for you. In an application with several contexts, always take the derived context.

---

## Unit of work

```csharp
public interface IAppUnitOfWork : IUnitOfWork<Guid>
{
    IProductRepository Products { get; }
}

public class AppUnitOfWork(AppDbContext db, IProductRepository products, IServiceProvider services)
    : EfUnitOfWork<Guid>(db, Guid.Empty, services), IAppUnitOfWork
{
    public IProductRepository Products { get; } = products;
}
```

| Constructor | Use when |
|---|---|
| `(DbContext, TUserKey defaultUserKey)` | Repositories are injected or come from `GetRepository`, and no current-user provider or `RequireCurrentUser` is configured: without a service provider, the unit of work cannot see them |
| `(DbContext, TUserKey, IServiceProvider)` | The usual choice with DI: finds the current-user provider and `RequireCurrentUser`, and lets `ResolveRepository<TRepo>()` resolve custom repositories |
| `(DbContext, TUserKey, IServiceProvider?, TimeProvider?)` | You also want to control the audit clock |
| `(DbContext, TUserKey, IServiceProvider?, TimeProvider?, ICurrentUserProvider<TUserKey>?)` | You pass the [current-user provider](../RapidRepo/auditing.md#the-current-user) directly instead of through the service provider |

At commit, `EfUnitOfWork` reads each change from the change tracker, stamps the [audit fields](../RapidRepo/auditing.md#how-auditing-works), and calls `SaveChanges`. A soft delete or restore is recognised by comparing the original and current `DeletedAt`. `EfUnitOfWork` never disposes the `DbContext`; whoever created it does.

### Transactions

`EfUnitOfWork` implements [transactions](../RapidRepo/transactions.md) over `DbContext.Database`:

- `ExecuteInTransactionAsync` runs through the context's execution strategy, so with `EnableRetryOnFailure` a transient failure retries the whole transaction. Before a retry, the change tracker is cleared.
- `BeginTransactionAsync` can't be retried, so with a strategy that retries on failure it throws `InvalidOperationException` pointing to `ExecuteInTransactionAsync`.
- Both join a transaction already open on the context (`Database.CurrentTransaction`), including one you opened yourself.
- EF Core InMemory doesn't support transactions and, by default, throws on `BeginTransaction`.

A commit that fails mid-commit can be retried after the database already committed; see [Transactions in detail](#transactions-in-detail).

### Bulk operations

`EfUnitOfWork` runs the [bulk operations](../RapidRepo/bulk-operations.md) with EF Core's `ExecuteUpdate` and `ExecuteDelete`, after RapidRepo has added its rules:

- The query keeps every query filter, including the tenant filter. `ExecuteHardDeleteAsync(..., includeDeleted: true)` and `ExecuteRestoreAsync` lift only the soft-delete filter, as `IncludeDeleted` reads do.
- The statement runs on the context's open transaction, if any.
- The change tracker is not touched: tracked entities keep their old values.
- `SaveChanges` interceptors don't run, and EF Core InMemory can't run these statements.

Prefer them to calling `ExecuteUpdate` / `ExecuteDelete` on the `DbContext` yourself, which skips soft delete, auditing, versioning and the tenant guards.

---

## Read options

Every read takes a `ReadOptions`. Includes and tracking are provider-neutral: `ReadOptions<TEntity>` carries them without an EF Core reference, and the provider translates `Includes` into `Include` / `ThenInclude` (see [Includes and tracking](../RapidRepo/querying.md#includes-and-tracking)). Pass an `EfReadOptions<TEntity>`, which derives from it, for the EF Core specific hints:

| Property | Default | Description |
|---|---|---|
| `IncludeDeleted` | `false` | Also return soft-deleted rows (inherited from `ReadOptions`) |
| `Track` | `true` | Whether returned entities are tracked. Projections, counts and existence checks are never tracked (inherited from `ReadOptions`) |
| `Includes` | `null` | Provider-neutral related data, e.g. `Includes<Product>.Of(p => p.Category)` (inherited from `ReadOptions<TEntity>`) |
| `Include` | `null` | Related data as an EF Core query, e.g. `q => q.Include(p => p.Category)`. Applied after `Includes` when both are set |
| `SplitQuery` | `false` | Load collection includes through [split queries](https://learn.microsoft.com/ef/core/querying/single-split-queries) |
| `IgnoreAllQueryFilters` | `false` | Bypass every global query filter, not only soft delete. Never the tenant filter outside a host scope; see [Tenant query filters](#tenant-query-filters) |

```csharp
var products = await repo.GetAllAsync(
    Specification<Product>.Where(p => p.IsActive).OrderBy(p => p.Name),
    new EfReadOptions<Product>
    {
        Includes = Includes<Product>.Of(p => p.Category).ThenInclude(c => c.Parent),
        Track = false,
        SplitQuery = true,
    });
```

The specification says what to read, and the options say how. Keep includes, tracking and filter bypasses in the options, not in a reusable specification, so they stay visible where the read happens.

`EfReadOptions<TEntity>` is meant for repositories of `TEntity`. Passed to a repository of another entity type, only its `IncludeDeleted` applies; another provider honours its `ReadOptions` and `ReadOptions<TEntity>` members.

`Include` keeps working, and so does `EfReadOptions<TEntity>` wherever you pass it. Two informational suggestions, which never fail a build, help move read options off EF Core:

- **`RRMIG003`** points at `Include`. Its code fix rewrites a plain `q => q.Include(…).ThenInclude(…)` chain, filtered includes included, as `Includes = Includes<TEntity>.Of(…).ThenInclude(…)`. An `Include` with a string path or other query operators keeps the suggestion without a fix.
- **`RRMIG004`** points at `new EfReadOptions<TEntity> { … }` that sets only `IncludeDeleted`, `Track` and `Includes`. Its code fix makes it `new ReadOptions<TEntity> { … }`. It is reported only where the options go straight into a `ReadOptions` parameter or variable, such as a repository read's `options`; options kept in an `EfReadOptions<TEntity>` variable or field, or passed to `Query`, keep their type. The `RRMIG003` fix changes the type too when the `Include` was the only EF Core specific member. The options read the same, but their runtime type changes, so a test double that matches on it, such as `Arg.Is<ReadOptions>(o => o is EfReadOptions<User>)`, needs `ReadOptions<User>` instead.

To apply both across a solution:

```bash
dotnet format analyzers --diagnostics RRMIG003 RRMIG004 --severity info
```

Then remove the `using Microsoft.EntityFrameworkCore;` and `using RapidRepo.EntityFrameworkCore;` directives that are no longer needed, for example with your IDE's "Remove unnecessary usings" (`IDE0005`).

---

## Custom queries

Most custom queries are a [named specification](../RapidRepo/querying.md#naming-and-reusing-a-query) passed to the inherited reads. When LINQ is needed, use the protected `BuildQuery(specification, options)` inside the repository. It returns an `IQueryable<TEntity>` with the criteria, order, options, soft-delete and tenant filters already applied:

```csharp
public class ProductRepository(AppDbContext context) : EfRepository<Product, long>(context)
{
    public Task<decimal> TotalStockValueAsync(long categoryId)
        => BuildQuery(new ProductsInCategory(categoryId), new EfReadOptions<Product> { Track = false })
            .SumAsync(p => p.Price * p.Stock);
}
```

It applies the specification's criteria and order but not a projection. `BuildQuery(specification: null)` reads every entity, unordered. It is also the place for orderings a `SortOrder` cannot express, which 9.x expressed with the removed `EfReadOptions.OrderBy`.

To give *callers* free-form LINQ, implement `IEfRepository<TEntity, TKey>` (or `IEfReadOnlyRepository<TEntity, TKey>`), which exposes `Query(options)`:

```csharp
public interface IProductRepository : IEfRepository<Product, long>
{
    Task<List<ProductSummary>> SearchAsync(string term, int limit);
}

public class ProductRepository(AppDbContext context) : EfRepository<Product, long>(context), IProductRepository
{
    public Task<List<ProductSummary>> SearchAsync(string term, int limit)
        => Query(new EfReadOptions<Product> { Track = false })
            .Where(p => p.Name.Contains(term))
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new ProductSummary(p.Id, p.Name, p.Price))
            .Take(limit)
            .ToListAsync();
}
```

`IEfRepository<,>` ties the interface to EF Core. Keep interfaces on the neutral `IRepository<,>` when they don't need it, and use `BuildQuery` inside the class instead.

---

## Soft delete and query filters

`AddSoftDeleteQueryFilters()` adds `e => e.DeletedAt == null` to every root entity type that implements `IDeletableEntity`, as a **named** query filter, `RapidRepo.SoftDelete` (`ModelBuilderExtensions.SoftDeleteFilterKey`). Because it is named, other named filters can sit next to it, and `IncludeDeleted` bypasses it alone:

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.AddSoftDeleteQueryFilters();
    modelBuilder.Entity<Invoice>().HasQueryFilter("Tenant", i => i.TenantId == _tenantId);
    // Or let RapidRepo isolate tenants: modelBuilder.AddTenantQueryFilters(this). See "Tenant query filters" below.
}

// Deleted invoices of the current tenant only; the tenant filter stays in force.
var invoices = await repo.GetAllAsync(options: new ReadOptions { IncludeDeleted = true });

// RestoreById and HardDeleteById(includeDeleted: true) cannot reach another tenant's rows either.
repo.HardDeleteById(id, includeDeleted: true);
```

To bypass soft delete in a hand-written query, use EF Core directly: `query.IgnoreQueryFilters([ModelBuilderExtensions.SoftDeleteFilterKey])`.

Combine soft delete with other filters through named filters, as above, rather than in one anonymous filter. For inheritance hierarchies and entities that already have an anonymous filter, see [Inheritance](#inheritance) and [Entities with an anonymous filter](#entities-with-an-anonymous-filter). The provider-neutral rules are in [Soft Delete](../RapidRepo/soft-delete.md).

---

## Tenant query filters

The rules (stamping, write guards, scopes) are in [Multi-Tenancy](../RapidRepo/multi-tenancy.md). With EF Core, the context supplies the tenant and registers the filter:

```csharp
public sealed class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentTenantProvider<Guid> tenants)
    : DbContext(options), ITenantDbContext<Guid>
{
    public Guid CurrentTenantId => tenants.GetCurrentTenantId();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // ... entity configuration ...
        modelBuilder.AddSoftDeleteQueryFilters();
        modelBuilder.AddTenantQueryFilters(this);
    }
}
```

- `AddTenantQueryFilters(this)` adds a **named** filter, `RapidRepo.Tenant` (`ModelBuilderExtensions.TenantFilterKey`), to the root of every tenant entity hierarchy, one with a `[TenantKey]` property, declared on the class or on an interface such as `ITenantEntity<TTenantKey>`, comparing that tenant key. `IncludeDeleted` never lifts it.
- The filter reads the tenant **on every query**, through the context: the innermost `ITenantScope.Override`, else `CurrentTenantId`. Inside a host scope it matches every row.
- `EfUnitOfWork` reads the tenant from the same `CurrentTenantId`, so reads and commits always agree.
- Constructing the context never reads the tenant, so `dotnet ef migrations` needs none.
- Every tenant entity of a context uses the same tenant key type. Map entities with another key type in a separate context.
- `IgnoreAllQueryFilters` lifts every filter except the tenant filter, which lifts only inside a host scope; see [`IgnoreAllQueryFilters` and tenant entities](#ignoreallqueryfilters-and-tenant-entities).
- `ExecuteUpdate` and `ExecuteDelete` honour the filter, so they stay scoped to the current tenant. They bypass stamping and the write guards, so never set `TenantId` in them.

**Context pooling.** With `AddDbContextPool`, a context outlives the scope it was leased in and can't take scoped services. Read the tenant from ambient state instead, for example through a singleton provider over `IHttpContextAccessor`. The filter reads `CurrentTenantId` per query, so a reused instance always sees the current request's tenant.

At startup, the model is [validated](#tenancy-validation).

---

## Optimistic concurrency

`configurationBuilder.AddConcurrencyTokens()`, called in `ConfigureConventions`, marks the `Version` property of every entity that implements `IVersionedEntity` as a concurrency token. EF Core then adds `WHERE Version = @expected` to each update and delete of those entities, and `EfUnitOfWork` turns a conflict into `ConcurrencyException`.

- `Version` is a plain `bigint` column that the unit of work increments. It is not a `rowversion` or PostgreSQL `xmin` column, so it behaves the same on every database. Adding `IVersionedEntity` to an existing entity needs a migration for the new column.
- Forgetting `AddConcurrencyTokens()` can't lose updates silently: a commit that writes an `IVersionedEntity` whose `Version` is not a concurrency token throws `InvalidOperationException` and saves nothing.

The provider-neutral rules are in [Optimistic Concurrency](../RapidRepo/concurrency.md); EF-specific details are under [Concurrency in detail](#concurrency-in-detail).

---

## Change tracking and portability

EF Core tracks loaded entities, so changing one and committing persists the change even without `Update`. Other providers do not, so call `Update` to keep the code portable. Reads track by default; pass `new ReadOptions { Track = false }` for read-only paths.

---

## Edge cases and details

You can skip this section until one of these comes up.

### Transactions in detail

- `ExecuteInTransactionAsync` uses `Database.CreateExecutionStrategy()`. Without it, a strategy that retries on failure would fail with *"The configured execution strategy ... does not support user-initiated transactions"*. Clearing the change tracker before a retry stops the failed attempt's entities from being saved twice.
- If the connection fails while the transaction itself is committing, the database may have committed it even though an error was reported, and the retry then runs the whole transaction again. Make the work safe to repeat where that matters, for example with a unique key that rejects the second insert, or check for it at the start of the delegate. See EF Core's [Transaction commit failure and the idempotency issue](https://learn.microsoft.com/ef/core/miscellaneous/connection-resiliency#transaction-commit-failure-and-the-idempotency-issue).
- Without a retrying strategy, `BeginTransactionAsync` opens a transaction with `Database.BeginTransactionAsync`.
- When joining an open transaction, a requested `isolationLevel` stricter than the open transaction's throws `InvalidOperationException`; the check is skipped when the open transaction's level can't be read.
- Both open their transaction through `BeginTransactionCoreAsync`, so an override of it in your derived unit of work applies to either.
- An `isolationLevel` is passed to `Database.BeginTransactionAsync(isolationLevel)`, which needs a relational provider.
- EF Core InMemory throws on `BeginTransaction` through its `TransactionIgnoredWarning`.

### Inheritance

EF Core only allows query filters on the root of an inheritance hierarchy, so the soft-delete filter is declared on the root and covers every derived type. The root must therefore implement `IDeletableEntity` whenever a type below it does; otherwise `AddSoftDeleteQueryFilters()` throws, rather than leave soft-deleted rows of that type visible.

### Entities with an anonymous filter

EF Core does not allow anonymous and named filters on the same entity type. An entity that already has an anonymous filter when `AddSoftDeleteQueryFilters()` runs gets an anonymous soft-delete filter instead, which replaces the existing one, as in 8.x. A soft-delete filter you declare by hand without a name, such as `HasQueryFilter(e => e.DeletedAt == null)`, is anonymous too. For these entities RapidRepo cannot tell the soft-delete filter apart from the rest, so `IncludeDeleted` bypasses every filter on them, except in a model with tenant entities, where it throws instead (see below).

`IncludeDeleted` never lifts a filter it does not have to. On an entity without the soft-delete filter and without an anonymous filter, for example an entity that is not `IDeletableEntity` but has a named tenant filter, it bypasses nothing.

`AddTenantQueryFilters` never replaces an existing anonymous filter, because that would silently drop your own tenant condition. It throws instead; see [Migrating a hand-written tenant filter](../RapidRepo/multi-tenancy.md#migrating-a-hand-written-tenant-filter).

### `IgnoreAllQueryFilters` and tenant entities

- `EfReadOptions.IgnoreAllQueryFilters` lifts every filter but the tenant filter: on the root, on every tenant entity reached through navigations, and on tenant sets you join into the query.
- The tenant filter lifts itself only while the query *runs* inside a host scope, so an `IQueryable` from `Query()` built in a host scope is filtered by tenant again when it runs after the scope. On a tenant entity, `IgnoreAllQueryFilters` throws outside a host scope.
- In a model with tenant entities, `IgnoreAllQueryFilters` and the anonymous-filter fallback of `IncludeDeleted` throw when an entity the query reads has an anonymous filter, rather than lift the tenant filter with it: EF Core lifts filters for the whole query, including tenant sets joined into it. Only models without tenant entities keep the 8.x fallback. Name the filter (`AddSoftDeleteQueryFilters` does so unless another anonymous filter exists) to read soft-deleted rows of such an entity.
- Without a tenant, the filter matches no rows, and repository reads throw before the query is built.
- `AddTenantQueryFilters` maps `TenantId` as a concurrency token, so updates and deletes are written only `WHERE TenantId` still holds the tenant the commit checked; see [The check holds until the write](../RapidRepo/multi-tenancy.md#the-check-holds-until-the-write).

### Tenancy validation

`TenancyValidator` checks a context's model:

| Check | Why |
|---|---|
| Every tenant entity has the `RapidRepo.Tenant` filter on its hierarchy root. | Otherwise writes would be guarded while reads returned every tenant's rows. |
| No tenant entity has an anonymous filter. | EF Core doesn't allow anonymous and named filters together, and `IncludeDeleted` couldn't lift soft delete alone. |
| The context implements `ITenantDbContext<TTenantKey>`, with the entities' key type. | Neither the filter nor the unit of work could find the tenant. |
| All tenant entities share one key type. | The filter and the stamping would compare different types. |
| A tenant provider is registered (startup only). | The first request would throw. |
| Foreign keys between tenant entities include `TenantId` (ownerships aside). | A warning by default; an error with `RequireTenantScopedForeignKeys`. The commit checks exactly the same foreign keys. |
| The filter registered under `TenantFilterKey` is the one `AddTenantQueryFilters` builds. | A later `HasQueryFilter(ModelBuilderExtensions.TenantFilterKey, e => true)` would silently disable isolation. |

A failure throws one `RapidRepoConfigurationException` (an `InvalidOperationException`) whose `Problems` lists every problem with its fix, as does its message. The check runs:

- **on first use**, once per model, the first time a repository reads or a unit of work commits a tenant entity. It always runs and needs no host;
- **at startup**, through the hosted service `AddRapidRepo` registers when a tenant provider is configured, so `host.StartAsync()` fails;
- **explicitly**, with `serviceProvider.ValidateRapidRepoTenancy()`, or with `TenancyValidator.Validate(context)` in a test, which also returns the warnings.

A context without tenant entities always passes, without any other work.

### Concurrency in detail

- Explicit configuration wins over the convention, so `Property(e => e.Version).IsConcurrencyToken(false)` opts an entity out, and the unit of work then refuses to commit it. Marking the property yourself, for example with `[ConcurrencyCheck]`, also works.
- `EfUnitOfWork` translates `DbUpdateConcurrencyException` into `ConcurrencyException` only when the conflict involves an `IVersionedEntity`, and keeps EF's exception as `InnerException`. EF Core stops at the first conflicting batch, so `Entities` may not list every stale entity.
- Any other `DbUpdateConcurrencyException` is thrown unchanged. Examples are a concurrency token you configured yourself, or an update of a row that no longer exists for an entity without `IVersionedEntity`.
- A relational database saves nothing from a conflicting commit, because `SaveChanges` runs in a transaction. EF Core InMemory has no transactions, so changes written before the conflict stay written there.
- The version covers the entity's own row. Changing only an owned entity, or only a collection of related entities, doesn't update the owner's row, so it doesn't increment the owner's version.

### Finding entities added in the same unit of work

`DeleteById`, `RestoreById` and `HardDeleteById` also find an entity that was added but not yet committed, as long as its key is already final. Like `DbSet.Find`, they check the change tracker without running `DetectChanges` first, so their cost doesn't grow with the number of tracked entities. An entity that is reachable only through a navigation of a tracked entity, and that the tracker has not detected yet, is not found. Add it with `Add` to make it findable.
