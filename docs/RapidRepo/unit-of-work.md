# Unit of Work

The Unit of Work groups repositories that share one set of staged changes, commits them together, and stamps [audit fields](auditing.md). The contract, `IUnitOfWork<TUserKey>`, and the audit rules are provider-neutral; a provider supplies the implementation, for example `EfUnitOfWork<TUserKey>` in [RapidRepo.EntityFrameworkCore](../RapidRepo.EntityFrameworkCore/entity-framework-core.md#unit-of-work).

---

## Define the interface

```csharp
public interface IAppUnitOfWork : IUnitOfWork<Guid>
{
    IProductRepository Products { get; }
}
```

`TUserKey` is the type of the user recorded in audit fields, and must be a value type (`Guid`, `long`, `int`, …).

---

## Implement the class

Derive from your provider's unit of work and pass it the `UnitOfWorkDependencies<TUserKey>` that `AddRapidRepo` registers. With EF Core:

```csharp
public class AppUnitOfWork : EfUnitOfWork<Guid>, IAppUnitOfWork
{
    public IProductRepository Products { get; }

    public AppUnitOfWork(AppDbContext dbContext, IProductRepository productRepository, UnitOfWorkDependencies<Guid> dependencies)
        : base(dbContext, dependencies)
    {
        Products = productRepository ?? throw new ArgumentNullException(nameof(productRepository));
    }
}
```

The dependencies hold everything a unit of work needs besides its data source:

| Property | Default |
|---|---|
| `DefaultUserKey` | `default(TUserKey)`. Recorded when a commit names no user |
| `TimeProvider` | The one registered in the container, otherwise `TimeProvider.System`. The clock for audit times |
| `CurrentUserProvider` | The [current-user provider](auditing.md#the-current-user) registered in `AddRapidRepo`, if any |
| `CurrentUserOptions` | The `RequireCurrentUser` setting registered in `AddRapidRepo`, otherwise off |
| `Services` | The container's services. `ResolveRepository<TRepo>()` and the default tenant source read them |

Change one for your unit of work with a `with` expression, for example `base(dbContext, dependencies with { DefaultUserKey = SystemUserId })`. Without a container, create them with an object initializer: `new UnitOfWorkDependencies<Guid> { DefaultUserKey = SystemUserId }`.

> Before 10.2, a unit of work passed the default user key and its `IServiceProvider` to the base: `base(dbContext, Guid.Empty, services)`. Those constructors still work but are obsolete, and 11.0 removes them.

The repositories must share the unit of work's changes. With EF Core, that means they use the same `DbContext` instance, which is what a scoped DI registration gives you.

---

## Repository factory (GetRepository)

Instead of injecting each repository through the constructor, use the `GetRepository<TEntity, TKey>()` factory method that every unit of work inherits from `UnitOfWorkBase<TUserKey>`. It returns the provider's generic repository, bound to the unit of work:

```csharp
public class AppUnitOfWork : EfUnitOfWork<Guid>
{
    public AppUnitOfWork(AppDbContext dbContext, UnitOfWorkDependencies<Guid> dependencies) : base(dbContext, dependencies) { }

    public IRepository<Employee, int> Employees => GetRepository<Employee, int>();
    public IRepository<Product, long> Products  => GetRepository<Product, long>();
}
```

`ResolveRepository<TRepo>()` does the same for custom repository interfaces, resolving them from the `Services` of the dependencies passed to the constructor.

---

## Source generator (zero-boilerplate)

`RapidRepo.SourceGenerators` writes those properties for you. Add `[GenerateUnitOfWork(typeof(AppDbContext))]`, or pass entity types, to a `partial` class. See [RapidRepo.SourceGenerators — Unit of Work](../RapidRepo.SourceGenerators/generate-unit-of-work.md).

---

## Committing changes

Stage changes through the repositories, then persist them in a single call:

```csharp
await unitOfWork.CommitAsync();   // async (preferred)
unitOfWork.Commit();              // sync
```

At commit the unit of work:

- stamps the audit fields, with the user passed to `Commit`, else the one from an `ICurrentUserProvider<TUserKey>`, else its default user key. See [Auditing](auditing.md), including [the current user](auditing.md#the-current-user) and [controlling the clock](auditing.md#controlling-the-clock);
- applies the [tenant rules](multi-tenancy.md#commits) to every [tenant entity](multi-tenancy.md): stamps new rows with the current tenant, and throws `TenantViolationException`, before writing anything, when a change would touch another tenant's row or runs without a tenant;
- checks `Version` on every update and hard delete of a [versioned entity](concurrency.md), and throws `ConcurrencyException` on a conflict. Updates, soft deletes and restores also increment `Version`; inserts keep the `Version` they are given, and hard deletes don't change it;
- persists every staged change.

```csharp
await unitOfWork.CommitAsync(userId: currentUserId);
```

Each commit is its own transaction. To make several commits succeed or fail together, run them in `ExecuteInTransactionAsync`; see [Transactions](transactions.md).

To update or delete many rows without loading them, use the bulk operations (`ExecuteUpdateAsync`, `ExecuteDeleteAsync`, `ExecuteHardDeleteAsync`, `ExecuteRestoreAsync`). They run at once and apply the commit's soft-delete, audit, version-increment and tenant rules, but don't check an expected `Version`; see [Bulk Operations](bulk-operations.md).

---

## Disposal

A unit of work does not own the provider's resources it was given. `EfUnitOfWork` never disposes its `DbContext`; the DI container, or whoever created the context, does.
