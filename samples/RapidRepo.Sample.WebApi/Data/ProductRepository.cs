using RapidRepo.EntityFrameworkCore;
using RapidRepo.Repositories;
using RapidRepo.Repositories.Interfaces;

namespace RapidRepo.Sample.Data;

/// <summary>
/// A custom repository. Because it covers <see cref="Product"/>, the generated unit of work exposes it as
/// <c>Products</c> (the name comes from the interface: strip <c>I</c> and <c>Repository</c>, pluralize) instead of a
/// generic <c>IRepository&lt;Product, long&gt;</c> for the <c>DbSet</c>.
/// </summary>
public interface IProductRepository : IRepository<Product, long>
{
    Task<IEnumerable<Product>> GetLowStockAsync(int threshold, CancellationToken cancellationToken = default);
}

/// <summary>Registered in DI by <c>ScanAssembliesContaining&lt;ProductRepository&gt;()</c>.</summary>
public class ProductRepository(ShopDbContext db) : EfRepository<Product, long>(db), IProductRepository
{
    public Task<IEnumerable<Product>> GetLowStockAsync(int threshold, CancellationToken cancellationToken = default)
        => GetAllAsync(
            Specification<Product>.Where(p => p.IsActive && p.Stock < threshold).OrderBy(p => p.Stock).ThenBy(p => p.Name),
            cancellationToken: cancellationToken);
}
