# RapidRepo.Testing

An in-memory provider for [RapidRepo](https://www.nuget.org/packages/RapidRepo), for unit-testing services that depend on `IUnitOfWork` and `IRepository<TEntity, TKey>`. It needs no database and no EF Core. It runs the same rules as the EF Core provider: audit stamping, soft delete, optimistic concurrency, tenancy and transactions. It passes the same conformance suite.

## Installation

```bash
dotnet add package RapidRepo.Testing
```

## Usage

Implement your unit-of-work interface in memory with `RapidRepo.SourceGenerators`:

```csharp
[GenerateUnitOfWork]
public partial class TestShopUnitOfWork(InMemoryStore store, TimeProvider? clock = null)
    : InMemoryUnitOfWork<Guid>(store, Guid.Empty, timeProvider: clock), IShopUnitOfWork;
```

Then test a service that depends on `IShopUnitOfWork`:

```csharp
var store = new InMemoryStore();
var mug = new Product { Name = "Mug", Price = 8m };
store.Seed(mug);                                   // stored as given; the generated key is written back

await new ProductService(new TestShopUnitOfWork(store, clock)).DiscontinueAsync(mug.Id, adminId);

store.Rows<Product>().Single().DeletedBy.Should().Be(adminId);
```

- Reads track changes as EF Core does, and a commit writes only what changed.
- Transactions roll back, and fail at commit on a conflicting change.
- Keys are generated for `int`, `long` and `Guid`; register an `IKeyGenerator<TKey>` for others.
- By default, conditions, sort keys and selectors that not every provider can translate throw `NotSupportedException`, so a query that would fail against the database fails in the test too.

## Documentation

- [In-memory provider guide](https://github.com/tibor-horvath/RapidRepo/blob/master/docs/RapidRepo.Testing/in-memory-provider.md), including the known differences from a database
- [RapidRepo documentation](https://github.com/tibor-horvath/RapidRepo#documentation)

Source and issues: [github.com/tibor-horvath/RapidRepo](https://github.com/tibor-horvath/RapidRepo). Licensed under MIT.
