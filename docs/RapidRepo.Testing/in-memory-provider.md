# In-memory provider

`RapidRepo.Testing` is a RapidRepo provider that keeps its rows in memory. It runs the same unit-of-work rules as the EF Core provider: audit stamping, soft delete, optimistic concurrency, tenancy and transactions. Use it to unit-test services that depend on `IUnitOfWork` and `IRepository<TEntity, TKey>`, without a database and without EF Core.

The package depends only on `RapidRepo`. It passes the same conformance suite as the EF Core provider.

```bash
dotnet add package RapidRepo.Testing
```

## Contents

- [Testing your services](#testing-your-services)
- [Getting started](#getting-started)
- [Seeding](#seeding)
- [A generated unit of work](#a-generated-unit-of-work)
- [Change tracking](#change-tracking)
- [Transactions](#transactions)
- [Bulk operations](#bulk-operations)
- [Keys](#keys)
- [Tenancy](#tenancy)
- [Portable expressions](#portable-expressions)
- [Custom repositories](#custom-repositories)
- [Copying entities](#copying-entities)
- [Known differences](#known-differences)

---

## Testing your services

| | Mocks of `IRepository` | `RapidRepo.Testing` | EF Core InMemory | SQLite in memory |
|---|---|---|---|---|
| Needs EF Core | No | No | Yes | Yes |
| Audit, soft delete, versions | You stub them | Real | Real | Real |
| Transactions | You stub them | Real, with rollback | Ignored; a failed commit saves part of its changes | Real |
| Optimistic concurrency | You stub it | Real | Real | Real |
| Queries the database couldn't run | Not detected | Rejected by default | Run anyway | Rejected |
| SQL, constraints, collations | No | No | No | SQLite's, not your database's |
| Speed | Fastest | Fast | Fast | Fast |

- Use **mocks** to check that a service calls the repository the way you expect, and nothing more.
- Use **`RapidRepo.Testing`** to check what a service does to the data: what ends up stored, stamped, soft-deleted, or refused with a `ConcurrencyException`.
- Use **SQLite or your real database** for queries written against EF Core directly, mappings, constraints and migrations. Those aren't RapidRepo's contract, so this package can't check them.

---

## Getting started

An `InMemoryStore` holds the rows. Every `InMemoryUnitOfWork<TUserKey>` opened on the same store sees the same committed rows, as connections to one database do:

```csharp
using RapidRepo.Testing;

var store = new InMemoryStore();
store.Seed(new Product { Name = "Mug", Price = 8m });

var unitOfWork = new InMemoryUnitOfWork<Guid>(store, defaultUserKey: Guid.Empty);
var products = unitOfWork.Repository<Product, long>();

var mug = products.GetFirstOrDefault(p => p.Name == "Mug")!;
products.Delete(mug);
await unitOfWork.CommitAsync(userId: adminId);

store.Rows<Product>().Single().DeletedBy.Should().Be(adminId);
```

The constructor takes the same optional arguments as `EfUnitOfWork`: a service provider (for an `ICurrentUserProvider<TUserKey>`, a tenant provider and custom repositories), a `TimeProvider` for the audit clock, and a current-user provider. Dispose the unit of work to roll back a transaction left open.

`Rows<TEntity>()` returns copies of the committed rows, soft-deleted ones and every tenant's included. Use it to check what a test stored.

---

## Seeding

`Seed` stores entities exactly as given: no audit fields are stamped, and a seeded `DeletedAt` makes the row soft-deleted. A missing key is generated and written back to the instance you passed, so the test can use it:

```csharp
var mug = new Product { Name = "Mug" };
store.Seed(mug, new Supplier { Id = 7, Name = "Acme" });

await service.DiscontinueAsync(mug.Id);
```

- The store keeps a copy. Changing `mug` afterwards changes nothing stored.
- A key that is already stored throws `InvalidOperationException`, and nothing from that call is stored.
- Seeding writes the committed rows directly, also while a unit of work has a transaction open, and is visible to units of work opened before it.

---

## A generated unit of work

A service usually depends on your own unit-of-work interface. Declare it with `[GenerateUnitOfWork]` on the interface (see [Generated Unit of Work](../RapidRepo.SourceGenerators/generate-unit-of-work.md)), and the generator can implement it on an in-memory unit of work in the test project:

```csharp
// Application project
[GenerateUnitOfWork(typeof(Product), typeof(Supplier))]
public partial interface IShopUnitOfWork : IUnitOfWork<Guid>;

// Test project
[GenerateUnitOfWork]
public partial class TestShopUnitOfWork(InMemoryStore store, TimeProvider? clock = null)
    : InMemoryUnitOfWork<Guid>(store, Guid.Empty, timeProvider: clock), IShopUnitOfWork;
```

```csharp
[Fact]
public async Task Discontinue_SoftDeletesTheProduct()
{
    var store = new InMemoryStore();
    var mug = new Product { Name = "Mug" };
    store.Seed(mug);
    var clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 9, 0, 0, TimeSpan.Zero));

    await new ProductService(new TestShopUnitOfWork(store, clock)).DiscontinueAsync(mug.Id, adminId);

    var stored = store.Rows<Product>().Single();
    stored.DeletedAt.Should().Be(new DateTime(2026, 1, 1, 9, 0, 0));
    stored.DeletedBy.Should().Be(adminId);
}
```

The test project references `RapidRepo.SourceGenerators` as an analyzer, like the application does.

---

## Change tracking

Reads track the entities they return, as EF Core does with tracking on (`ReadOptions.Track`, which is the default). Change a tracked entity and commit; there is no need to call `Update`:

```csharp
var mug = products.GetById(id)!;
mug.Price = 9m;
await unitOfWork.CommitAsync();   // stored, with ModifiedAt and ModifiedBy
```

- A tracked entity writes only the properties that changed, so two units of work changing different properties of one row don't overwrite each other. `Update` writes the whole row, as it does in EF Core.
- `Delete(new Product { Id = id })` with a stub writes only the deletion marks; the row keeps its other values.
- One unit of work tracks one instance per key. `Update` with a second instance of a tracked key throws `InvalidOperationException`, as in EF Core.
- The key of a stored entity can't change: the commit throws `InvalidOperationException`, as EF Core does.
- The store keeps rows, not object graphs. Entities you read are copies with navigations empty, and a change to a navigation is not stored. Set the foreign key instead.

---

## Transactions

`BeginTransactionAsync` works as with a database: commits inside the transaction are visible to its own unit of work only, until the transaction commits.

```csharp
await using var transaction = await unitOfWork.BeginTransactionAsync();
// ... several CommitAsync calls
await transaction.CommitAsync();
```

- Disposing without committing rolls back. Other units of work's commits in the meantime are kept.
- There are no locks. When the transaction commits, a row it changed that another unit of work changed, deleted or replaced in the meantime makes the commit throw `ConcurrencyException`, versioned or not, and nothing of the transaction is stored.
- A key generated inside a rolled-back transaction is not handed out again, as with an identity column.

---

## Bulk operations

The unit of work's [bulk operations](../RapidRepo/bulk-operations.md) work as with a database: `ExecuteUpdateAsync`, `ExecuteDeleteAsync`, `ExecuteHardDeleteAsync` and `ExecuteRestoreAsync` write the stored rows at once, in the open transaction, if any, and leave the entities the unit of work tracks as they are. Their conditions and computed values follow the [portable expression](#portable-expressions) rules, like reads.

---

## Keys

Missing keys are generated on commit, and on seeding. Keys you set are reserved first, so a generated key never takes one of them, whatever the order. When a commit or a seed fails, the keys it generated are taken back from your entities:

| Key type | Generated as |
|---|---|
| `int`, `long` | 1, 2, 3, … per entity type, after the highest key stored |
| `Guid` | Version 7 (`Guid.CreateVersion7()`) |
| Anything else | Not generated: set the key yourself, or register a generator |

```csharp
var store = new InMemoryStore(options => options.UseKeyGenerator(() => new ShortKeyGenerator()));

public sealed class ShortKeyGenerator : IKeyGenerator<short>
{
    private short _last;

    public short Next() => ++_last;

    public void Observe(short key) => _last = Math.Max(_last, key);   // a key stored as given
}
```

The factory is called once per entity type with that key type. A generator, like a custom `IEntityCloner`, runs while the store is writing, so it must not use the store; if it does, it throws `InvalidOperationException` instead of hanging.

---

## Tenancy

Tenant entities are filtered and checked as with the EF Core provider: reads see the current tenant's rows, and a commit throws `TenantViolationException` when it writes another tenant's row. Give the unit of work a service provider that returns your `ICurrentTenantProvider<TTenantKey>`, or open a `TenantScope<TTenantKey>` in the test.

A commit also refuses a reference to another tenant's row. The store has no foreign keys of its own, so declare the ones to check:

```csharp
var store = new InMemoryStore(options => options.ForeignKey<Payment, Invoice>(p => p.InvoiceId));
```

---

## Portable expressions

A condition the database can't translate fails in production, but runs fine in memory. So by default the store rejects, with `NotSupportedException`, every expression that not every provider is required to translate:

```csharp
products.GetAll(p => IsCheap(p.Price));   // NotSupportedException: the condition is not portable
products.GetAll(p => p.Price < limit);    // fine
```

The rules are in `PortableExpressions` in the core package; [Writing a provider](../RapidRepo/providers.md#conditions-every-provider-must-translate) lists them. In short:

- Conditions: comparisons, `&&`, `||`, `!`, `string.StartsWith` / `EndsWith` / `Contains`, `Contains` on a collection of values, and anything on captured values. As in a database, captured values are evaluated once per query, not once per row.
- Sort keys: a property of the entity itself that holds a single value, such as a number, string, date or enum.
- Selectors: also `new`, arithmetic, `?:`, `??` and string concatenation. Reading a navigation throws, because the store doesn't load it.
- `Includes` throw, for the same reason.

To relax the rules:

```csharp
var store = new InMemoryStore(options =>
{
    options.AllowMethod(typeof(Pricing).GetMethod(nameof(Pricing.IsCheap))!);  // a method your provider translates
    options.StrictSelectors = false;   // selectors run as plain LINQ; Includes are ignored
    options.StrictConditions = false;  // conditions run as plain LINQ
});
```

---

## Custom repositories

A custom repository derives from `InMemoryRepository<TEntity, TKey>`, as an EF Core one derives from `EfRepository<TEntity, TKey>`, and reaches the rows through the specification reads of the base:

```csharp
public sealed class InMemoryProductRepository(InMemorySession session)
    : InMemoryRepository<Product, long>(session), IProductRepository
{
    public IReadOnlyList<Product> GetCheap() => GetAll(p => p.Price < 10m);
}
```

The unit of work resolves it from its service provider, as `EfUnitOfWork` does. Pass `unitOfWork.Session` when you create one by hand.

---

## Copying entities

The store copies entities field by field with `EntityCloner`: values as they are, owned objects and collections of values deeply, navigations not at all. A field it can't copy safely, such as a `StringBuilder` or a collection without a constructor to rebuild it from its items, throws `NotSupportedException`. For those, set `options.Cloner` to your own `IEntityCloner`.

---

## Known differences

The store runs RapidRepo's contract, not your database. It differs from a relational database in these ways:

- **No schema.** Nothing checks column lengths, required columns, unique indexes, or that a foreign key points at a row. Cascade deletes don't happen. Only keys are unique.
- **Strings compare as .NET does:** case-sensitively, where your database may use a case-insensitive collation.
- **Values are stored exactly.** `decimal` and `DateTime` values are not rounded to a column's precision.
- **No navigations.** Rows are stored without related entities, and reads don't load them.
- **No SQL.** Raw SQL, database functions and queries written against `DbContext` can't run here.
- **Transactions are optimistic.** Instead of waiting on a lock, a conflicting transaction fails at commit.

Test those against SQLite or your database. See [Recipes — Testing with a fixed clock](../RapidRepo/recipes.md#testing-with-a-fixed-clock).
