# Querying

Specifications, filtering, sorting, projection, paging and bulk writes. These patterns use only the provider-neutral contract; [API Reference](api-reference.md) lists every method and parameter. For EF Core specifics (eager loading, tracking, split queries, `IQueryable`, query filters), see [EF Core](../RapidRepo.EntityFrameworkCore/entity-framework-core.md).

---

## Specifications

A `Specification<TEntity>` describes *what* to read: which entities (its criteria) and in which order. Every query that returns, counts or checks a set of entities takes one: `Any`, `Count`, `GetFirst(OrDefault)`, `GetSingle(OrDefault)`, `GetAll` and `GetAllPaged`, each with an async version.

```csharp
var expensive = Specification<Product>
    .Where(p => p.IsActive && p.Price > 10m)
    .OrderByDescending(p => p.Price)
    .ThenBy(p => p.Name);

var products = await unitOfWork.Products.GetAllAsync(expensive);
var count = await unitOfWork.Products.CountAsync(expensive);
```

Criteria are expression trees, which is what lets each provider translate them for its store. *How* to read (soft delete, and provider hints such as tracking and includes) stays in `ReadOptions`, and paging stays a method argument, so the same specification works for every read.

A simple filter doesn't need one: condition-only calls such as `GetAll(p => p.IsActive)`, `Count(p => p.IsActive)` or `GetAllPaged(p => p.IsActive, pageIndex: 2)` take the condition directly, and `GetAll()` reads every entity. Anything with an order, and any projection that also filters, uses a specification.

### Letting the repository supply the entity type

`Specification<Product>.Where(...)` names the entity type, although the repository already knows it. Every read that takes a specification also takes a lambda that builds one from a `SpecificationBuilder<TEntity>`, so the type comes from the repository. This is the shortest way to write an ordered or projected query:

```csharp
var products = await unitOfWork.Products.GetAllAsync(
    spec => spec.Where(p => p.IsActive).OrderBy(p => p.Name));

var summaries = await unitOfWork.Products.GetAllPagedAsync(
    spec => spec.OrderByDescending(p => p.Price).Select(p => new ProductSummary(p.Id, p.Name, p.Price)),
    pageIndex: 2);
```

The builder only starts the specification, with `Where`, `OrderBy`, `OrderByDescending` or `All()`; the rest of the chain (`And`, `Or`, `ThenBy`, `Select`, …) is the ordinary `Specification<TEntity>` API. The lambda runs once per read, and the provider receives a plain specification, so both forms translate the same way. Named specifications don't need it, since `new ActiveProductsIn(categoryId)` already fixes the type.

`GetAll(p => p.IsActive)` and `GetAll(spec => spec.Where(...))` are both single-lambda calls; the compiler picks the overload whose lambda body compiles. That is ambiguous (`CS0121`) only when the body fits both: when the entity itself has a member called `Where`, `OrderBy`, `OrderByDescending` or `All` that fits the call and returns `bool`, or when the body is just `default`, as in `GetAll(p => default)`. For such a call, name the parameter (`GetAll(condition: a => a.All())`, `GetAll(condition: p => default)`), type the lambda (`(SpecificationBuilder<Archive> spec) => spec.All()`), or pass `Specification<Archive>.Where(...)`.

### Naming and reusing a query

Derive from `Specification<TEntity>` to give a query a name and reuse it across call sites:

```csharp
public sealed class ActiveProductsIn(long categoryId) : Specification<Product>(
    p => p.CategoryId == categoryId && p.IsActive,
    SortOrder<Product>.By(p => p.Name));

var page = await unitOfWork.Products.GetAllPagedAsync(new ActiveProductsIn(categoryId), pageIndex: 2);
var any = await unitOfWork.Products.AnyAsync(new ActiveProductsIn(categoryId));
```

### Combining specifications

`And`, `Or` and `Not`, or the `&`, `|` and `!` operators, combine specifications into one expression. The lambda parameters are rebound, so the result translates wherever the parts do:

```csharp
var discounted = Specification<Product>.Where(p => p.Discount > 0);
var clearance = Specification<Product>.Where(p => p.IsClearance);

var deals = await unitOfWork.Products.GetAllAsync(
    (discounted | clearance) & !Specification<Product>.Where(p => p.IsArchived));
```

The combined specification keeps the left operand's order, or takes the right one's when the left has none. Specifications are immutable: every method returns a new one.

---

## Projecting to a DTO

