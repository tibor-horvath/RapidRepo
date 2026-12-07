using RapidRepo.Attributes;
using RapidRepo.Entities;
using RapidRepo.Repositories.Interfaces;
using RapidRepo.UnitOfWork;

namespace RapidRepo.Testing.Tests.TestData;

/// <summary>An auditable, soft-deletable product with a <see cref="long"/> key.</summary>
public class Product : BaseAuditableDeletableEntity<long, Guid>
{
    public string Name { get; set; } = "";

    public decimal Price { get; set; }

    public string? Sku { get; set; }

    /// <summary>A navigation: not stored by the in-memory store.</summary>
    public Supplier? Supplier { get; set; }

    public long? SupplierId { get; set; }

    /// <summary>An owned value object, copied deeply.</summary>
    public Dimensions Size { get; set; } = new();

    /// <summary>A get-only collection of values.</summary>
    public List<string> Labels { get; } = [];

    /// <summary>A get-only collection of entities: a navigation.</summary>
    public ICollection<Review> Reviews { get; } = new List<Review>();
}

/// <summary>Owned by a <see cref="Product"/>.</summary>
public class Dimensions
{
    public int Width { get; set; }

    public int Height { get; set; }
}

public class Supplier : BaseEntity<long>
{
    public string Name { get; set; } = "";
}

public class Review : BaseEntity<Guid>
{
    public long ProductId { get; set; }

    public string Text { get; set; } = "";
}

/// <summary>An entity whose key the store can't generate.</summary>
public class Country : BaseEntity<string>
{
    public string Name { get; set; } = "";
}

/// <summary>An entity with a custom key type.</summary>
public class Ticket : BaseEntity<short>
{
    public string Title { get; set; } = "";
}

/// <summary>The application's unit-of-work interface, the way a service depends on it.</summary>
[GenerateUnitOfWork(typeof(Product), typeof(Supplier))]
public partial interface IShopUnitOfWork : IUnitOfWork<Guid>;

/// <summary>A service under test: depends only on the application's interface.</summary>
public sealed class ProductService(IShopUnitOfWork unitOfWork)
{
    public async Task DiscontinueAsync(long productId, Guid userId)
    {
        await unitOfWork.Products.DeleteByIdAsync(productId);
        await unitOfWork.CommitAsync(userId);
    }

    public void Reprice(long productId, decimal price)
    {
        // Read, change in place, commit: relies on tracking, as services written against EF Core do.
        unitOfWork.Products.GetById(productId)!.Price = price;
        unitOfWork.Commit();
    }
}

/// <summary>The in-memory implementation of the application's interface, generated, as a test project declares it.</summary>
[GenerateUnitOfWork]
public partial class TestShopUnitOfWork(InMemoryStore store, TimeProvider? clock = null)
    : InMemoryUnitOfWork<Guid>(store, Guid.Empty, timeProvider: clock), IShopUnitOfWork;

/// <summary>Shorthands.</summary>
public static class ShopExtensions
{
    public static IRepository<Product, long> ProductRepository(this InMemoryUnitOfWork<Guid> unitOfWork) => unitOfWork.Repository<Product, long>();
}
