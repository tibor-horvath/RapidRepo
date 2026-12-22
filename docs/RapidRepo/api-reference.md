# API Reference

The contracts below are provider-neutral, includes and tracking among them. EF Core specifics, such as split queries and `IQueryable`, travel in `EfReadOptions<TEntity>`. See [EF Core read options](../RapidRepo.EntityFrameworkCore/entity-framework-core.md#read-options).

---

## Read methods — `IReadOnlyRepository<TEntity, TKey>`

Every read has an async variant (`GetByIdAsync`, `GetAllAsync`, …) that also takes a `CancellationToken`.

`Any`, `Count`, `GetFirst(OrDefault)`, `GetSingle(OrDefault)`, `GetAll` and `GetAllPaged` each come in these forms (`Max`, `Min`, `Sum`, `Average`, `CountBy`, `SumBy`, `GetSlice` and `GetSliceAfter` take only a specification or a builder lambda):

| First argument | Example | Use it for |
|---|---|---|
| none, or a `Specification<TEntity>?` | `GetAll()`, `GetAll(activeByName)` | every entity, or a reusable query |
| a builder lambda | `GetAll(spec => spec.Where(p => p.IsActive).OrderBy(p => p.Name))` | an inline query; the repository supplies the entity type |
| a condition | `GetAll(p => p.IsActive)` | a filter without an order |
| a `Specification<TEntity, TResult>`, or a builder lambda ending in `Select` | `GetAll(spec => spec.Where(p => p.IsActive).Select(p => p.Name))` | a projection; not on `Any` and `Count` |
| a selector | `GetAll(p => new ProductSummary(p.Id, p.Name, p.Price))` | a projection of every entity; not on `Any` and `Count` |

Providers implement only the specification forms; `ReadOnlyRepositoryBase<TEntity, TKey>` supplies the others. See [Writing a provider](providers.md#reads).

Anything ordered, and any projection that also filters, takes a specification. See [Specifications](querying.md#specifications) and [Letting the repository supply the entity type](querying.md#letting-the-repository-supply-the-entity-type). The 9.x overloads with an `orderBy`, or a `selector` together with a `condition`, were removed in 10.0; see [Migrating from 9.x to 10.0](../migration/9.x-to-10.0.md).

### GetById

Returns the entity with the given key, or `null` if not found.

```csharp
Product? product = await unitOfWork.Products.GetByIdAsync(id);

// Projected
string? name = await unitOfWork.Products.GetByIdAsync(id, selector: p => p.Name);

// Including a soft-deleted entity
Product? deleted = await unitOfWork.Products.GetByIdAsync(id, new ReadOptions { IncludeDeleted = true });
```

### GetByIds

Returns the entities whose keys are in the collection. Keys without an entity are skipped, and an empty collection returns an empty result without querying the store.

```csharp
IEnumerable<Product> products = await unitOfWork.Products.GetByIdsAsync(ids);
IEnumerable<string> names = await unitOfWork.Products.GetByIdsAsync(ids, selector: p => p.Name);
```

### GetAll

Returns the entities that match, in the specification's order.

```csharp
IEnumerable<Product> all = await unitOfWork.Products.GetAllAsync();

IEnumerable<Product> active = await unitOfWork.Products.GetAllAsync(p => p.IsActive);

IEnumerable<Product> activeByName = await unitOfWork.Products.GetAllAsync(
    spec => spec.Where(p => p.IsActive).OrderBy(p => p.Name));
```

### GetAllPaged

Returns a `Paged<TEntity>` (namespace `RapidRepo.Dtos`), or a `Paged<TResult>` for a projection. The page index is 1-based. **`pageIndex` defaults to `1` and `pageSize` to `10`**, so a call without them returns only the first 10 rows.

```csharp
Paged<Product> page = await unitOfWork.Products.GetAllPagedAsync(
    spec => spec.Where(p => p.IsActive).OrderBy(p => p.Name),
    pageIndex: 1,
    pageSize: 20);

Paged<ProductSummary> summaries = await unitOfWork.Products.GetAllPagedAsync(
    spec => spec.Where(p => p.IsActive).Select(p => new ProductSummary(p.Id, p.Name, p.Price)),
    pageIndex: 1,
    pageSize: 20);

Paged<Product> activeById = await unitOfWork.Products.GetAllPagedAsync(p => p.IsActive, pageIndex: 2, pageSize: 20);
```

**Without a sort order, paging orders by `Id`**, so every provider returns the same, stable pages. A windowed specification throws `ArgumentException` (paging sets the window), and a distinct one `NotSupportedException`.

| `Paged<T>` property | Description |
|---|---|
| `Results` | Items on the current page |
| `TotalCount` | Total matching records, as a `long` |
| `Page` | Current page index |
| `PageSize` | Items per page |
| `TotalPages` | Total number of pages, as a `long`; 0 when `PageSize` is not positive |
| `HasNext` | Whether a next page exists |
| `HasPrevious` | Whether a previous page exists |

The properties of `Paged<T>` are `init`-only, so the counts and the page position can't be reassigned after the read. `Results` is still an `IList<T>`, and `Paging.ToPage` keeps the list it is given, so the items can change through that list. To change a value of the same item type, copy the page with a `with` expression, such as `page with { Results = visible }`. To map to another item type, build a new page from the original's counts:

```csharp
List<ProductDto> dtos = page.Results.Select(ToDto).ToList();
Paged<ProductDto> mapped = Paging.ToPage(page.TotalCount, dtos, page.Page, page.PageSize);
```

`pageIndex` and `pageSize` must be at least 1; lower values throw `ArgumentOutOfRangeException`.

### GetSlice / GetSliceAfter

Return a `Slice<T>`: one page without a total count. `GetSlice(spec, pageIndex, pageSize)` pages by offset; `GetSliceAfter(spec, after, pageSize)` pages by key, after the `KeysetCursor` of the previous slice (`null` for the first). See [Pages without a count](querying.md#pages-without-a-count) and [Keyset paging](querying.md#keyset-paging).

| `Slice<T>` property | Description |
|---|---|
| `Results` | Items in the slice |
| `HasNext` | Whether more items follow |
| `Next` | The cursor of the next keyset slice, or `null` when none follows or the slice was read by page number |

`pageSize` must be at least 1 and less than `int.MaxValue`, because a slice reads one item more than the page.

### GetFirst / GetFirstOrDefault

`GetFirst` throws `InvalidOperationException` when nothing matches; `GetFirstOrDefault` returns `null`, or `default(TResult)` for a scalar projection, such as `0` for an `int`. Order the specification to decide which entity is first.

```csharp
Product cheapest = await unitOfWork.Products.GetFirstAsync(
    spec => spec.Where(p => p.Price > 10m).OrderBy(p => p.Price));

Product? firstOrNull = await unitOfWork.Products.GetFirstOrDefaultAsync(p => p.Price > 10m);
```

### GetSingle / GetSingleOrDefault

`GetSingle` throws when nothing, or more than one entity, matches. `GetSingleOrDefault` returns `null` when nothing matches, or `default(TResult)` for a scalar projection, and throws when more than one entity does. A specification's order is not used.

```csharp
Product single = await unitOfWork.Products.GetSingleAsync(p => p.Sku == "ABC-123");
Product? singleOrNull = await unitOfWork.Products.GetSingleOrDefaultAsync(p => p.Sku == "ABC-123");
```

### ExistsById / Any / Count / Max / Min / Sum / Average / CountBy / SumBy

A specification's order is used only to place its window. `Count` returns a `long`.

```csharp
bool exists = await unitOfWork.Products.ExistsByIdAsync(id);
bool any = await unitOfWork.Products.AnyAsync(p => p.Sku == "ABC-123");
bool anyAtAll = await unitOfWork.Products.AnyAsync();
long count = await unitOfWork.Products.CountAsync(p => p.IsActive);
decimal? cheapest = await unitOfWork.Products.MinAsync(p => (decimal?)p.Price, spec => spec.Where(p => p.IsActive));
decimal stock = await unitOfWork.Products.SumAsync(p => p.Price, spec => spec.Where(p => p.IsActive));
double averageRank = await unitOfWork.Products.AverageAsync(p => p.Rank);
IReadOnlyList<Group<int, long>> perCategory = await unitOfWork.Products.CountByAsync(p => p.CategoryId);
IReadOnlyList<Group<int, decimal>> valuePerCategory = await unitOfWork.Products.SumByAsync(p => p.CategoryId, p => p.Price);
```

`Max`, `Min` and `Average` follow LINQ on an empty set: a non-nullable value throws `InvalidOperationException`, a nullable one returns `null`. `Sum` follows LINQ too: 0 for an empty set, `null` values skipped, and an overflowing `int` or `long` sum throws. `Sum`, `Average` and `SumBy` have one overload per numeric type (`int`, `long`, `float`, `double`, `decimal` and their nullable forms). `CountBy` and `SumBy` return one `Group<TKey, TValue>` per key, in no particular order. `Count`, `Sum`, `Average`, `CountBy` and `SumBy` throw `NotSupportedException` for a distinct specification. See [Querying — Counting and aggregates](querying.md#counting-and-aggregates).

---

### Common parameters

| Parameter | Type | Default | Description |
|---|---|---|---|
| `specification` | `Specification<TEntity>?` | `null` (every entity) | Criteria and order; `Specification<TEntity, TResult>` adds a projection and is required |
| `build` | `Func<SpecificationBuilder<TEntity>, Specification<TEntity>>` | — | Builds the specification; the repository supplies the entity type. It must not return `null`; return `spec.All()` for every entity |
| `condition` | `Expression<Func<TEntity, bool>>?` | — | Filter predicate; `null` matches every entity, except on `Any`, where it is required |
| `selector` | `Expression<Func<TEntity, TResult>>` | — | Projection, on the selector overloads |
| `options` | `ReadOptions?` | `null` (`ReadOptions.Default`) | Read options; providers accept their own subclass |
| `pageIndex` / `pageSize` | `int` | `1` / `10` | Paging, on `GetAllPaged` only |

A call whose only arguments are `null` literals, such as `GetAll(null)`, matches several of these overloads and doesn't compile. Drop the argument (`GetAll()`) or name it (`GetAll(condition: null)`).

### `SortOrder<TEntity>`

A declarative sort order, so any provider can translate it, whether to LINQ or to SQL `ORDER BY`. It is immutable; each `ThenBy` returns a new order.

```csharp
var order = SortOrder<Product>.By(p => p.Category).ThenByDescending(p => p.Price).ThenBy(p => p.Name);
```

| Member | Description |
|---|---|
| `By(key)` / `ByDescending(key)` | Starts an order on `key` |
| `ThenBy(key)` / `ThenByDescending(key)` | Adds a less significant key |
| `Keys` | The keys, most significant first, as `SortKey(LambdaExpression Key, bool Descending)` |

### `ReadOptions`

| Member | Default | Description |
|---|---|---|
| `IncludeDeleted` | `false` | Also return soft-deleted entities |
| `Track` | `true` | Whether returned entities are tracked for changes. Projections, counts and existence checks never are; a provider without change tracking ignores it |
| `ReadOptions.Default` | — | A shared instance with the defaults |

A provider may accept a subclass with its own hints, for example `EfReadOptions<TEntity>`. A provider that receives another provider's options uses only the `ReadOptions` and `ReadOptions<TEntity>` members and ignores the rest.

### `ReadOptions<TEntity>`

`ReadOptions` for reads of `TEntity`. A repository of another entity type honours only its `IncludeDeleted`.

| Member | Default | Description |
|---|---|---|
| `Includes` | `null` | The related data to load, as `Includes<TEntity>` |

### `Includes<TEntity>`

Related data to load, written with expression trees. Immutable: every method returns a new instance. See [Includes and tracking](querying.md#includes-and-tracking).

| Member | Description |
|---|---|
| `Includes<TEntity>.Of(navigation)` | Starts the includes with a navigation of `TEntity` |
| `Include(navigation)` | Adds another path from `TEntity` |
| `ThenInclude(navigation)` | Continues the last path, from a reference or from each element of a collection |
| `Paths` | The paths, each an `IncludePath` whose `Navigations` lead from the entity outwards |

### Projections

With Entity Framework Core a projection runs in the database, so only the selected columns are read; a provider that cannot translate selectors may load the matching rows and project them in memory (see [Writing a provider](providers.md#reads)):

```csharp
IEnumerable<ProductSummary> summaries = await unitOfWork.Products.GetAllAsync(
    spec => spec.Where(p => p.IsActive).Select(p => new ProductSummary(p.Id, p.Name, p.Price)));

IEnumerable<decimal> prices = await unitOfWork.Products.GetAllAsync(
    spec => spec.Where(p => p.IsActive).OrderBy(p => p.Price).Select(p => p.Price));
```

Specification projections, and `GetById` and `GetByIds` projections, may return any type, scalars included. The selector overloads of the other reads (`GetAll(p => new { p.Id })`) require `TResult` to be a reference type, so that `GetAll(p => p.IsActive)` always means a condition, never a `bool` projection. For a scalar projection of every entity, use `GetAll(spec => spec.All().Select(p => p.Id))`.

---

## Write methods — `IWriteRepository<TEntity, TKey>`

| Method | Description |
|---|---|
| `Add(entity)` / `AddAsync(entity)` | Stages an entity for insertion |
| `AddRange(entities)` / `AddRangeAsync(entities)` | Stages several entities for insertion |
| `Update(entity)` / `UpdateRange(entities)` | Stages an update |
| `Delete(entity)` / `DeleteRange(entities)` | Soft-deletes an `IDeletableEntity`; permanently removes anything else |
| `DeleteById(id)` / `DeleteByIdAsync(id)` | Looks the entity up, then calls `Delete`. Does nothing when no entity has that key |
| `Restore(entity)` / `RestoreRange(entities)` | Clears `DeletedAt`, and `DeletedBy` when the entity tracks it |
| `RestoreById(id, includeDeleted = true)` / `RestoreByIdAsync` | Looks the entity up, then calls `Restore` |
| `HardDelete(entity)` / `HardDeleteRange(entities)` | Permanently removes, bypassing soft delete |
| `HardDeleteById(id, includeDeleted = false)` / `HardDeleteByIdAsync` | Looks the entity up, then removes it permanently |

- All write methods only stage changes. Call `Commit` or `CommitAsync` on the unit of work to persist them.
- The `Restore` methods throw `InvalidOperationException` when `TEntity` does not implement `IDeletableEntity`.
- The by-id methods also find an entity staged for insertion but not yet committed.
- Every repository builds its id lookups on `EntityCriteria<TEntity, TKey>.ById(id)` and `ByIds(ids)`, so reads and writes translate them alike. Use them in a custom repository for the same criteria.
- See [Soft Delete](soft-delete.md) for how `Delete`, `Restore` and `HardDelete` work together.
- `includeDeleted` decides whether the lookup finds soft-deleted entities. `RestoreById` defaults it to `true`, because the entity to restore is deleted. `HardDeleteById` defaults it to `false`, because the operation cannot be undone.

---

## Unit of Work — `IUnitOfWork<TUserKey>`

| Method | Description |
|---|---|
| `CommitAsync(userId?, cancellationToken)` | Stamps audit fields, versions and tenants, and persists every staged change. Throws `ConcurrencyException` on a conflict of an `IVersionedEntity`, and `TenantViolationException`, before writing anything, when a change breaks a [tenant rule](multi-tenancy.md#commits) |
| `Commit(userId?)` | Synchronous version of `CommitAsync` |
| `ExecuteInTransactionAsync(operation, isolationLevel?, cancellationToken)` | Runs `operation` in a transaction: commits it when `operation` completes, rolls it back when it throws. An overload returns `operation`'s result. Joins a transaction that is already open |
| `BeginTransactionAsync(isolationLevel?, cancellationToken)` | Opens a transaction by hand and returns an `IUnitOfWorkTransaction` (`CommitAsync`, `RollbackAsync`; disposing without commit rolls back). Never retried |
| `ExecuteUpdateAsync<TEntity>(condition, setters, userId?, cancellationToken)` | Sets properties on every matching row in one statement, stamping `ModifiedAt` / `ModifiedBy` and incrementing `Version`. Skips soft-deleted rows. Returns the row count |
| `ExecuteDeleteAsync<TEntity>(condition, userId?, cancellationToken)` | Deletes every matching row in one statement: soft-deletes an `IDeletableEntity`, removes any other. Returns the row count |
| `ExecuteHardDeleteAsync<TEntity>(condition, includeDeleted?, cancellationToken)` | Removes every matching row permanently; soft-deleted ones only with `includeDeleted`. Returns the row count |
| `ExecuteRestoreAsync<TEntity>(condition, userId?, cancellationToken)` | Restores every matching soft-deleted row. Returns the row count |

Without a `userId`, the audit user comes from the `ICurrentUserProvider<TUserKey>`, if any, and otherwise is the default user key. See [Auditing](auditing.md) for the audit rules and [the current user](auditing.md#the-current-user), [Optimistic Concurrency](concurrency.md) for conflicts, [Multi-Tenancy](multi-tenancy.md) for the tenant rules, and [Transactions](transactions.md) for grouping commits. A unit of work whose persistence provider doesn't support transactions throws `NotSupportedException` from the transaction members.

The `Execute*` bulk operations run at once, not at commit, and apply the same soft-delete, audit, version and tenant rules; each has a synchronous version. See [Bulk Operations](bulk-operations.md). A unit of work whose provider doesn't support them throws `NotSupportedException`.

### `UnitOfWorkDependencies<TUserKey>`

What a unit of work is constructed with besides its data source, as in `EfUnitOfWork<Guid>(db, dependencies)`. `AddRapidRepo` registers it; see [Unit of Work — Implement the class](unit-of-work.md#implement-the-class).

| Member | Description |
|---|---|
| `DefaultUserKey` | The user stamped when a commit has none. Default: `default(TUserKey)` |
| `TimeProvider` | The audit clock. Default: the registered one, otherwise `TimeProvider.System` |
| `CurrentUserProvider` | The [current-user provider](auditing.md#the-current-user), resolved at first use. Default: the registered one, if any |
| `CurrentUserOptions` | `RequireCurrentUser`, resolved at first use. Default: the registered options, otherwise off |
| `Services` | The services passed to the `(IServiceProvider)` constructor, which the container uses. `ResolveRepository<TRepo>()` and the default tenant source read them |

Set a member in an object initializer, or change one with `with`: `dependencies with { DefaultUserKey = SystemUserId }`.