`Select` turns a specification into a `Specification<TEntity, TResult>` that projects each entity. Where the provider can translate the selector, it runs in the store and only the selected columns are loaded; otherwise the provider loads the matching entities and applies the selector in memory:

```csharp
record ProductSummary(long Id, string Name, decimal Price);

var summaries = await unitOfWork.Products.GetAllAsync(
    spec => spec.Where(p => p.IsActive)
        .OrderBy(p => p.Name)
        .Select(p => new ProductSummary(p.Id, p.Name, p.Price)));

// Scalars work too.
IEnumerable<long> ids = await unitOfWork.Products.GetAllAsync(
    spec => spec.Where(p => p.IsActive).Select(p => p.Id));
string? name = await unitOfWork.Products.GetByIdAsync(id, selector: p => p.Name);
```

A projection of every entity can also pass the selector alone, `GetAll(p => new { p.Id, p.Name })`. That shorthand requires a reference-type result, so that `GetAll(p => p.IsActive)` always means a condition; for scalars, use a specification as above.

Call `Select` last: `And`, `Or`, `OrderBy` and `ThenBy` keep the projection, but the `&`, `|` and `!` operators don't. Projections are never tracked by the provider.

---

## Bulk fetch by IDs

Use `GetByIdsAsync` when you have a set of known keys and want all matching entities in a single query:

```csharp
IEnumerable<Product> products = await unitOfWork.Products.GetByIdsAsync(ids);

IEnumerable<ProductSummary> summaries = await unitOfWork.Products.GetByIdsAsync(ids,
    selector: p => new ProductSummary(p.Id, p.Name, p.Price));
```

An empty `ids` collection returns an empty result immediately, without querying the store. Soft-deleted entities are excluded unless you pass `new ReadOptions { IncludeDeleted = true }`.

---

## Paged queries

`GetAllPagedAsync` returns a `Paged<T>` suitable for list views and APIs:

```csharp
Paged<Product> page = await unitOfWork.Products.GetAllPagedAsync(
    spec => spec.Where(p => p.IsActive).OrderBy(p => p.Name),
    pageIndex: 2,
    pageSize: 25);

Console.WriteLine($"Page {page.Page} of {page.TotalPages} ({page.TotalCount} total)");
```

**Without an order, paging orders by `Id`.** The order is therefore deterministic and the same on every provider, which also satisfies databases that require an `ORDER BY` for offset paging.

Each page is a separate offset query, so a deterministic order keeps pages consistent only while the data does not change. A row inserted or deleted between two page requests shifts the offsets, and the next page then repeats or skips rows. When a caller must walk every row exactly once while others write, page by key instead (keyset paging: `Specification<Product>.Where(p => p.Id > lastId).OrderBy(p => p.Id)`), or read from a snapshot.

Pass a projecting specification to project each page item:

```csharp
Paged<ProductSummary> page = await unitOfWork.Products.GetAllPagedAsync(
    spec => spec.Where(p => p.IsActive)
        .OrderBy(p => p.Name)
        .Select(p => new ProductSummary(p.Id, p.Name, p.Price)),
    pageIndex: 1,
    pageSize: 25);
```

> **Two queries:** paging counts the matching rows, then fetches the page. If you already know the total, for example from a cache, write a custom repository method that skips the count and builds the page with `Paging.ToPage`.

---

## Soft-deleted entities in reads

Reads exclude soft-deleted entities by default. Pass `new ReadOptions { IncludeDeleted = true }` to see them; see [Soft Delete](soft-delete.md#reading-deleted-entities).

---

## Checking existence by ID

Use `ExistsByIdAsync` instead of `AnyAsync(e => e.Id == id)` when you only need to know whether an entity with a specific key exists:

```csharp
bool exists = await unitOfWork.Products.ExistsByIdAsync(id);
```

---

## Bulk insert and update

```csharp
await unitOfWork.Products.AddRangeAsync(newProducts);
await unitOfWork.CommitAsync(userId: currentUserId);

foreach (var p in products) p.Price *= 1.1m;
unitOfWork.Products.UpdateRange(products);
await unitOfWork.CommitAsync(userId: currentUserId);
```

Call `UpdateRange` (or `Update`) even for entities you loaded through the same unit of work. Only change-tracking providers notice changes without it.

To record the user in the audit fields, see [Auditing](auditing.md#the-current-user).

---

## Moving from `orderBy` and `selector` arguments

RapidRepo 10.0 removed the read overloads that took an `orderBy`, or a `selector` together with a `condition`. See [Migrating from 9.x to 10.0](../migration/9.x-to-10.0.md) for the rewrite of each call.
