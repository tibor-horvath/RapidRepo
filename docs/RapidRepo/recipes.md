# Recipes

Each recipe solves one task end to end, as it would look in an ASP.NET Core application with EF Core. The other pages explain the rules; this one shows how the pieces fit together. Every recipe links to the page with the details.

The recipes share one small shop model, described in [The model used on this page](#the-model-used-on-this-page). Each recipe also stands on its own.

| Recipe | Uses |
|---|---|
| [A paged, sortable admin grid](#a-paged-sortable-admin-grid) | `GetAllPagedAsync`, specifications, projections |
| [A search endpoint with optional filters](#a-search-endpoint-with-optional-filters) | Composing specifications |
| [An infinite-scroll feed](#an-infinite-scroll-feed) | `GetSliceAfterAsync`, keyset cursors |
| [Editing with `ETag` / `If-Match`](#editing-with-etag--if-match) | `IVersionedEntity`, `ConcurrencyException` |
| [Placing an order across several commits](#placing-an-order-across-several-commits) | `ExecuteInTransactionAsync`, retries |
| [A trash bin: delete, list, restore, purge](#a-trash-bin-delete-list-restore-purge) | Soft delete, `IncludeDeleted`, `Restore`, `HardDelete` |
| [A nightly job over every tenant](#a-nightly-job-over-every-tenant) | Tenant overrides, one DI scope per tenant |
| [Mapping RapidRepo exceptions to HTTP responses](#mapping-rapidrepo-exceptions-to-http-responses) | `IExceptionHandler` |
| [Testing with a fixed clock](#testing-with-a-fixed-clock) | `TimeProvider`, audit fields |

---

## The model used on this page

```csharp
public class Product : BaseAuditableDeletableEntity<long, Guid>, IVersionedEntity
{
    public string Name { get; set; } = "";
    public long CategoryId { get; set; }
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public bool IsActive { get; set; }
    public long Version { get; set; }
}

public class Order : BaseAuditableEntity<long, Guid>, IVersionedEntity
{
    public Guid CustomerId { get; set; }
    public string Status { get; set; } = "Placed";
    public decimal Total { get; set; }
    public long Version { get; set; }
}

public class OrderLine : BaseEntity<long>
{
    public long OrderId { get; set; }
    public long ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public record ProductRow(long Id, string Name, decimal Price, int Stock, DateTime CreatedAt);
```

The context, the [generated unit of work](../RapidRepo.SourceGenerators/generate-unit-of-work.md) and the registration:

```csharp
public class ShopDbContext(DbContextOptions<ShopDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        => configurationBuilder.AddConcurrencyTokens();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>().HasIndex(p => new { p.CreatedAt, p.Id });   // serves the feed below
        modelBuilder.AddSoftDeleteQueryFilters();
    }
}

[GenerateUnitOfWork(typeof(ShopDbContext))]   // generates Products, Orders, OrderLines
public partial class ShopUnitOfWork(ShopDbContext db, UnitOfWorkDependencies<Guid> dependencies)
    : EfUnitOfWork<Guid>(db, dependencies), IShopUnitOfWork;

public interface IShopUnitOfWork : IUnitOfWork<Guid>, IShopUnitOfWorkRepositories;
```

```csharp
// Program.cs
builder.Services.AddDbContext<ShopDbContext>(o => o.UseSqlServer(
    builder.Configuration.GetConnectionString("Shop"),
    sql => sql.EnableRetryOnFailure()));

builder.Services.AddHttpContextAccessor();
builder.Services.AddRapidRepo(options =>
{
    options.UseEntityFrameworkCore<ShopDbContext>();
    options.UseUnitOfWork<ShopUnitOfWork>();
    options.UseCurrentUserProvider<HttpContextUserProvider, Guid>();   // see Auditing
    options.RequireCurrentUser = true;
});
```

`HttpContextUserProvider` is the provider from [Auditing — ASP.NET Core example](auditing.md#aspnet-core-example). With it, every commit below stamps the signed-in user without passing one, and with `RequireCurrentUser` a commit without one fails instead of stamping `Guid.Empty`.

---

## A paged, sortable admin grid

An admin grid needs a page of rows, the total for the pager, and a sort column picked by the user. Never pass the column name to the query: map the values you accept to specifications, so an unknown value can't reach the database.

```csharp
app.MapGet("/admin/products", async (
    IShopUnitOfWork uow,
    int page = 1,
    int size = 25,
    string sort = "name",
    bool desc = false,
    CancellationToken ct = default) =>
{
    size = Math.Clamp(size, 1, 100);

    var active = Specification<Product>.Where(p => p.IsActive);
    var ordered = (sort, desc) switch
    {
        ("name", false)    => active.OrderBy(p => p.Name),
        ("name", true)     => active.OrderByDescending(p => p.Name),
        ("price", false)   => active.OrderBy(p => p.Price).ThenBy(p => p.Name),
        ("price", true)    => active.OrderByDescending(p => p.Price).ThenBy(p => p.Name),
        ("created", false) => active.OrderBy(p => p.CreatedAt),
        ("created", true)  => active.OrderByDescending(p => p.CreatedAt),
        _ => null,
    };
    if (ordered is null)
        return Results.BadRequest($"Unknown sort '{sort}'.");

    Paged<ProductRow> result = await uow.Products.GetAllPagedAsync(
        ordered.Select(p => new ProductRow(p.Id, p.Name, p.Price, p.Stock, p.CreatedAt)),
        pageIndex: page,
        pageSize: size,
        cancellationToken: ct);

    return Results.Ok(result);   // Results, TotalCount, Page, PageSize, TotalPages, HasPrevious, HasNext
});
```

- `pageIndex` is 1-based. A page past the end returns no rows, not an error.
- The projection runs in the database, so only the five columns are read. Projections are never tracked.
- A sort on a column with duplicates, such as `Price`, needs a tie-breaker (`ThenBy(p => p.Name)`), or rows with equal prices can move between pages.
- Paging runs two queries: a `COUNT` and the page. If the grid only needs "next", read a [slice](querying.md#pages-without-a-count) instead.

Details: [Paged queries](querying.md#paged-queries), [Projecting to a DTO](querying.md#projecting-to-a-dto).

---

## A search endpoint with optional filters

Every filter in a search form is optional. Start from a base specification and add a condition for each filter that was given. `And` returns a new specification, so the base stays reusable:

```csharp
public record ProductSearch(string? Term, long? CategoryId, decimal? MinPrice, decimal? MaxPrice, bool InStockOnly = false);

public sealed class ProductSearchService(IShopUnitOfWork uow)
{
    public Task<Slice<ProductRow>> SearchAsync(ProductSearch search, int page, CancellationToken ct)
    {
        var spec = Specification<Product>.Where(p => p.IsActive);

        if (search.Term is { Length: > 0 } term)
            spec = spec.And(p => p.Name.Contains(term));
        if (search.CategoryId is { } categoryId)
            spec = spec.And(p => p.CategoryId == categoryId);
        if (search.MinPrice is { } min)
            spec = spec.And(p => p.Price >= min);
        if (search.MaxPrice is { } max)
            spec = spec.And(p => p.Price <= max);
        if (search.InStockOnly)
            spec = spec.And(p => p.Stock > 0);

        return uow.Products.GetSliceAsync(
            spec.OrderBy(p => p.Name).ThenBy(p => p.Id)
                .Select(p => new ProductRow(p.Id, p.Name, p.Price, p.Stock, p.CreatedAt)),
            pageIndex: page,
            pageSize: 20,
            cancellationToken: ct);
    }
}
```

- Copy each filter into a local (`term`, `categoryId`, `min`) before using it in the expression. The provider then sends it as a parameter, rather than reading the `search` object's property.
- Add the conditions before the order, the projection and any window: a windowed specification refuses new criteria.
- To reuse a filter elsewhere, give it a name, for example `public sealed class InStock() : Specification<Product>(p => p.Stock > 0);`, and combine it with `spec & new InStock()`.

Details: [Combining specifications](querying.md#combining-specifications), [Naming and reusing a query](querying.md#naming-and-reusing-a-query).

---

## An infinite-scroll feed

A "newest products" feed is read while products are being added. Offset paging would show some rows twice, and gets slower the deeper the user scrolls. Keyset paging reads after the last row instead, and hands the client an opaque token for the next request.

`Slice<T>.Next` is a `KeysetCursor`: the sort-key values of the last row (here `CreatedAt`, then `Id`, which is always appended), plus a description of the order. Encode it for the client, and decode it with the same types:

```csharp
public static class FeedToken
{
    private sealed record Payload(long CreatedAtTicks, long Id, string Order);

    public static string? Encode(KeysetCursor? cursor) => cursor is null
        ? null
        : Base64Url.EncodeToString(JsonSerializer.SerializeToUtf8Bytes(new Payload(
            ((DateTime)cursor.Values[0]!).Ticks, (long)cursor.Values[1]!, cursor.Order)));

    public static KeysetCursor? Decode(string? token)
    {
        if (string.IsNullOrEmpty(token)) return null;

        var payload = JsonSerializer.Deserialize<Payload>(Base64Url.DecodeFromChars(token))
            ?? throw new FormatException("Empty feed token.");
        // Each value must have its key's type: DateTime for CreatedAt, long for Id.
        return new KeysetCursor([new DateTime(payload.CreatedAtTicks, DateTimeKind.Utc), payload.Id], payload.Order);
    }
}

app.MapGet("/products/feed", async (IShopUnitOfWork uow, string? after, CancellationToken ct) =>
{
    KeysetCursor? cursor;
    try { cursor = FeedToken.Decode(after); }
    catch (Exception e) when (e is FormatException or JsonException) { return Results.BadRequest("Invalid feed token."); }

    try
    {
        var slice = await uow.Products.GetSliceAfterAsync(
            spec => spec.Where(p => p.IsActive)
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new ProductRow(p.Id, p.Name, p.Price, p.Stock, p.CreatedAt)),
            cursor,
            pageSize: 30,
            cancellationToken: ct);

        return Results.Ok(new { items = slice.Results, next = FeedToken.Encode(slice.Next) });
    }
    catch (ArgumentException)   // a token from another order, or with values of the wrong type
    {
        return Results.BadRequest("Invalid feed token.");
    }
});
```

- The read filters with `CreatedAt < @last OR (CreatedAt = @last AND Id < @lastId)`, so an index on `(CreatedAt, Id)` serves every page in the same time.
- `next` is `null` on the last page. A product added while the user scrolls appears at the top of a fresh feed, never in the middle of the one being read.
- The token is not signed. It only says where to continue a read the caller is allowed to make anyway, but sign it if clients must not craft their own.
- Sort keys must be non-nullable members of the entity.

Details: [Keyset paging](querying.md#keyset-paging).

---

## Editing with `ETag` / `If-Match`

Two admins open the same product and both save. Without a version check, the second save silently overwrites the first. With `IVersionedEntity`, the version travels to the client as an `ETag`, comes back in `If-Match`, and a stale save fails:

```csharp
app.MapGet("/products/{id:long}", async (long id, IShopUnitOfWork uow, HttpResponse response, CancellationToken ct) =>
{
    var product = await uow.Products.GetByIdAsync(id, cancellationToken: ct);
    if (product is null) return Results.NotFound();

    response.Headers.ETag = $"\"{product.Version}\"";
    return Results.Ok(product);
});

public record UpdateProduct(string Name, decimal Price, int Stock);

app.MapPut("/products/{id:long}", async (
    long id, UpdateProduct body, IShopUnitOfWork uow, HttpRequest request, HttpResponse response, CancellationToken ct) =>
{
    if (!long.TryParse(request.Headers.IfMatch.ToString().Trim('"'), out var version))
        return Results.StatusCode(StatusCodes.Status428PreconditionRequired);

    var product = await uow.Products.GetByIdAsync(id, cancellationToken: ct);
    if (product is null) return Results.NotFound();

    product.Name = body.Name;
    product.Price = body.Price;
    product.Stock = body.Stock;
    product.Version = version;   // the version the client saw, not the one just read
    uow.Products.Update(product);

    try
    {
        await uow.CommitAsync(cancellationToken: ct);
    }
    catch (ConcurrencyException)
    {
        return Results.StatusCode(StatusCodes.Status412PreconditionFailed);
    }

    response.Headers.ETag = $"\"{product.Version}\"";   // incremented by the commit
    return Results.NoContent();
});
```

- Setting `Version` from `If-Match` is the important line. The row just read has the current version, so checking against it would always pass.
- After a conflict, this unit of work still holds the stale entity. Don't retry inside the same request: return 412, and let the client reload (a new request, a new scope) and decide.
- `ModifiedAt` and `ModifiedBy` are stamped by the same commit.

Details: [Optimistic Concurrency](concurrency.md).

---

## Placing an order across several commits

Placing an order inserts the order, needs its generated `Id` for the lines, and reduces stock. Either all of it is saved, or none of it is. `ExecuteInTransactionAsync` runs the work in one transaction and, with `EnableRetryOnFailure`, retries the whole delegate after a transient failure:

```csharp
public record PlaceOrder(Guid CustomerId, IReadOnlyList<(long ProductId, int Quantity)> Lines);

public sealed class OutOfStockException(long productId) : Exception($"Product {productId} is out of stock.");

public sealed class OrderService(IShopUnitOfWork uow)
{
    public Task<long> PlaceAsync(PlaceOrder command, CancellationToken ct) =>
        uow.ExecuteInTransactionAsync(async ct =>
        {
            // Everything is read and staged inside the delegate, so a retry starts from scratch.
            var products = (await uow.Products.GetByIdsAsync(command.Lines.Select(l => l.ProductId), cancellationToken: ct))
                .ToDictionary(p => p.Id);

            var order = new Order { CustomerId = command.CustomerId };
            var lines = new List<OrderLine>();
            foreach (var (productId, quantity) in command.Lines)
            {
                if (!products.TryGetValue(productId, out var product) || product.Stock < quantity)
                    throw new OutOfStockException(productId);   // rolls back; nothing is saved

                product.Stock -= quantity;
                order.Total += product.Price * quantity;
                lines.Add(new OrderLine { ProductId = productId, Quantity = quantity, UnitPrice = product.Price });
            }

            await uow.Orders.AddAsync(order, ct);
            uow.Products.UpdateRange(products.Values);
            await uow.CommitAsync(cancellationToken: ct);    // order.Id is set; stock checked against Version

            foreach (var line in lines) line.OrderId = order.Id;
            await uow.OrderLines.AddRangeAsync(lines, ct);
            await uow.CommitAsync(cancellationToken: ct);

            return order.Id;
        }, cancellationToken: ct);
}
```

- `Product` is versioned, so two customers buying the last item can't both succeed: the second commit throws `ConcurrencyException`, the transaction rolls back, and the caller can try again in a new request. A `ConcurrencyException` is not retried by the execution strategy.
- With navigations (`Order.Lines`), EF Core would save the order and its lines in one commit. The two commits here show the pattern for work that needs a generated key between steps, such as writing an outbox message or calling another repository's custom method.
- A service that calls `PlaceAsync` inside its own `ExecuteInTransactionAsync` joins that transaction instead of opening a second one.
- After a failed transaction, discard the unit of work: the entities in memory no longer match the database.

Details: [Transactions](transactions.md), [EF Core — Transactions](../RapidRepo.EntityFrameworkCore/entity-framework-core.md#transactions).

---

## A trash bin: delete, list, restore, purge

`Product` is soft-deletable, so `Delete` hides a product instead of removing it. A trash bin lists the hidden ones, restores them, and purges them for good:

```csharp
var trash = app.MapGroup("/admin/products/trash");

app.MapDelete("/admin/products/{id:long}", async (long id, IShopUnitOfWork uow, CancellationToken ct) =>
{
    await uow.Products.DeleteByIdAsync(id, ct);   // sets DeletedAt/DeletedBy at commit
    await uow.CommitAsync(cancellationToken: ct);
    return Results.NoContent();
});

trash.MapGet("/", async (IShopUnitOfWork uow, int page = 1, CancellationToken ct = default) =>
    Results.Ok(await uow.Products.GetAllPagedAsync(
        spec => spec.Where(p => p.DeletedAt != null).OrderByDescending(p => p.DeletedAt),
        pageIndex: page,
        pageSize: 50,
        options: new ReadOptions { IncludeDeleted = true },
        cancellationToken: ct)));

trash.MapPost("/{id:long}/restore", async (long id, IShopUnitOfWork uow, CancellationToken ct) =>
{
    await uow.Products.RestoreByIdAsync(id, cancellationToken: ct);   // finds deleted rows by default
    await uow.CommitAsync(cancellationToken: ct);
    return Results.NoContent();
});

trash.MapDelete("/{id:long}", async (long id, IShopUnitOfWork uow, CancellationToken ct) =>
{
    await uow.Products.HardDeleteByIdAsync(id, includeDeleted: true, cancellationToken: ct);   // gone for good
    await uow.CommitAsync(cancellationToken: ct);
    return Results.NoContent();
});
```

- `IncludeDeleted` returns deleted *and* visible rows, so the list filters on `DeletedAt != null` itself.
- `HardDeleteByIdAsync` only reaches visible rows unless you pass `includeDeleted: true`, so a typo in the trash endpoint can't purge a live product.
- `DeletedAt` and `DeletedBy` are stamped only on the transition. Editing a product in the trash keeps who deleted it and when.
- Order lines still reference a purged product. Either keep products soft-deleted for good, or configure the foreign key's delete behaviour.

Details: [Soft Delete](soft-delete.md).

---

## A nightly job over every tenant

In a multi-tenant app, a request has a tenant, and a background job doesn't. A job that works through every tenant opens an [override](multi-tenancy.md#acting-as-one-tenant) per tenant, in its own DI scope, so each tenant gets a fresh `DbContext` and one tenant's tracked entities never reach another's commit:

```csharp
public sealed class CloseStaleCartsJob(
    IServiceScopeFactory scopes, ITenantDirectory tenants, ILogger<CloseStaleCartsJob> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(24));
        do
        {
            foreach (var tenantId in await tenants.GetActiveTenantIdsAsync(stoppingToken))
            {
                await using var scope = scopes.CreateAsyncScope();
                var tenantScope = scope.ServiceProvider.GetRequiredService<ITenantScope<Guid>>();
                var uow = scope.ServiceProvider.GetRequiredService<IShopUnitOfWork>();

                using (tenantScope.Override(tenantId))
                {
                    try
                    {
                        var cutoff = DateTime.UtcNow.AddDays(-30);
                        var stale = (await uow.Carts.GetAllAsync(c => c.ModifiedAt < cutoff, cancellationToken: stoppingToken)).ToList();
                        foreach (var cart in stale) cart.Status = "Closed";
                        uow.Carts.UpdateRange(stale);
                        await uow.CommitAsync(userId: SystemUsers.Jobs, cancellationToken: stoppingToken);
                    }
                    catch (Exception e) when (e is not OperationCanceledException)
                    {
                        logger.LogError(e, "Closing stale carts failed for tenant {TenantId}", tenantId);
                    }
                }
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
```

- This recipe assumes the shop is multi-tenant: `Cart` is a tenant entity (`public class Cart : BaseAuditableEntity<long, Guid>, ITenantEntity<Guid>` with a `Status`), the context is set up as in [EF Core — Tenant query filters](../RapidRepo.EntityFrameworkCore/entity-framework-core.md#tenant-query-filters), and a tenant provider is registered, which also registers `ITenantScope<Guid>`. `ITenantDirectory` is your own list of tenants, for example a table that is not a tenant entity.
- Inside the override, reads see only that tenant's rows and the commit checks every row against it, as in a request.
- The job passes its system user explicitly. With `RequireCurrentUser`, a commit without a user would throw, because there is no signed-in user.
- One failing tenant is logged and the job moves on. Without the `try`, one bad row would stop the job for every tenant after it.
- Reach for a [host scope](multi-tenancy.md#acting-across-tenants) only for work that is truly cross-tenant, such as a report over all rows. Every host scope is logged.

Details: [Multi-Tenancy](multi-tenancy.md).

---

## Mapping RapidRepo exceptions to HTTP responses

Rather than a `try`/`catch` in every endpoint, map the exceptions once:

```csharp
public sealed class RapidRepoExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        (int status, string title)? mapped = exception switch
        {
            ConcurrencyException => (StatusCodes.Status409Conflict, "The resource was changed by someone else. Reload it and try again."),
            TenantViolationException => (StatusCodes.Status404NotFound, "Not found."),
            OutOfStockException e => (StatusCodes.Status409Conflict, e.Message),
            _ => null,
        };
        if (mapped is not { } m) return false;

        context.Response.StatusCode = m.status;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = { Status = m.status, Title = m.title },
            Exception = exception,
        });
    }
}

// Program.cs
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<RapidRepoExceptionHandler>();
app.UseExceptionHandler();
```

- `TenantViolationException` maps to 404 rather than 403, so a caller can't tell another tenant's id from one that doesn't exist. Log it: it means a bug or a probe.
- `ConcurrencyException` maps to 409 here; the [`If-Match` endpoint](#editing-with-etag--if-match) still returns 412 itself, because there the client sent a precondition.
- Keep a `RapidRepoConfigurationException` unmapped. It means the app is misconfigured, and the startup validation should have stopped it already.

---

## Testing with a fixed clock

Audit fields are stamped from a `TimeProvider`. Give the unit of work a fake one, and the test can assert exact times. With `Microsoft.Extensions.TimeProvider.Testing` and SQLite in memory:

```csharp
public sealed class TestUnitOfWork(ShopDbContext db, TimeProvider clock)
    : EfUnitOfWork<Guid>(db, new UnitOfWorkDependencies<Guid> { TimeProvider = clock })
{
    public IRepository<Product, long> Products => GetRepository<Product, long>();
}

[Fact]
public async Task Update_StampsModifiedAt_WithTheCommitTime()
{
    await using var connection = new SqliteConnection("DataSource=:memory:");
    await connection.OpenAsync();
    await using var db = new ShopDbContext(new DbContextOptionsBuilder<ShopDbContext>().UseSqlite(connection).Options);
    await db.Database.EnsureCreatedAsync();

    var clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 9, 0, 0, TimeSpan.Zero));
    var uow = new TestUnitOfWork(db, clock);
    var products = uow.Products;
    var admin = Guid.NewGuid();

    var product = new Product { Name = "Mug", Price = 8m, IsActive = true };
    products.Add(product);
    await uow.CommitAsync(userId: admin);

    clock.Advance(TimeSpan.FromHours(2));
    product.Price = 9m;
    products.Update(product);
    await uow.CommitAsync(userId: admin);

    product.CreatedAt.Should().Be(new DateTime(2026, 1, 1, 9, 0, 0));
    product.ModifiedAt.Should().Be(new DateTime(2026, 1, 1, 11, 0, 0));
    product.ModifiedBy.Should().Be(admin);
    product.Version.Should().Be(1);
}
```

- Use SQLite or your real database rather than EF Core InMemory for anything involving transactions or concurrency: InMemory has no transactions, and saves part of a commit that fails.
- The test unit of work takes no service provider, so it passes the user to each commit.
- For a service test that needs no database at all, [`RapidRepo.Testing`](../RapidRepo.Testing/in-memory-provider.md) runs the same rules in memory, transactions included.

Details: [Auditing — Controlling the clock](auditing.md#controlling-the-clock).
