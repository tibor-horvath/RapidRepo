using AwesomeAssertions;
using RapidRepo.Repositories;
using RapidRepo.Testing.Tests.TestData;
using Ticket = RapidRepo.Testing.Tests.TestData.Ticket;

namespace RapidRepo.Testing.Tests;

public class SeedingTests
{
    private static readonly Guid OtherUser = Guid.NewGuid();
    private static readonly DateTime Yesterday = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private readonly InMemoryStore _store = new();

    [Fact]
    public void Seed_StoresEntitiesExactlyAsGiven_WithoutStamping()
    {
        _store.Seed(new Product { Id = 1, Name = "Gone", CreatedAt = Yesterday, CreatedBy = OtherUser, DeletedAt = Yesterday, DeletedBy = OtherUser });

        var row = _store.Rows<Product>().Single();
        row.CreatedBy.Should().Be(OtherUser);
        row.CreatedAt.Should().Be(Yesterday, "seeding stamps no audit fields");
        row.ModifiedAt.Should().BeNull();
        row.DeletedAt.Should().Be(Yesterday);
        row.DeletedBy.Should().Be(OtherUser);
    }

    [Fact]
    public void Seed_GeneratesMissingKeys_AndWritesThemBack()
    {
        var product = new Product { Name = "Widget" };
        var review = new Review { Text = "Great" };

        _store.Seed(product, review);

        product.Id.Should().NotBe(0);
        review.Id.Should().NotBe(Guid.Empty);
        _store.Rows<Product>().Single().Id.Should().Be(product.Id);
    }

    [Fact]
    public void Seed_KeepsExplicitKeys_AndLaterInsertsNeverCollideWithThem()
    {
        _store.Seed(new Product { Id = 41, Name = "Seeded" });
        var unitOfWork = new InMemoryUnitOfWork<Guid>(_store, Guid.Empty);
        var added = new Product { Name = "Added" };

        unitOfWork.ProductRepository().Add(added);
        unitOfWork.Commit();

        added.Id.Should().Be(42);
    }

    [Fact]
    public void Seed_ADuplicateKey_Throws_AndStoresNothingOfTheCall()
    {
        _store.Seed(new Product { Id = 1, Name = "First" });

        var seed = () => _store.Seed(new Product { Id = 2, Name = "Fine" }, new Product { Id = 1, Name = "Duplicate" });

        seed.Should().Throw<InvalidOperationException>().WithMessage("*Product*'1'*");
        _store.Rows<Product>().Select(p => p.Name).Should().Equal("First");
    }

    [Fact]
    public void Seed_TheSameKeyTwiceInOneCall_Throws()
    {
        var seed = () => _store.Seed(new Product { Id = 7 }, new Product { Id = 7 });

        seed.Should().Throw<InvalidOperationException>();
        _store.Rows<Product>().Should().BeEmpty();
    }

    [Fact]
    public void Seed_KeepsACopy_SoLaterChangesToTheGivenObjectDontLeakIn()
    {
        var product = new Product { Name = "Original" };
        _store.Seed(product);

        product.Name = "Changed afterwards";

        _store.Rows<Product>().Single().Name.Should().Be("Original");
    }

    [Fact]
    public void Seed_IsVisibleToUnitsOfWorkOpenedBefore()
    {
        var unitOfWork = new InMemoryUnitOfWork<Guid>(_store, Guid.Empty);

        _store.Seed(new Product { Name = "Late" });

        unitOfWork.ProductRepository().Count().Should().Be(1);
    }

    [Fact]
    public void Seed_SoftDeletedRows_AreHiddenFromReads_LikeAnyOther()
    {
        _store.Seed(new Product { Name = "Live" }, new Product { Name = "Gone", DeletedAt = Yesterday });
        var products = new InMemoryUnitOfWork<Guid>(_store, Guid.Empty).ProductRepository();

        products.GetAll().Select(p => p.Name).Should().Equal("Live");
        products.Count(options: new ReadOptions { IncludeDeleted = true }).Should().Be(2);
    }

