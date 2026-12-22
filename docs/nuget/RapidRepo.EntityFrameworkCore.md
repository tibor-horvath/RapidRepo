# RapidRepo.EntityFrameworkCore

The Entity Framework Core provider for [RapidRepo](https://www.nuget.org/packages/RapidRepo): repositories and a Unit of Work that implement the RapidRepo contracts on top of a `DbContext`, plus `UseEntityFrameworkCore<TContext>()` for dependency injection.

## Installation

```bash
dotnet add package RapidRepo.EntityFrameworkCore
```

This brings in `RapidRepo` (entities and contracts) and `RapidRepo.Extensions.DependencyInjection` (`AddRapidRepo`). Targets .NET 10 (EF Core 10) and .NET 11 (EF Core 11).

## Quick start

```csharp
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.AddSoftDeleteQueryFilters();   // named filter "RapidRepo.SoftDelete"
}

public class ProductRepository(AppDbContext db) : EfRepository<Product, long>(db), IProductRepository;

public class AppUnitOfWork(AppDbContext db, IProductRepository products, UnitOfWorkDependencies<Guid> dependencies)
    : EfUnitOfWork<Guid>(db, dependencies), IAppUnitOfWork
{
    public IProductRepository Products { get; } = products;
}

builder.Services.AddRapidRepo(options =>
{
    options.UseEntityFrameworkCore<AppDbContext>();
    options.ScanAssembliesContaining<ProductRepository>();
    options.RegisterGenericRepositories = true;
    options.UseUnitOfWork<AppUnitOfWork>();
});
```

Includes and tracking are provider-neutral, so they need no EF Core reference where you read; the provider translates them into `Include` / `ThenInclude`. EF Core specific hints, such as split queries, go through `EfReadOptions<TEntity>`, which derives from `ReadOptions<TEntity>`:

```csharp
var products = await repo.GetAllAsync(
    spec => spec.Where(p => p.IsActive).OrderBy(p => p.Name),
    new ReadOptions<Product> { Includes = Includes<Product>.Of(p => p.Category), Track = false });

var orders = await orderRepo.GetAllAsync(
    options: new EfReadOptions<Order> { Includes = Includes<Order>.Of(o => o.Lines), SplitQuery = true });
```

## Types

- `EfRepository<TEntity, TId>`: a full repository over `DbContext.Set<TEntity>()`. Derive from it for custom repositories.
- `EfRepository<TEntity, TId, TContext>`: the same, bound to a specific `DbContext` type.
- `EfReadOnlyRepository<TEntity, TId>` / `EfWriteRepository<TEntity, TId>`: read-only and write-only bases.
- `EfUnitOfWork<TUserKey>`: stamps audit fields and saves the `DbContext`. It never disposes the context.
- `EfReadOptions<TEntity>`: split queries, bypassing all query filters, and EF Core `Include` queries, on top of the provider-neutral `Includes` and `Track` of `ReadOptions<TEntity>`.
- `IEfRepository<TEntity, TId>` / `IEfReadOnlyRepository<TEntity, TId>`: the contracts plus `Query()`, which returns an `IQueryable<TEntity>`.
- `ModelBuilder.AddSoftDeleteQueryFilters()`: excludes soft-deleted rows by default, as a named filter, so `ReadOptions.IncludeDeleted` bypasses soft delete only and leaves other named filters, such as a tenant filter, in force.
- `ModelBuilder.AddTenantQueryFilters(this)` and `ITenantDbContext<TTenantKey>`: isolate `ITenantEntity` rows per tenant with a named `RapidRepo.Tenant` filter. `TenancyValidator` checks the model at startup, on first use, or in a test.
- `ModelConfigurationBuilder.AddConcurrencyTokens()`: marks `IVersionedEntity.Version` as a concurrency token, for optimistic concurrency.
- `UseEntityFrameworkCore<TContext>()` / `UseEntityFrameworkCore()`: the provider for `AddRapidRepo`. It registers the `DbContext` forwarder and generic repositories per `DbSet`.

10.0 removed the read overloads that took an `orderBy`, or a `selector` with a `condition`, and `EfReadOptions.OrderBy`, in favour of specifications, and the obsolete 8.x class names such as `Repository<,>` and `UnitOfWork<>`. See [Migrating from 9.x to 10.0](https://github.com/tibor-horvath/RapidRepo/blob/master/docs/migration/9.x-to-10.0.md).

## Documentation

- [EF Core guide](https://github.com/tibor-horvath/RapidRepo/blob/master/docs/RapidRepo.EntityFrameworkCore/entity-framework-core.md)
- [EF Core registration](https://github.com/tibor-horvath/RapidRepo/blob/master/docs/RapidRepo.EntityFrameworkCore/ef-core-registration.md)
- [Migrating from 8.x to 9.0](https://github.com/tibor-horvath/RapidRepo/blob/master/docs/migration/8.x-to-9.0.md)
- [Migrating from 9.x to 10.0](https://github.com/tibor-horvath/RapidRepo/blob/master/docs/migration/9.x-to-10.0.md) (in progress)
- [RapidRepo documentation](https://github.com/tibor-horvath/RapidRepo#documentation)

Source and issues: [github.com/tibor-horvath/RapidRepo](https://github.com/tibor-horvath/RapidRepo). Licensed under MIT.
