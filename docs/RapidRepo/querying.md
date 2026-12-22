# Querying

How to read entities: filter, sort, project, count and page. Everything here is provider-neutral; [API Reference](api-reference.md) lists every method and parameter, and [EF Core](../RapidRepo.EntityFrameworkCore/entity-framework-core.md) covers includes, tracking, split queries and `IQueryable`.

---

## Quick start

```csharp
// Filter
var active = await unitOfWork.Products.GetAllAsync(p => p.IsActive);

// Filter and sort
var byName = await unitOfWork.Products.GetAllAsync(spec => spec.Where(p => p.IsActive).OrderBy(p => p.Name));

// Read only the columns you need
var rows = await unitOfWork.Products.GetAllAsync(
    spec => spec.Where(p => p.IsActive).OrderBy(p => p.Name).Select(p => new ProductSummary(p.Id, p.Name, p.Price)));

// One page for a grid (pageIndex is 1-based)
Paged<Product> page = await unitOfWork.Products.GetAllPagedAsync(
    spec => spec.Where(p => p.IsActive).OrderBy(p => p.Name), pageIndex: 2, pageSize: 25);

// Count, check, aggregate
long count = await unitOfWork.Products.CountAsync(p => p.IsActive);
bool exists = await unitOfWork.Products.ExistsByIdAsync(id);
decimal top = await unitOfWork.Products.MaxAsync(p => p.Price);
decimal stock = await unitOfWork.Products.SumAsync(p => p.Price * p.Quantity);
```

