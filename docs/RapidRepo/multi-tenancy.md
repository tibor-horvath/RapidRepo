# Multi-Tenancy

Row-level tenant isolation: many tenants share one database and one schema, and every row of a tenant entity carries a `TenantId`. RapidRepo stamps it on insert, filters reads to the current tenant, and refuses commits that would touch another tenant's row. When there is no tenant, it throws instead of returning everyone's data.

Database-per-tenant and schema-per-tenant are out of scope. So is working out the tenant from the request: that is your `ICurrentTenantProvider`.

---

## Quick start

**1. Mark the entity.** Leave `TenantId` unset; the unit of work stamps it.

```csharp
using RapidRepo.Entities;              // BaseAuditableDeletableEntity
using RapidRepo.Entities.Interfaces;   // ITenantEntity<TTenantKey>

public class Invoice : BaseAuditableDeletableEntity<int, Guid>, ITenantEntity<Guid>
{
    public Guid TenantId { get; set; }
    public string Number { get; set; } = string.Empty;
    public DateTime? PaidAt { get; set; }
}
```

**2. Say where the tenant comes from.**

```csharp
using RapidRepo.Tenancy;   // ICurrentTenantProvider<TTenantKey>

public sealed class ClaimsTenantProvider(IHttpContextAccessor http) : ICurrentTenantProvider<Guid>
{
    public Guid GetCurrentTenantId() =>
        Guid.TryParse(http.HttpContext?.User.FindFirst("tenant_id")?.Value, out var id) ? id : Guid.Empty;
}
```

**3. Let the context filter by tenant.** With EF Core:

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

**4. Register it.**

```csharp
builder.Services.AddRapidRepo(options =>
{
    options.UseEntityFrameworkCore<AppDbContext>();
    options.UseCurrentTenantProvider<ClaimsTenantProvider, Guid>();
    // or: options.UseCurrentTenant<Guid>(sp => /* read a claim or header */);
});
```

