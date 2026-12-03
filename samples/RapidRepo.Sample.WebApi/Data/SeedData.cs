namespace RapidRepo.Sample.Data;

public static class SystemUsers
{
    /// <summary>The user stamped on rows written at startup, when nobody is signed in.</summary>
    public static readonly Guid Seed = new("00000000-0000-0000-0000-00000000005e");
}

public static class SeedData
{
    public static async Task SeedAsync(IShopUnitOfWork uow, CancellationToken cancellationToken = default)
    {
        var mugs = new Category { Name = "Mugs" };
        var teas = new Category { Name = "Tea" };
        await uow.Categories.AddRangeAsync([mugs, teas], cancellationToken);
        await uow.CommitAsync(userId: SystemUsers.Seed, cancellationToken: cancellationToken);   // assigns the ids

        await uow.Products.AddRangeAsync(
        [
            new Product { Name = "Enamel mug", CategoryId = mugs.Id, Price = 12m, Stock = 40 },
            new Product { Name = "Stoneware mug", CategoryId = mugs.Id, Price = 18m, Stock = 3 },
            new Product { Name = "Travel mug", CategoryId = mugs.Id, Price = 24m, Stock = 15 },
            new Product { Name = "Assam, 250 g", CategoryId = teas.Id, Price = 9.5m, Stock = 60 },
            new Product { Name = "Darjeeling, 100 g", CategoryId = teas.Id, Price = 14m, Stock = 2 },
            new Product { Name = "Sencha, 100 g", CategoryId = teas.Id, Price = 11m, Stock = 25 },
        ], cancellationToken);

        // No signed-in user at startup, and strict mode is on, so the seed passes its own user.
        await uow.CommitAsync(userId: SystemUsers.Seed, cancellationToken: cancellationToken);
    }
}
