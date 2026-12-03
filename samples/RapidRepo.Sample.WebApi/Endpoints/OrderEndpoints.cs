using RapidRepo.Repositories;
using RapidRepo.Sample.Data;
using RapidRepo.Sample.Infrastructure;

namespace RapidRepo.Sample.Endpoints;

public record OrderLineInput(long ProductId, int Quantity);
public record PlaceOrder(Guid CustomerId, IReadOnlyList<OrderLineInput> Lines);

public sealed class OutOfStockException(long productId) : Exception($"Product {productId} is out of stock.");

public static class OrderEndpoints
{
    public static void MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var orders = app.MapGroup("/orders").WithTags("Orders");

        orders.MapGet("/{id:long}", GetAsync);
        orders.MapPost("/", PlaceAsync).AddEndpointFilter<RequireUserFilter>();
    }

    private static async Task<IResult> GetAsync(long id, IShopUnitOfWork uow, CancellationToken ct)
    {
        var order = await uow.Orders.GetByIdAsync(id, cancellationToken: ct);
        if (order is null) return Results.NotFound();

        var lines = await uow.OrderLines.GetAllAsync(
            Specification<OrderLine>.Where(l => l.OrderId == id).OrderBy(l => l.Id), cancellationToken: ct);

        return Results.Ok(new { order, lines });
    }

    /// <summary>
    /// Inserts the order, then its lines (which need the order's generated id), and reduces stock: all of it in one
    /// transaction, so a failure part-way saves nothing.
    /// </summary>
    private static async Task<IResult> PlaceAsync(PlaceOrder command, IShopUnitOfWork uow, CancellationToken ct)
    {
        if (command.Lines.Count == 0 || command.Lines.Any(l => l.Quantity <= 0))
            return Results.BadRequest("An order needs at least one line, each with a positive quantity.");

        var orderId = await uow.ExecuteInTransactionAsync(async ct =>
        {
            // Read and stage everything inside the delegate, so a retry after a transient failure starts from scratch.
            var products = (await uow.Products.GetByIdsAsync(command.Lines.Select(l => l.ProductId), cancellationToken: ct))
                .ToDictionary(p => p.Id);

            var order = new Order { CustomerId = command.CustomerId };
            var lines = new List<OrderLine>();
            foreach (var line in command.Lines)
            {
                if (!products.TryGetValue(line.ProductId, out var product) || product.Stock < line.Quantity)
                    throw new OutOfStockException(line.ProductId);   // rolls back; nothing is saved

                product.Stock -= line.Quantity;
                order.Total += product.Price * line.Quantity;
                lines.Add(new OrderLine { ProductId = product.Id, Quantity = line.Quantity, UnitPrice = product.Price });
            }

            await uow.Orders.AddAsync(order, ct);
            uow.Products.UpdateRange(products.Values);
            await uow.CommitAsync(cancellationToken: ct);   // order.Id is set; stock is checked against Version

            foreach (var line in lines) line.OrderId = order.Id;
            await uow.OrderLines.AddRangeAsync(lines, ct);
            await uow.CommitAsync(cancellationToken: ct);

            return order.Id;
        }, cancellationToken: ct);

        return Results.Created($"/orders/{orderId}", new { id = orderId });
    }
}