    [Fact]
    public void Seed_AKeyTheStoreCantGenerate_Throws()
    {
        var seed = () => _store.Seed(new Country { Name = "Nowhere" });

        seed.Should().Throw<InvalidOperationException>().WithMessage("*String*UseKeyGenerator*");
    }

    [Fact]
    public void Seed_AnEnumerableOfMixedTypes_StoresEach()
    {
        _store.Seed(new List<object> { new Product { Name = "P" }, new Supplier { Name = "S" }, new Country { Id = "HU", Name = "Hungary" } });

        _store.Rows<Product>().Should().ContainSingle();
        _store.Rows<Supplier>().Should().ContainSingle();
        _store.Rows<Country>().Single().Id.Should().Be("HU");
    }

    [Fact]
    public async Task Seed_DuringATransaction_WritesTheCommittedRows()
    {
        var unitOfWork = new InMemoryUnitOfWork<Guid>(_store, Guid.Empty);

        await using (await unitOfWork.BeginTransactionAsync())
        {
            _store.Seed(new Product { Name = "Seeded" });
        }

        _store.Rows<Product>().Should().ContainSingle("the rollback discards the transaction's writes only");
    }

    [Fact]
    public void Seed_GeneratedAndExplicitKeys_InEitherOrder_KeepEveryRow()
    {
        var reversed = new InMemoryStore();

        _store.Seed(new Product { Name = "Generated" }, new Product { Id = 1, Name = "Explicit" });
        reversed.Seed(new Product { Id = 1, Name = "Explicit" }, new Product { Name = "Generated" });

        _store.Rows<Product>().Select(p => p.Name).Should().BeEquivalentTo(["Generated", "Explicit"]);
        reversed.Rows<Product>().Select(p => p.Name).Should().BeEquivalentTo(["Generated", "Explicit"]);
    }

    [Fact]
    public void Seed_ThatFails_TakesBackTheKeysItGenerated()
    {
        var store = new InMemoryStore(options => options.UseKeyGenerator(() => new FixedKeyGenerator(7)));
        store.Seed(new Ticket { Id = 7, Title = "Taken" });
        var ticket = new Ticket { Title = "Collides" };

        var seed = () => store.Seed(ticket);

        seed.Should().Throw<InvalidOperationException>().WithMessage("*'7'*");
        ticket.Id.Should().Be(0);
        store.Rows<Ticket>().Select(t => t.Title).Should().Equal("Taken");
    }

    [Fact]
    public void Options_CantChange_OnceTheStoreIsCreated()
    {
        InMemoryStoreOptions? kept = null;
        _ = new InMemoryStore(options => kept = options);

        Action change = () => kept!.StrictConditions = false;

        change.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void ACloner_ThatUsesItsStore_Throws_InsteadOfHanging()
    {
        InMemoryStore? store = null;
        store = new InMemoryStore(options => options.Cloner = new StoreReadingCloner(() => store!));

        var seed = () => store.Seed(new Product());

        seed.Should().Throw<InvalidOperationException>().WithMessage("*must not*");
    }

    [Fact]
    public void Rows_ReturnsCopies()
    {
        _store.Seed(new Product { Name = "Stored" });

        _store.Rows<Product>().Single().Name = "Changed";

        _store.Rows<Product>().Single().Name.Should().Be("Stored");
    }

    private sealed class FixedKeyGenerator(short key) : IKeyGenerator<short>
    {
        public short Next() => key;

        public void Observe(short observed)
        {
        }
    }

    private sealed class StoreReadingCloner(Func<InMemoryStore> store) : IEntityCloner
    {
        public object Clone(object entity)
        {
            _ = store().Rows<Product>();
            return EntityCloner.Default.Clone(entity);
        }

        public bool AreEqual(object original, object current) => EntityCloner.Default.AreEqual(original, current);
    }
}
