using RapidRepo.Concurrency;
using RapidRepo.Dtos;
using RapidRepo.Repositories;
using RapidRepo.Sample.Data;
using RapidRepo.Sample.Infrastructure;

namespace RapidRepo.Sample.Endpoints;

public record ProductRow(long Id, string Name, decimal Price, int Stock);
public record ProductInput(string Name, long CategoryId, decimal Price, int Stock);

public static class ProductEndpoints
{
    public static void MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        var products = app.MapGroup("/products").WithTags("Products");
        var writes = products.MapGroup("").AddEndpointFilter<RequireUserFilter>();

        products.MapGet("/", ListAsync);
        products.MapGet("/low-stock", LowStockAsync);
        products.MapGet("/{id:long}", GetAsync);
        products.MapGet("/trash", TrashAsync);
        writes.MapPost("/", CreateAsync);
        writes.MapPut("/{id:long}", UpdateAsync);
        writes.MapDelete("/{id:long}", DeleteAsync);
        writes.MapPost("/{id:long}/restore", RestoreAsync);
    }

    /// <summary>A page of products, sorted by a column the caller picks from a fixed list.</summary>
    private static async Task<IResult> ListAsync(
        IShopUnitOfWork uow, int page = 1, int size = 10, string sort = "name", bool desc = false, CancellationToken ct = default)
    {
        size = Math.Clamp(size, 1, 100);

        // Map the accepted sort values to specifications, so the column name never reaches the query.
        var active = Specification<Product>.Where(p => p.IsActive);
        var ordered = (sort, desc) switch
        {
            ("name", false) => active.OrderBy(p => p.Name),
            ("name", true) => active.OrderByDescending(p => p.Name),
            ("price", false) => active.OrderBy(p => p.Price).ThenBy(p => p.Name),
            ("price", true) => active.OrderByDescending(p => p.Price).ThenBy(p => p.Name),
            _ => null,
        };
        if (ordered is null)
            return Results.BadRequest($"Unknown sort '{sort}'. Use 'name' or 'price'.");

        // The projection runs in the database, and paging runs a COUNT plus the page.
        Paged<ProductRow> result = await uow.Products.GetAllPagedAsync(
            ordered.Select(p => new ProductRow(p.Id, p.Name, p.Price, p.Stock)),
            pageIndex: page,
            pageSize: size,
            cancellationToken: ct);

        return Results.Ok(result);
    }

    /// <summary>Calls a method of the custom <see cref="IProductRepository"/> through the generated property.</summary>
    private static async Task<IResult> LowStockAsync(IShopUnitOfWork uow, int threshold = 5, CancellationToken ct = default)
    {
        var products = await uow.Products.GetLowStockAsync(threshold, ct);
        return Results.Ok(products.Select(p => new ProductRow(p.Id, p.Name, p.Price, p.Stock)));
    }

    /// <summary>Returns the product with its version as an <c>ETag</c>, for the <c>If-Match</c> of a later update.</summary>
    private static async Task<IResult> GetAsync(long id, IShopUnitOfWork uow, HttpResponse response, CancellationToken ct)
    {
        var product = await uow.Products.GetByIdAsync(id, cancellationToken: ct);
        if (product is null) return Results.NotFound();

        response.Headers.ETag = $"\"{product.Version}\"";
        return Results.Ok(product);
    }

    private static async Task<IResult> CreateAsync(ProductInput input, IShopUnitOfWork uow, CancellationToken ct)
    {
        if (await uow.Categories.GetByIdAsync(input.CategoryId, cancellationToken: ct) is null)
            return Results.BadRequest($"Category {input.CategoryId} does not exist.");

        var product = new Product { Name = input.Name, CategoryId = input.CategoryId, Price = input.Price, Stock = input.Stock };
        await uow.Products.AddAsync(product, ct);
        await uow.CommitAsync(cancellationToken: ct);   // CreatedBy = the X-User-Id user; product.Id is set

        return Results.Created($"/products/{product.Id}", product);
    }

    /// <summary>An update that fails with 412 when someone else saved the product since the caller read it.</summary>
    private static async Task<IResult> UpdateAsync(
        long id, ProductInput input, IShopUnitOfWork uow, HttpRequest request, HttpResponse response, CancellationToken ct)
    {
        if (!long.TryParse(request.Headers.IfMatch.ToString().Trim('"'), out var version))
            return Results.StatusCode(StatusCodes.Status428PreconditionRequired);

        var product = await uow.Products.GetByIdAsync(id, cancellationToken: ct);
        if (product is null) return Results.NotFound();

        product.Name = input.Name;
        product.CategoryId = input.CategoryId;
        product.Price = input.Price;
        product.Stock = input.Stock;
        product.Version = version;   // the version the client saw, not the one just read
        uow.Products.Update(product);

        try
        {
            await uow.CommitAsync(cancellationToken: ct);   // ModifiedAt/By stamped, Version incremented
        }
        catch (ConcurrencyException)
        {
            return Results.StatusCode(StatusCodes.Status412PreconditionFailed);
        }

        response.Headers.ETag = $"\"{product.Version}\"";
        return Results.NoContent();
    }

    /// <summary>A soft delete: the row stays, with DeletedAt/By set, and reads stop returning it.</summary>
    private static async Task<IResult> DeleteAsync(long id, IShopUnitOfWork uow, CancellationToken ct)
    {
        await uow.Products.DeleteByIdAsync(id, ct);
        await uow.CommitAsync(cancellationToken: ct);
        return Results.NoContent();
    }

    /// <summary>Soft-deleted products: <see cref="ReadOptions.IncludeDeleted"/> lifts the query filter.</summary>
    private static async Task<IResult> TrashAsync(IShopUnitOfWork uow, CancellationToken ct)
    {
        var deleted = await uow.Products.GetAllAsync(
            Specification<Product>.Where(p => p.DeletedAt != null).OrderByDescending(p => p.DeletedAt),
            options: new ReadOptions { IncludeDeleted = true },
            cancellationToken: ct);

        return Results.Ok(deleted.Select(p => new { p.Id, p.Name, p.DeletedAt, p.DeletedBy }));
    }

    private static async Task<IResult> RestoreAsync(long id, IShopUnitOfWork uow, CancellationToken ct)
    {
        await uow.Products.RestoreByIdAsync(id, cancellationToken: ct);   // finds deleted rows by default
        await uow.CommitAsync(cancellationToken: ct);
        return Results.NoContent();
    }
}