Reads of `Invoice` now return only the current tenant's rows, new invoices get the current tenant, and a commit that would touch another tenant's row throws `TenantViolationException`. The app also refuses to start if the model is misconfigured; see [Validation](#validation).

Two things to do next:

- **Code without a request**, such as background jobs, seeding and migrations, has no tenant and throws until you open a [scope](#scopes).
- **Map `TenantViolationException`** to HTTP 404 (or 403). Retrying doesn't help. See [Recipes — Mapping RapidRepo exceptions](recipes.md#mapping-rapidrepo-exceptions-to-http-responses).

---

## Naming the tenant key

An entity that already has an ownership column under a domain name, such as `HouseholdId` or `CompanyId`, can keep it. The tenant key is the property marked with `[TenantKey]`, and its type is the tenant key type. `ITenantEntity<TTenantKey>` is only a ready-made interface whose `TenantId` carries the attribute.

To declare the key once for every entity, put the attribute on an interface of your own:

```csharp
using RapidRepo.Attributes;   // TenantKeyAttribute

public interface IHouseholdOwned
{
    [TenantKey]
    Guid HouseholdId { get; set; }
}

public class Chore : BaseAuditableDeletableEntity<int, Guid>, IHouseholdOwned
{
    public Guid HouseholdId { get; set; }
    public string Title { get; set; } = string.Empty;
}
```

The compiler then makes every household-owned entity declare `HouseholdId`, and your code can use `IHouseholdOwned` as a marker. For a single entity, the attribute can also go on the entity's own property: `[TenantKey] public Guid HouseholdId { get; set; }`.

The entity gets every rule on this page: the read filter, stamping, the update and delete guard, the concurrency token and the relationship check. Queries keep the domain name, such as `Where(c => c.HouseholdId == id)`. Wherever this page says `TenantId`, it means the entity's tenant key.

- An entity has exactly one tenant key, on the class or on one of its interfaces, with a public getter and setter. An interface key is implemented with a public property of the same name: EF Core can't map an explicit implementation. The key can't be a nullable value type such as `Guid?`: an unset key is its default value, which the commit stamps. An `ITenantEntity<TTenantKey>` already has `TenantId` as its key, so don't mark another property there.
- The key's type must be the context's tenant key type, as for `TenantId`.
- Entities with different key names can share one model and refer to each other. A composite foreign key maps the dependent's key to the principal's, such as `(HouseholdId, InvoiceId)` to `(TenantId, Id)`.
- Two keys, an explicitly implemented key, a nullable key, or a key of another type than the context's is an error with a message that names the problem. When `OnModelCreating` calls `AddTenantQueryFilters`, it stops the model from building; otherwise, the [tenancy validation](#validation) reports it when it checks the built model.

> **One attribute can isolate many tables.** Every entity that implements a key interface becomes a tenant entity: filtered, stamped and guarded. Adding `[TenantKey]` to an interface many entities already implement changes what each of those tables returns, so review which entities implement it. The model lists them, and `TenancyValidator` checks each one.

---

## The current tenant

- The tenant provider is asked on every read and once per commit, but never while a [tenant override](#acting-as-one-tenant) is open.
- **"No tenant"** is `null`, or the default value of a value-type key (`Guid.Empty`, `0`). C# can't express a nullable `TTenantKey?` for a generic value type, so the default value doubles as "none". Don't use it as a real tenant.
- An empty string is never a tenant: a tenant provider that returns one, or an entity added with one, is an error.
- The tenant key can be any type: a `Guid`, an `int`, or a `string` slug.

With EF Core, the context delegates to the tenant provider through `ITenantDbContext<TTenantKey>`; see [EF Core — Tenant query filters](../RapidRepo.EntityFrameworkCore/entity-framework-core.md#tenant-query-filters).

---

## Rules

### Reads

- Reads of tenant entities return only the current tenant's rows.
- With no current tenant (and no scope), reading a tenant entity throws `TenantViolationException` instead of returning unfiltered rows.
- `ReadOptions.IncludeDeleted` lifts only the soft-delete filter, never the tenant filter. With EF Core, `IgnoreAllQueryFilters` doesn't lift it either; see [EF Core — Tenant query filters](../RapidRepo.EntityFrameworkCore/entity-framework-core.md#tenant-query-filters).
- Lookups by id for writes (`DeleteById`, `RestoreById`, `HardDeleteById`) go through the tenant filter, so another tenant's id behaves like a missing id.

### Commits

The current tenant is resolved once per commit. Every tenant entity in the commit is checked, including entities reached through navigations, before anything is written:

| Change | Rule |
|---|---|
| Added | An unset `TenantId` gets the current tenant. A `TenantId` set to a different tenant throws. |
| Updated, soft-deleted, restored, hard-deleted | The tenant **stored in the database** must be the current tenant. Otherwise the commit throws. |
| `TenantId` changed | Throws: a row cannot move between tenants through the repository. |
| A foreign key set on add, or changed by an update, points at another tenant's row | Throws, for any entity. See [Relationships](#relationships). |
| No current tenant, no scope | Throws `TenantViolationException`. |
| Inside a host scope | The rules are skipped. An added entity must have its `TenantId` set. |

A commit that breaks a rule writes nothing. Checking the *stored* tenant is what stops a forged request body; see [Why commits check the stored tenant](#why-commits-check-the-stored-tenant).

### Relationships

A commit refuses a foreign key that points at another tenant's row. Without it, a request body such as `{ "invoiceId": 42 }` could link the caller's row to another tenant's invoice: the database would accept it, because the invoice exists.

The error doesn't say whether the referenced row exists, so map it to the same response as a missing reference (usually 400 or 404). To have the database enforce the rule as well, including for writes that bypass RapidRepo, put `TenantId` in the foreign key:

```csharp
modelBuilder.Entity<Invoice>().HasAlternateKey(i => new { i.TenantId, i.Id });
modelBuilder.Entity<InvoiceLine>()
    .HasOne<Invoice>().WithMany()
    .HasForeignKey(l => new { l.TenantId, l.InvoiceId })
    .HasPrincipalKey(i => new { i.TenantId, i.Id });
```

What the check covers and skips, and what it costs, is under [Relationship check details](#relationship-check-details).

---

## Scopes

Code without a request tenant, such as a background job, seeding or a migration, opens an explicit scope. Scopes flow with `async` calls, nest, and restore the previous scope when disposed.

### Acting as one tenant

```csharp
using RapidRepo.Tenancy;   // ITenantScope<TTenantKey>

public sealed class InvoiceReminderJob(ITenantScope<Guid> tenantScope, IAppUnitOfWork unitOfWork)
{
    public async Task RunAsync(Guid tenantId)
    {
        using (tenantScope.Override(tenantId))
        {
            var unpaid = await unitOfWork.Invoices.GetAllAsync(i => i.PaidAt == null);
            // reads and commits act as tenantId
        }
    }
}
```

An override takes precedence over the tenant provider, which isn't asked at all while it is open. A tenant provider that reads the current request may therefore assume there is one. For a job over many tenants, see [Recipes — A nightly job over every tenant](recipes.md#a-nightly-job-over-every-tenant).

### Acting across tenants

```csharp
using RapidRepo.Tenancy.Host;   // ITenantHostScope

public sealed class TenantReportJob(ITenantHostScope hostScope, IAppUnitOfWork unitOfWork)
{
    public async Task<long> CountInvoicesAsync()
    {
        using (hostScope.BeginHostScope())
        {
            // every tenant's rows; commits skip the tenant rules
            return await unitOfWork.Invoices.CountAsync();
        }
    }
}
```

Every host scope is logged at Information level with its caller (file, member, line), and tags the current `Activity` with `rapidrepo.tenant.host_scope = true`, so host access shows up in traces. To restrict host scopes, register an `ITenantHostScopePolicy`; without one, they are allowed:

```csharp
// Deny host scopes inside HTTP requests.
public sealed class NoHostScopeInRequests(IHttpContextAccessor http) : ITenantHostScopePolicy
{
    public bool IsAllowed(TenantHostScopeRequest request) => http.HttpContext is null;
}

builder.Services.AddSingleton<ITenantHostScopePolicy, NoHostScopeInRequests>();
```

Without dependency injection, create the scopes directly: `new TenantScope<Guid>()` and `new TenantHostScope(policy)`. These don't log.

---

## Validation

A misconfiguration fails when the app starts, not the first time a code path touches an entity. When a tenant provider is configured, `AddRapidRepo` runs the persistence provider's tenancy validation (for EF Core, the [model checks](../RapidRepo.EntityFrameworkCore/entity-framework-core.md#tenancy-validation)) in a hosted service, so `host.StartAsync()` fails. Apps without a host, and tests, call it themselves:

```csharp
try
{
    serviceProvider.ValidateRapidRepoTenancy();
}
catch (RapidRepoConfigurationException exception)
{
    foreach (var problem in exception.Problems)   // every problem, not only the first
        logger.LogCritical("{Problem}", problem);
    throw;
}
```

The validation also runs on first use, the first time a tenant entity of a model is read or committed. `options.ValidateTenancyOnStartup = false` turns off only the hosted service.

---

## What is not guarded

- **Raw SQL** (`FromSql`, `ExecuteSql`) and any other client of the database.
- **Bulk updates outside the unit of work.** The unit of work's [bulk operations](bulk-operations.md) apply the tenant rules: outside a host scope they require a current tenant, throw without one, write only that tenant's rows, and refuse a foreign key to another tenant's row; inside a host scope they need no tenant and write the matching rows of every tenant. They always refuse to set `TenantId`. EF Core's own `ExecuteUpdate` and `ExecuteDelete` on the `DbContext` stay scoped to the current tenant, because they honour query filters, but bypass stamping and the `TenantId` guard, so never set `TenantId` in them.
- **Unique indexes.** With a global unique index, a unique-violation error tells tenant B that tenant A's value exists. Include `TenantId` in unique indexes.
- **String tenant keys that differ only in case.** The database compares `TenantId` with its collation, which is case-insensitive by default on SQL Server, while the commit compares tenant keys exactly. Two tenants `acme` and `ACME` would share rows in reads. Use one canonical form for string tenant keys (or a `Guid`), or give the `TenantId` column a case-sensitive collation.

For enforcement that also covers these, add database row-level security (SQL Server RLS with `SESSION_CONTEXT`, PostgreSQL RLS with `current_setting`) as defence in depth.

---

## Edge cases and details

You can skip this section until one of these comes up.

### Design principles

1. **Fail closed.** No current tenant means an error, never unfiltered data. Cross-tenant access happens only inside an explicit scope.
2. **Trust the database, not the caller.** The tenant of an existing row is read from the store, never taken from the entity instance the caller passed in.
3. **Every write path is either guarded or documented as unguarded.** See [What is not guarded](#what-is-not-guarded).

> **Coming from ABP?** ABP treats "no tenant" as the host and returns host-owned rows without an error. RapidRepo fails closed instead: "no tenant" is an error, and the host is only ever an explicit scope.

### Why commits check the stored tenant

`Update(entity)` accepts an instance the repository never loaded, such as one built from a request body. Its `TenantId` proves nothing: a caller of tenant B can send `{ Id: <tenant A's id>, TenantId: B }`. So before writing, the unit of work reads the stored `TenantId` of every updated or deleted tenant entity, with one query per entity type, and compares that. This check is always on.

### The check holds until the write

With EF Core, `AddTenantQueryFilters` maps `TenantId` as a concurrency token, so each `UPDATE` and `DELETE` of a tenant entity also matches `WHERE TenantId = <the tenant just checked>`; in a host scope, the tenant stored in the row when the commit starts. If another writer moves the row to another tenant between the check and the write, nothing is written and EF Core throws a `DbUpdateConcurrencyException`, as for a row that no longer exists. This works for entities without a `Version` too, and needs no schema change.

### Relationship check details

The check covers:

- every foreign key of an **added** entity, and every foreign key an **update** changes (an `Update` of an untracked instance changes them all);
- entities that are not tenant entities themselves, such as a link table between two tenant entities. Without a current tenant, a commit that sets such a reference throws, like any other tenant write;
- rows of the other tenant that are soft-deleted.

It skips references to rows added in the same commit, which get the current tenant anyway, foreign keys of a tenant entity that map its `TenantId` to the principal's `TenantId`, and everything inside a host scope. Only tenant-entity dependents are exempt: on an entity that is not a tenant entity, such as a link table, nothing stamps or checks `TenantId`, so a composite key does not keep the reference within the current tenant, and the commit still checks it.

The check costs one query per referenced entity type, and only in commits that set or change such a reference. The composite-key pattern above removes it for that key.

The EF Core validation warns about every foreign key between tenant entities that doesn't map `TenantId` to the principal's `TenantId` (ownerships aside: an owned type always belongs to its owner's tenant). To make the warning an error, use `AddTenantQueryFilters(this, o => o.RequireTenantScopedForeignKeys = true)`.

### Host scopes

- `ITenantHostScope` lives in its own namespace, `RapidRepo.Tenancy.Host`, so request-handling code can be kept from using it with an analyzer or an architecture test.
- A host scope applies while a query *runs*, not while it is built. With EF Core, an `IQueryable` built in a host scope (for example by `Query()`) and run after it is filtered by tenant again.
- With EF Core, `EfReadOptions.IgnoreAllQueryFilters` on a tenant entity throws outside a host scope.

### Inheritance

In an inheritance hierarchy, declare the tenant key on the root type, through `ITenantEntity<TTenantKey>`, your own key interface, or a `[TenantKey]` property, as for [soft delete](soft-delete.md#inheritance).

---

## Migrating a hand-written tenant filter

Applications that already have a `TenantId` and their own `HasQueryFilter(e => e.TenantId == ...)`:

1. Implement `ITenantEntity<TTenantKey>`. The existing `TenantId` property satisfies it. If the column has another name, mark it with `[TenantKey]` instead, on the entity or on an interface of your own; see [Naming the tenant key](#naming-the-tenant-key).
2. Remove the tenant condition from the existing filter. If the filter has other conditions, make it a named filter (`HasQueryFilter("MyFilter", ...)`). `AddTenantQueryFilters` refuses to replace an anonymous filter.
3. Implement `ITenantDbContext<TTenantKey>` on the context, call `modelBuilder.AddTenantQueryFilters(this)`, and register a tenant provider.
4. Wrap background jobs, seeding and admin paths that run without a tenant in `Override(...)` or `BeginHostScope()`. **Until you do, they throw.**
5. Remove manual `TenantId` assignment before save. It still works, as long as it matches the current tenant.
