using Microsoft.EntityFrameworkCore;
using RapidRepo.Extensions;

namespace RapidRepo.Sample.Data;

public class ShopDbContext(DbContextOptions<ShopDbContext> options) : DbContext(options)
{
    // Every public DbSet whose entity derives from BaseEntity<TKey> becomes a property on the generated unit of work.
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        // Makes IVersionedEntity.Version a concurrency token.
        => configurationBuilder.AddConcurrencyTokens();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // SQLite can't order by decimal; a real database doesn't need this.
        modelBuilder.Entity<Product>().Property(p => p.Price).HasConversion<double>();
        modelBuilder.Entity<Order>().Property(o => o.Total).HasConversion<double>();
        modelBuilder.Entity<OrderLine>().Property(l => l.UnitPrice).HasConversion<double>();

        // Hides soft-deleted products from every read unless ReadOptions.IncludeDeleted is set.
        modelBuilder.AddSoftDeleteQueryFilters();
    }
}
