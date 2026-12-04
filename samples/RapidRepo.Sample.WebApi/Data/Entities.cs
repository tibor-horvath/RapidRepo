using RapidRepo.Entities;
using RapidRepo.Entities.Interfaces;

namespace RapidRepo.Sample.Data;

/// <summary>A plain entity: an id and nothing else from RapidRepo.</summary>
public class Category : BaseEntity<long>
{
    public string Name { get; set; } = "";
}

/// <summary>
/// Audited (CreatedAt/By, ModifiedAt/By), soft-deletable (DeletedAt/By) and versioned for optimistic concurrency.
/// </summary>
public class Product : BaseAuditableDeletableEntity<long, Guid>, IVersionedEntity
{
    public string Name { get; set; } = "";
    public long CategoryId { get; set; }
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public bool IsActive { get; set; } = true;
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