| You want | Use |
|---|---|
| Every match | `GetAll` |
| One entity | `GetById`, `GetFirst(OrDefault)`, `GetSingle(OrDefault)` |
| Several known IDs | `GetByIds` |
| The first N | `GetAll` with [`Take`](#reading-the-first-n-entities-take-and-skip) |
| A page and the total | [`GetAllPaged`](#paged-queries) |
| A page and "is there more?" | [`GetSlice`](#pages-without-a-count) |
| An endless feed, or a walk through rows that others are adding to | [`GetSliceAfter`](#keyset-paging) |
| A number | `Count`, `Any`, `ExistsById`, `Max`, `Min`, `Sum`, `Average` |
| A number per group | [`CountBy`, `SumBy`](#grouped-counts-and-sums) |

Every read has an async version. Soft-deleted entities are left out unless you pass `new ReadOptions { IncludeDeleted = true }`; see [Soft Delete](soft-delete.md#reading-deleted-entities).

For complete endpoints built from these reads, see [Recipes](recipes.md).

---

## Specifications

A `Specification<TEntity>` says *what* to read: which entities (its criteria), in which order, and optionally a window of them. A plain filter doesn't need one: `GetAll(p => p.IsActive)` takes the condition directly, and `GetAll()` reads everything. Anything with an order, a window or a projection uses a specification.

*How* to read (soft delete, and provider hints such as tracking and includes) goes in `ReadOptions`, and paging goes in method arguments, so one specification works for every read.

```csharp
var expensive = Specification<Product>
    .Where(p => p.IsActive && p.Price > 10m)
    .OrderByDescending(p => p.Price)
    .ThenBy(p => p.Name);

var products = await unitOfWork.Products.GetAllAsync(expensive);
var count = await unitOfWork.Products.CountAsync(expensive);
```

Specifications are immutable: every method returns a new one.

### Letting the repository supply the entity type

Every read that takes a specification also takes a lambda that builds one, so you don't have to name the entity type the repository already knows:

```csharp
var products = await unitOfWork.Products.GetAllAsync(
    spec => spec.Where(p => p.IsActive).OrderBy(p => p.Name));
```

The builder starts the chain with `Where`, `OrderBy`, `OrderByDescending` or `All()`. The rest (`And`, `Or`, `ThenBy`, `Select`, …) is the ordinary `Specification<TEntity>` API, and the provider receives a plain specification either way. In rare cases a builder lambda is [ambiguous with a condition](#ambiguous-single-lambda-calls-cs0121).

### Naming and reusing a query

Derive from `Specification<TEntity>` to give a query a name and reuse it:

```csharp
public sealed class ActiveProductsIn(long categoryId) : Specification<Product>(
    p => p.CategoryId == categoryId && p.IsActive,
    SortOrder<Product>.By(p => p.Name));

var page = await unitOfWork.Products.GetAllPagedAsync(new ActiveProductsIn(categoryId), pageIndex: 2);
var any = await unitOfWork.Products.AnyAsync(new ActiveProductsIn(categoryId));
```

### Combining specifications

`And`, `Or` and `Not`, or the `&`, `|` and `!` operators, combine specifications into one expression that translates wherever the parts do:

```csharp
var discounted = Specification<Product>.Where(p => p.Discount > 0);
var clearance = Specification<Product>.Where(p => p.IsClearance);

var deals = await unitOfWork.Products.GetAllAsync(
    (discounted | clearance) & !Specification<Product>.Where(p => p.IsArchived));
```

`And` and `Or` also take a lambda, which is how optional filters are added one by one: `spec = spec.And(p => p.Price >= min)`. The result keeps the left operand's order, or the right one's when the left has none.

### Reading the first N entities: `Take` and `Skip`

```csharp
var latest = await unitOfWork.Orders.GetAllAsync(spec => spec.OrderByDescending(o => o.CreatedAt).Take(5));
var nextFive = await unitOfWork.Orders.GetAllAsync(spec => spec.OrderByDescending(o => o.CreatedAt).Skip(5).Take(5));
```

Call `Skip` and `Take` last, after the criteria and the order. Without an order, a window reads by ascending `Id`. See [Windows](#windows) for how they compose and what they rule out.

### Distinct values

`Distinct` on a projecting specification reads each value once, like SQL `SELECT DISTINCT`:

```csharp
var departmentIds = await unitOfWork.Employees.GetAllAsync(
    spec => spec.Where(e => e.IsActive).Select(e => e.DepartmentId).Distinct());
```

A distinct specification can't be ordered, windowed, paged or counted; see [Distinct](#distinct).

---

## Includes and tracking

`ReadOptions<TEntity>` says what related data to load with the entities, and `ReadOptions.Track` whether they are tracked for changes. Both are provider-neutral, so code that only reads through the repository contract, such as an application layer, needs no EF Core reference:

```csharp
var entry = await unitOfWork.FuelEntries.GetByIdAsync(id, new ReadOptions<FuelEntry>
{
    Includes = Includes<FuelEntry>
        .Of(f => f.Vehicle).ThenInclude(v => v.Household)
        .Include(f => f.Lines.Where(l => l.Quantity > 0)).ThenInclude(l => l.Product),
    Track = false,
});
```

- `Includes<TEntity>.Of` starts the includes, `Include` adds another path from the entity, and `ThenInclude` continues the last path, from a reference or from each element of a collection.
- A navigation may be filtered, as above, where the provider supports it. EF Core does; it applies the filter to every include of that navigation in the query.
- Includes are immutable, so a shared set can be extended per read.
- `Track` defaults to `true`. Set it to `false` for reads that only display data. Projections, counts and existence checks are never tracked, and a provider without change tracking ignores it.
- `ReadOptions<TEntity>` concerns `TEntity` only. Passed to a repository of another entity type, only `IncludeDeleted` applies.

Includes are a hint about what to load: EF Core translates them into `Include` / `ThenInclude`, and a provider without navigation loading ignores them. For EF Core specific hints, such as split queries, see [EF Core read options](../RapidRepo.EntityFrameworkCore/entity-framework-core.md#read-options).

---

## Projecting to a DTO

`Select` turns a specification into one that returns a DTO or a single value. Where the provider can translate the selector, only the selected columns are read:

```csharp
record ProductSummary(long Id, string Name, decimal Price);

var summaries = await unitOfWork.Products.GetAllAsync(
    spec => spec.Where(p => p.IsActive)
        .OrderBy(p => p.Name)
        .Select(p => new ProductSummary(p.Id, p.Name, p.Price)));

IEnumerable<long> ids = await unitOfWork.Products.GetAllAsync(spec => spec.Where(p => p.IsActive).Select(p => p.Id));
string? name = await unitOfWork.Products.GetByIdAsync(id, selector: p => p.Name);
```

Call `Select` last. Projections are never tracked. See [Projections](#projections) for the selector-only shorthand and what the operators do to a projection.

---

## Counting and aggregates

```csharp
long active = await unitOfWork.Products.CountAsync(p => p.IsActive);
decimal top = await unitOfWork.Products.MaxAsync(p => p.Price, spec => spec.Where(p => p.CategoryId == id));
DateTime? lastOrder = await unitOfWork.Orders.MaxAsync(o => (DateTime?)o.CreatedAt, spec => spec.Where(o => o.CustomerId == customerId));
```

`Count` returns a `long`. For `Max` and `Min`, the selector comes first, then an optional specification. Select a nullable value, as for `lastOrder`, when there may be no matches: a non-nullable one [throws on an empty set](#aggregates).

`Sum` and `Average` take a numeric selector the same way, with one overload per numeric type, as in LINQ: `int`, `long`, `float`, `double`, `decimal` and their nullable forms.

```csharp
decimal total = await unitOfWork.Orders.SumAsync(o => o.Total, spec => spec.Where(o => o.CustomerId == customerId));
double? rating = await unitOfWork.Reviews.AverageAsync(r => (double?)r.Rating, spec => spec.Where(r => r.ProductId == id));
```

`Sum` returns the selector's type and returns 0 for no matches. The average of `int` or `long` values is a `double`. Select a nullable value for `Average`, as for `rating`, when there may be no matches. See [Aggregates](#aggregates) for nulls and overflow.

### Grouped counts and sums

`CountBy` and `SumBy` run one `GROUP BY` query and return one `Group<TKey, TValue>` (`RapidRepo.Dtos`) per key:

```csharp
IReadOnlyList<Group<OrderStatus, long>> perStatus =
    await unitOfWork.Orders.CountByAsync(o => o.Status, spec => spec.Where(o => o.CreatedAt >= from));

IReadOnlyList<Group<int, decimal>> revenuePerCustomer =
    await unitOfWork.Orders.SumByAsync(o => o.CustomerId, o => o.Total);
```

The groups come in no particular order; sort them in memory if you need an order. Entities whose key is `null` form one group, and keys that no entity has don't appear. For anything wider than a count or a sum per key, use the provider's own query API, such as `Query()` in EF Core.

---

## Reading by ID

```csharp
Product? product = await unitOfWork.Products.GetByIdAsync(id);
bool exists = await unitOfWork.Products.ExistsByIdAsync(id);

IEnumerable<Product> products = await unitOfWork.Products.GetByIdsAsync(ids);
IEnumerable<ProductSummary> summaries = await unitOfWork.Products.GetByIdsAsync(ids,
    selector: p => new ProductSummary(p.Id, p.Name, p.Price));
```

`GetByIdsAsync` reads all matches in one query; an empty `ids` returns an empty result without querying. Use `ExistsByIdAsync` rather than `AnyAsync(e => e.Id == id)`.

---

## Paged queries

`GetAllPagedAsync` returns a `Paged<T>` with the page's `Results`, `TotalCount`, `TotalPages`, `HasPrevious` and `HasNext`:

```csharp
Paged<ProductSummary> page = await unitOfWork.Products.GetAllPagedAsync(
    spec => spec.Where(p => p.IsActive)
        .OrderBy(p => p.Name)
        .Select(p => new ProductSummary(p.Id, p.Name, p.Price)),
    pageIndex: 2,
    pageSize: 25);

Console.WriteLine($"Page {page.Page} of {page.TotalPages} ({page.TotalCount} total)");
```

- `pageIndex` is 1-based. Without an order, pages are ordered by `Id`, so every provider returns the same pages.
- Paging runs two queries: a count, then the page. When you don't need the total, read a [slice](#pages-without-a-count).
- Pages are offsets, so rows written between two requests can shift them; see [Offset paging while data changes](#offset-paging-while-data-changes).

### Pages without a count

`GetSlice` takes the same arguments as `GetAllPaged` but skips the count. It returns a `Slice<T>` that only says whether another page follows:

```csharp
Slice<Product> slice = await unitOfWork.Products.GetSliceAsync(
    spec => spec.Where(p => p.IsActive).OrderBy(p => p.Name),
    pageIndex: 3,
    pageSize: 25);

if (slice.HasNext) { /* show a "next" link */ }
```

### Keyset paging

`GetSliceAfter` continues after the last row of the previous slice instead of skipping an offset. It stays fast however deep you page, and rows added or removed between reads don't shift the slices:

```csharp
var first = await unitOfWork.Orders.GetSliceAfterAsync(spec => spec.OrderByDescending(o => o.CreatedAt), after: null, pageSize: 50);
var second = await unitOfWork.Orders.GetSliceAfterAsync(spec => spec.OrderByDescending(o => o.CreatedAt), first.Next, pageSize: 50);
```

`first.Next` is a `KeysetCursor`, `null` after the last slice. To hand it to a client as a token, see [Recipes — An infinite-scroll feed](recipes.md#an-infinite-scroll-feed). Sort keys must be non-nullable members of the entity, and keyset paging reads forward only; the full rules are under [Keyset paging rules](#keyset-paging-rules).

---

## Writing many entities

```csharp
await unitOfWork.Products.AddRangeAsync(newProducts);
await unitOfWork.CommitAsync();

foreach (var p in products) p.Price *= 1.1m;
unitOfWork.Products.UpdateRange(products);
await unitOfWork.CommitAsync();
```

Call `UpdateRange` (or `Update`) even for entities loaded through the same unit of work: only change-tracking providers notice changes without it. See [Repositories — How writes behave](repositories.md#how-writes-behave).

To change many rows without loading them, update or delete them in one statement through the unit of work:

```csharp
await unitOfWork.ExecuteUpdateAsync<Product>(p => p.CategoryId == categoryId, s => s.SetFrom(p => p.Price, p => p.Price * 1.1m));
```

This keeps the soft-delete, audit, version and tenant rules, but runs at once and doesn't refresh entities already loaded. See [Bulk Operations](bulk-operations.md).

---

## Edge cases and details

You can skip this section until one of these comes up.

### Ambiguous single-lambda calls (`CS0121`)

`GetAll(p => p.IsActive)` and `GetAll(spec => spec.Where(...))` are both single-lambda calls, and the compiler picks the overload whose lambda body compiles. The call is ambiguous only when the body fits both:

- the entity has a member called `Where`, `OrderBy`, `OrderByDescending` or `All` that fits the call and returns `bool`, or
- the body is just `default`, as in `GetAll(p => default)`.

Name the parameter (`GetAll(condition: a => a.All())`), type the lambda (`(SpecificationBuilder<Archive> spec) => spec.All()`), or pass `Specification<Archive>.Where(...)`.

### Windows

- `Skip` and `Take` compose like LINQ's: `Take(10).Take(5)` reads 5 entities, and `Take(10).Skip(2)` reads the 3rd to the 10th.
- The window applies first in every read: `Count(spec => spec.Take(10))` is at most 10, and `GetSingle` checks uniqueness inside the window.
- A windowed specification's criteria and order can't change: `And`, `Or`, `!`, `OrderBy` and `ThenBy` throw `InvalidOperationException`, because they would apply to entities the window has already chosen.
- Paged reads set their own window, so `GetAllPaged`, `GetSlice` and `GetSliceAfter` throw `ArgumentException` for a windowed specification.

### Distinct

SQL `DISTINCT` can't order by columns outside the projection, so a distinct specification has no order or window (`NotSupportedException`), and the paged reads reject it. `Count`, `Sum`, `Average`, `CountBy` and `SumBy` aggregate entities, not values, so they throw for a distinct specification too: read the values and aggregate them.

### Projections

- Where the provider can't translate a selector, it loads the matching entities and applies the selector in memory.
- A projection of every entity can pass the selector alone: `GetAll(p => new { p.Id, p.Name })`. That shorthand needs a reference-type result, so that `GetAll(p => p.IsActive)` always means a condition. For scalars, use a specification.
- `And`, `Or`, `OrderBy` and `ThenBy` keep a projection, but the `&`, `|` and `!` operators drop it.

### Aggregates

- As in LINQ, `Max`, `Min` and `Average` over an empty set throw `InvalidOperationException` for a non-nullable value, and return `null` for a nullable one.
- As in LINQ, `Sum` over an empty set is 0, also for a nullable selector, and `Sum`, `Average` and `SumBy` skip `null` values.
- `Sum` and `SumBy` return the selector's type, so an `int` or `long` sum can overflow. Like LINQ and the database, it then throws, rather than wrapping around. To avoid it, cast in the selector: `Sum(o => (long)o.Quantity)`.
- The database computes `Average`, so a `decimal` average that doesn't divide evenly comes back at the database's precision: SQL Server returns 11.666666 for 35 / 3, where .NET gives 28 digits.
- Soft-deleted entities are left out unless `IncludeDeleted` is set, and the [tenant filter](multi-tenancy.md) applies, as for every other read.
- The specification's window applies, and its order only decides which entities the window holds; without a window, the order is ignored. Its projection is not used.

### Offset paging while data changes

Each page is a separate offset query. An order keeps pages consistent only while the data doesn't change: a row inserted or deleted between two requests shifts the offsets, and the next page repeats or skips a row. When a caller must see every row exactly once while others write, use [keyset paging](#keyset-paging) on sort keys that don't change, or read from a snapshot. The default order by `Id` also satisfies databases that require an `ORDER BY` for offset paging.

### Keyset paging rules

- Rows added or removed between reads don't shift the slices, as long as no row's sort-key values change: a row whose sort key changes between reads can be skipped or read twice.
- The read orders by the specification's order with `Id` appended as the final tie-breaker, so rows with equal sort keys still have one order. Without an order, it pages by `Id`.
- It filters with `(k1 > v1) OR (k1 = v1 AND k2 > v2) ...`, with `<` for descending keys, which every database can serve from an index on the sort keys.
- Sort keys must be non-nullable properties or fields of the entity, because databases sort `NULL` differently. Others throw `NotSupportedException`.
- A cursor belongs to its order: passing it to a read with another order throws `ArgumentException`.
- Projections work too; the read fetches the sort keys alongside the projected values.
- To send a cursor to a client, serialize its `Values` and `Order`, and rebuild it with `new KeysetCursor(values, order)`, restoring each value with its key's type. A value of the wrong type throws `ArgumentException`.

---

## Moving from `orderBy` and `selector` arguments

RapidRepo 10.0 removed the read overloads that took an `orderBy`, or a `selector` together with a `condition`. See [Migrating from 9.x to 10.0](../migration/9.x-to-10.0.md) for the rewrite of each call.
