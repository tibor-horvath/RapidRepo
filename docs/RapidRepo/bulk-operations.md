# Bulk Operations

Every write through a repository loads the rows, changes them and commits them. For set-based work, such as "soft-delete every draft older than 30 days", that is slow and uses a lot of memory. The unit of work's bulk operations update or delete every matching row in one statement, without loading any rows, and apply the same rules as `Commit`: soft delete, auditing, the `Version` increment and multi-tenancy. They don't check an expected `Version`; see [What to know](#what-to-know).

They are part of `IUnitOfWork<TUserKey>` and are provider-neutral. Units of work that derive from `EfUnitOfWork<TUserKey>` or `InMemoryUnitOfWork<TUserKey>`, including generated ones, support them without any code change. A provider that doesn't support them throws `NotSupportedException`; see [Implementing it in a provider](#implementing-it-in-a-provider).

| Method | What it does |
|---|---|
| `ExecuteUpdateAsync<TEntity>(condition, setters, userId?, cancellationToken)` | Sets properties on every matching row |
| `ExecuteDeleteAsync<TEntity>(condition, userId?, cancellationToken)` | Deletes as `Delete` does: soft-deletes an `IDeletableEntity`, and removes the row of any other entity |
| `ExecuteHardDeleteAsync<TEntity>(condition, includeDeleted?, cancellationToken)` | Removes the rows permanently |
| `ExecuteRestoreAsync<TEntity>(condition, userId?, cancellationToken)` | Restores soft-deleted rows |

Each method has a synchronous version without the `Async` suffix and returns the number of rows it wrote.

---

## Updating rows

```csharp
var archived = await unitOfWork.ExecuteUpdateAsync<Invoice>(
    i => i.CustomerId == customerId && i.Status == InvoiceStatus.Paid,
    s => s.Set(i => i.Status, InvoiceStatus.Archived)
          .Set(i => i.Note, null));
```

- `Set(property, value)` sets a value. `SetFrom(property, value)` computes it from the row: `s => s.SetFrom(p => p.Price, p => p.Price * 1.1m)`. Every value is read from the row before the update, as in SQL.
- Each property is a direct property of the entity, such as `p => p.Price`, and can be set once. Related entities, nested members and the key (`Id`) can't be set.
- A foreign key to a tenant entity is checked as at commit: setting it to another tenant's row throws `TenantViolationException` and writes nothing. Its new value must be set with `Set`, and every property of a composite key set, so it can be checked first; a value computed with `SetFrom` throws. Inside a host scope nothing is checked.
- The properties RapidRepo manages can't be set: `CreatedAt`, `CreatedBy`, `ModifiedAt`, `ModifiedBy`, `DeletedAt`, `DeletedBy`, `Version` and the tenant key, where the entity has them. The update stamps the audit columns and the version itself, `ExecuteDelete` and `ExecuteRestore` change the deletion marks, and a row can't move between tenants. Setting one throws `ArgumentException` before anything runs.
- At least one property must be set.

`Set` and `SetFrom` have different names so that `Set(i => i.Note, null)` compiles.

---

## Deleting and restoring rows

```csharp
// Soft-deletes the drafts: sets DeletedAt and DeletedBy.
await unitOfWork.ExecuteDeleteAsync<Document>(d => d.IsDraft && d.CreatedAt < cutoff);

// Brings back what was deleted today.
await unitOfWork.ExecuteRestoreAsync<Document>(d => d.DeletedAt >= today);

// Removes rows permanently, including soft-deleted ones.
await unitOfWork.ExecuteHardDeleteAsync<Document>(d => d.CreatedAt < purgeBefore, includeDeleted: true);
```

Unlike EF Core's own `ExecuteDelete`, `ExecuteDeleteAsync` **soft-deletes** an `IDeletableEntity`: the rows stay, and reads leave them out. Use `ExecuteHardDeleteAsync` to remove them. `ExecuteRestoreAsync` throws `InvalidOperationException` for an entity without soft delete, as `Restore` does.

---

## The rules

| Entity | `ExecuteUpdate` | `ExecuteDelete` | `ExecuteHardDelete` | `ExecuteRestore` |
|---|---|---|---|---|
| Any | Sets the properties | Removes the rows | Removes the rows | — |
| `IDeletableEntity` | Skips deleted rows | Sets `DeletedAt` (and `DeletedBy`), skips rows that are already deleted | Skips deleted rows, unless `includeDeleted` | Clears `DeletedAt` and `DeletedBy` of deleted rows; leaves the others alone |
| Not `IDeletableEntity` | — | Removes the rows | Removes the rows | Throws `InvalidOperationException` |
| `IAuditableEntity` | Sets `ModifiedAt` (and `ModifiedBy`) | Sets `ModifiedAt` (and `ModifiedBy`) on a soft delete | — | Sets `ModifiedAt` (and `ModifiedBy`) |
| `IVersionedEntity` | `Version = Version + 1` | `Version = Version + 1` on a soft delete | — | `Version = Version + 1` |
| Foreign key to a tenant entity | Refused when it points at another tenant's row | — | — | — |
| Tenant entity | Current tenant's rows only | Current tenant's rows only | Current tenant's rows only, even with `includeDeleted` | Current tenant's rows only |

- **Time and user.** One timestamp for the whole call, from the unit of work's `TimeProvider`. The user is `userId` when you pass one, otherwise the one from the `ICurrentUserProvider<TUserKey>`, otherwise the default user key, exactly as for `Commit`. [Strict mode](auditing.md#the-current-user) applies too: without a user, a call that would stamp a user column throws `InvalidOperationException`.
- **Tenants.** Without a current tenant, a bulk operation on a tenant entity throws `TenantViolationException` and writes nothing. Inside a tenant override it writes that tenant's rows. Inside a host scope it writes the matching rows of **every** tenant, as a commit there may. See [Multi-Tenancy](multi-tenancy.md).
- **Transactions.** A bulk operation joins the open transaction, if any, and rolls back with it. On its own, it is one statement and so atomic.

---

## What to know

Bulk operations run against the database, not the unit of work:

- **They run immediately**, not at `Commit`. They don't see changes staged in the unit of work and not yet committed.
- **Entities the unit of work already tracks are not refreshed.** A tracked copy keeps the values it was loaded with, and reading the row again through the same unit of work doesn't help: with EF Core, a tracking query returns the instance the context already tracks, stale values included. For an `IVersionedEntity`, committing a change to that copy afterwards throws `ConcurrencyException`, because the bulk operation incremented `Version`. For an entity without a version, it **overwrites** what the bulk operation wrote. Run bulk operations before you load the entities they touch; otherwise reload them explicitly (with EF Core, `DbContext.Entry(entity).Reload()`), or make further changes in a new unit of work with its own context.
- **They don't check an expected `Version`.** A commit refuses to update a row whose `Version` changed since it was read; a bulk operation updates every matching row, whatever its `Version`. To get the same check, put the expected version in the condition and compare the returned count: `ExecuteUpdateAsync<Invoice>(i => i.Id == id && i.Version == expected, …)` returns `0` when another writer got there first.
- **EF Core `SaveChanges` interceptors don't run** for them, because EF Core's `ExecuteUpdate` and `ExecuteDelete` don't call `SaveChanges`.
- **EF Core InMemory can't run them.** The EF Core InMemory database doesn't support set-based statements; use SQLite or [RapidRepo.Testing](../RapidRepo.Testing/in-memory-provider.md) in tests.

---

## Implementing it in a provider

Bulk operations are optional: without an override, they throw `NotSupportedException`, so a provider compiles and passes the rest of the conformance suite without them. `UnitOfWorkBase<TUserKey>` applies every rule above and hands the provider a plan that only needs translating:

| Member | Responsibility |
|---|---|
| `ExecuteBulkUpdateCore(BulkUpdatePlan<TEntity>)` / `ExecuteBulkUpdateCoreAsync` | Run `UPDATE … SET plan.Assignments WHERE plan.Condition` and return the number of rows. Read each assignment through `Accept(IPropertyAssignmentVisitor<TEntity>)`, which passes the property and value lambdas typed |
| `ExecuteBulkDeleteCore(BulkDeletePlan<TEntity>)` / `ExecuteBulkDeleteCoreAsync` | Run `DELETE … WHERE plan.Condition` and return the number of rows |

- `plan.Condition` is complete: the caller's condition, the soft-delete condition and the current tenant. Don't add soft-delete conditions of your own, and keep your tenant filter, if you have one.
- When `plan.IncludeDeleted` is set, lift your soft-delete filter, and only that, so the plan can reach deleted rows.
- Values are captured, not inlined, so a SQL provider sends them as parameters.
- Write in the open transaction, if any. The async hooks fall back to the sync ones if you don't override them.

`BulkWriteConformanceTests` and, for tenancy, `TenantBulkWriteConformanceTests` check the rules. See [Writing a provider](providers.md).
