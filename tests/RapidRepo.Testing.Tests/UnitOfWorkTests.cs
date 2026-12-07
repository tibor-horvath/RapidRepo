using AwesomeAssertions;
using RapidRepo.Concurrency;
using RapidRepo.Repositories;
using RapidRepo.Testing.Conformance;
using RapidRepo.Testing.Tests.TestData;
using Ticket = RapidRepo.Testing.Tests.TestData.Ticket;

namespace RapidRepo.Testing.Tests;

/// <summary>Behaviour of the in-memory unit of work that the conformance suite can't pin down for every provider.</summary>
public class UnitOfWorkTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    private readonly InMemoryStore _store = new();
    private readonly ConformanceClock _clock = new(new DateTime(2026, 5, 1, 12, 0, 0, DateTimeKind.Utc));

    // ── The issue's example, end to end ────────────────────────────────────────

    [Fact]
    public async Task AServiceDependingOnTheGeneratedInterface_RunsAgainstTheGeneratedInMemoryUnitOfWork()
    {
        var product = new Product { Name = "Widget", Price = 12m };
        _store.Seed(product);

        await new ProductService(new TestShopUnitOfWork(_store, _clock)).DiscontinueAsync(product.Id, UserId);

        var stored = new TestShopUnitOfWork(_store).Products.GetById(product.Id, new ReadOptions { IncludeDeleted = true })!;
        stored.DeletedAt.Should().Be(_clock.UtcNow);
        stored.DeletedBy.Should().Be(UserId);
    }

    [Fact]
    public void ReadModifyCommit_WithoutUpdate_IsPersisted()
    {
        var product = new Product { Name = "Widget", Price = 12m };
        _store.Seed(product);

        new ProductService(new TestShopUnitOfWork(_store)).Reprice(product.Id, 15m);

        _store.Rows<Product>().Single().Price.Should().Be(15m);
    }

    // ── Updates write what changed ─────────────────────────────────────────────

    [Fact]
    public void SoftDelete_OfAStubInstance_KeepsTheOtherColumns()
    {
        _store.Seed(new Product { Id = 1, Name = "Keep me", Price = 3 });
        var unitOfWork = UnitOfWork();

        // Only the key is known: as with EF Core, only the deletion marks are written.
        unitOfWork.ProductRepository().Delete(new Product { Id = 1 });
        unitOfWork.Commit(UserId);

        var row = _store.Rows<Product>().Single();
        row.Name.Should().Be("Keep me");
        row.Price.Should().Be(3);
        row.DeletedBy.Should().Be(UserId);
    }

    [Fact]
    public void TrackedChange_DoesNotOverwriteAColumnAnotherUnitOfWorkChanged()
    {
        _store.Seed(new Product { Id = 1, Name = "Name", Price = 1 });
        var first = UnitOfWork();
        var second = UnitOfWork();
        var mine = first.ProductRepository().GetById(1)!;
        var theirs = second.ProductRepository().GetById(1)!;

        theirs.Price = 2;
        second.Commit();
        mine.Name = "Renamed";
        first.Commit();

        var row = _store.Rows<Product>().Single();
        row.Name.Should().Be("Renamed");
        row.Price.Should().Be(2, "only the changed column is written for a tracked entity");
    }

    [Fact]
    public void ExplicitUpdate_WritesTheWholeRow()
    {
        _store.Seed(new Product { Id = 1, Name = "Name", Price = 1 });
        var unitOfWork = UnitOfWork();

        unitOfWork.ProductRepository().Update(new Product { Id = 1, Name = "From a request" });
        unitOfWork.Commit();

        _store.Rows<Product>().Single().Price.Should().Be(0);
    }

    [Fact]
    public void Update_OfASecondInstanceWithATrackedKey_Throws_LikeEfCore()
    {
        _store.Seed(new Product { Id = 1 });
        var products = UnitOfWork().ProductRepository();
        _ = products.GetById(1);

        var update = () => products.Update(new Product { Id = 1 });

        update.Should().Throw<InvalidOperationException>().WithMessage("*already tracked*");
    }

    [Fact]
    public void Update_OfAMissingRow_ThrowsAConcurrencyException_AndWritesNothing()
    {
        var unitOfWork = UnitOfWork();
        unitOfWork.ProductRepository().Add(new Product { Name = "Innocent" });
        unitOfWork.ProductRepository().Update(new Product { Id = 99 });

        var commit = () => unitOfWork.Commit();

        commit.Should().Throw<ConcurrencyException>();
        _store.Rows<Product>().Should().BeEmpty();
    }

    [Fact]
    public void Add_WithAKeyAlreadyStored_Throws_AndWritesNothing()
    {
        _store.Seed(new Product { Id = 1 });
        var unitOfWork = UnitOfWork();
        unitOfWork.ProductRepository().Add(new Product { Name = "Innocent" });
        unitOfWork.ProductRepository().Add(new Product { Id = 1 });

        var commit = () => unitOfWork.Commit();

        commit.Should().Throw<InvalidOperationException>();
        _store.Rows<Product>().Should().ContainSingle();
    }

    [Fact]
    public void ChangeToANavigation_IsNotStored()
    {
        _store.Seed(new Product { Id = 1 });
        var unitOfWork = UnitOfWork();

        unitOfWork.ProductRepository().GetById(1)!.Supplier = new Supplier { Name = "Acme" };
        unitOfWork.Commit();

        _store.Rows<Product>().Single().Supplier.Should().BeNull();
        _store.Rows<Supplier>().Should().BeEmpty("the store keeps rows, not object graphs");
    }

    [Fact]
    public void ChangingTheKeyOfATrackedEntity_Throws_AndWritesNothing()
    {
        _store.Seed(new Product { Id = 1, Name = "One" }, new Product { Id = 2, Name = "Two" });
        var unitOfWork = UnitOfWork();
        var product = unitOfWork.ProductRepository().GetById(1)!;

        product.Id = 2;
        product.Name = "Overwrites Two?";
        var commit = () => unitOfWork.Commit();

        commit.Should().Throw<InvalidOperationException>().WithMessage("*key*");
        _store.Rows<Product>().Select(p => p.Name).Should().Equal("One", "Two");
    }

    [Fact]
    public void ReadOptionsTypedForAnotherEntity_DontTurnTrackingOff()
    {
        _store.Seed(new Product { Id = 1, Price = 1 });
        var unitOfWork = UnitOfWork();

        unitOfWork.ProductRepository().GetById(1, new ReadOptions<Supplier> { Track = false })!.Price = 2;
        unitOfWork.Commit();

        _store.Rows<Product>().Single().Price.Should().Be(2);
    }

    [Fact]
    public async Task CancelledReadsAndWrites_DoNothing()
    {
        _store.Seed(new Product { Id = 1 });
        var unitOfWork = UnitOfWork();
        var products = unitOfWork.ProductRepository();
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        var read = () => products.CountAsync(cancellationToken: cancellation.Token);
        var add = () => products.AddAsync(new Product { Name = "Never" }, cancellation.Token);
        var delete = () => products.DeleteByIdAsync(1, cancellation.Token);

        await read.Should().ThrowAsync<OperationCanceledException>();
        await add.Should().ThrowAsync<OperationCanceledException>();
        await delete.Should().ThrowAsync<OperationCanceledException>();
        unitOfWork.Commit();
        _store.Rows<Product>().Should().ContainSingle().Which.DeletedAt.Should().BeNull();
    }

    // ── Transactions ───────────────────────────────────────────────────────────

    [Fact]
    public async Task TransactionCommit_Fails_WhenAnotherUnitOfWorkChangedAnUnversionedRowItChanged()
    {
        _store.Seed(new Product { Id = 1, Name = "Original", Price = 1 });
        var unitOfWork = UnitOfWork();
        var transaction = await unitOfWork.BeginTransactionAsync();
        unitOfWork.ProductRepository().GetById(1)!.Name = "Mine";
        await unitOfWork.CommitAsync();

        var other = UnitOfWork();
        other.ProductRepository().GetById(1)!.Price = 2;
        other.Commit();
        var commit = () => transaction.CommitAsync();

        await commit.Should().ThrowAsync<ConcurrencyException>();
        var row = _store.Rows<Product>().Single();
        (row.Name, row.Price).Should().Be(("Original", 2m));
    }

    [Fact]
    public async Task TransactionCommit_Fails_WhenARowItChangedWasReplacedUnderTheSameKey()
    {
        _store.Seed(new Product { Id = 1, Name = "Original" });
        var unitOfWork = UnitOfWork();
        var transaction = await unitOfWork.BeginTransactionAsync();
        unitOfWork.ProductRepository().GetById(1)!.Name = "Mine";
        await unitOfWork.CommitAsync();

        var other = UnitOfWork();
        other.ProductRepository().HardDeleteById(1);
        other.Commit();
        _store.Seed(new Product { Id = 1, Name = "Replacement" });
        var commit = () => transaction.CommitAsync();

        await commit.Should().ThrowAsync<ConcurrencyException>();
        _store.Rows<Product>().Single().Name.Should().Be("Replacement");
    }

    [Fact]
    public async Task TransactionCommit_Fails_WhenAReferencedRowMovedToAnotherTenantMeanwhile()
    {
        var store = new InMemoryStore(options => options.ForeignKey<Payment, Invoice>(p => p.InvoiceId));
        var tenant = Guid.NewGuid();
        store.Seed(new Invoice { Id = 1, TenantId = tenant });
        var scope = new RapidRepo.Tenancy.TenantScope<Guid>();
        using var acting = scope.Override(tenant);

        var unitOfWork = new InMemoryUnitOfWork<Guid>(store, Guid.Empty);
        var transaction = await unitOfWork.BeginTransactionAsync();
        unitOfWork.Repository<Payment, int>().Add(new Payment { InvoiceId = 1, Amount = 10m });
        await unitOfWork.CommitAsync();

        var other = new InMemoryUnitOfWork<Guid>(store, Guid.Empty);
        other.Repository<Invoice, int>().HardDeleteById(1);
        other.Commit();
        store.Seed(new Invoice { Id = 1, TenantId = Guid.NewGuid() });
        var commit = () => transaction.CommitAsync();

        await commit.Should().ThrowAsync<ConcurrencyException>();
        store.Rows<Payment>().Should().BeEmpty();
    }

    [Fact]
    public async Task Transaction_SeesItsOwnWrites_WhileOthersDont()
    {
        var unitOfWork = UnitOfWork();

        await using var transaction = await unitOfWork.BeginTransactionAsync();
        unitOfWork.ProductRepository().Add(new Product { Name = "Pending" });
        await unitOfWork.CommitAsync();

        unitOfWork.ProductRepository().Count().Should().Be(1);
        UnitOfWork().ProductRepository().Count().Should().Be(0);
        _store.Rows<Product>().Should().BeEmpty();
    }

    [Fact]
    public async Task Rollback_KeepsWhatAnotherUnitOfWorkCommittedMeanwhile()
    {
        var unitOfWork = UnitOfWork();

        await using (await unitOfWork.BeginTransactionAsync())
        {
            unitOfWork.ProductRepository().Add(new Product { Name = "Rolled back" });
            await unitOfWork.CommitAsync();

            var other = UnitOfWork();
            other.ProductRepository().Add(new Product { Name = "Committed elsewhere" });
            other.Commit();
        }

        _store.Rows<Product>().Select(p => p.Name).Should().Equal("Committed elsewhere");
    }

    [Fact]
    public async Task RolledBackInsert_DoesNotFreeItsKey()
    {
        var unitOfWork = UnitOfWork();
        var rolledBack = new Product();

        await using (await unitOfWork.BeginTransactionAsync())
        {
            unitOfWork.ProductRepository().Add(rolledBack);
            await unitOfWork.CommitAsync();
        }

        var next = new Product();
        var again = UnitOfWork();
        again.ProductRepository().Add(next);
        again.Commit();

        next.Id.Should().NotBe(rolledBack.Id, "a key is never reused, as with an identity column");
    }

    [Fact]
    public async Task TransactionCommit_FailsAndWritesNothing_WhenAnotherUnitOfWorkChangedTheSameRowMeanwhile()
    {
        _store.Seed(new Product { Id = 1, Name = "Original" });
        var unitOfWork = UnitOfWork();
        var transaction = await unitOfWork.BeginTransactionAsync();
        unitOfWork.ProductRepository().GetById(1)!.Name = "Mine";
        unitOfWork.ProductRepository().Add(new Product { Name = "Also mine" });
        await unitOfWork.CommitAsync();

        var other = UnitOfWork();
        other.ProductRepository().HardDeleteById(1);
        other.Commit();

        var commit = () => transaction.CommitAsync();

        await commit.Should().ThrowAsync<ConcurrencyException>();
        _store.Rows<Product>().Should().BeEmpty();
    }

    [Fact]
    public async Task Dispose_RollsBackTheOpenTransaction()
    {
        var unitOfWork = UnitOfWork();
        await unitOfWork.BeginTransactionAsync();
        unitOfWork.ProductRepository().Add(new Product());
        await unitOfWork.CommitAsync();

        unitOfWork.Dispose();

        unitOfWork.ProductRepository().Count().Should().Be(0);
        _store.Rows<Product>().Should().BeEmpty();
    }

    [Fact]
    public async Task DisposingAFinishedTransaction_DoesNotTouchTheNextOne()
    {
        var unitOfWork = UnitOfWork();
        var first = await unitOfWork.BeginTransactionAsync();
        await first.CommitAsync();

        await using var second = await unitOfWork.BeginTransactionAsync();
        unitOfWork.ProductRepository().Add(new Product());
        await unitOfWork.CommitAsync();
        await first.DisposeAsync();
        await second.CommitAsync();

        _store.Rows<Product>().Should().ContainSingle();
    }

    // ── Keys ───────────────────────────────────────────────────────────────────

    [Fact]
    public void Commit_WithGeneratedAndExplicitKeys_KeepsEveryRow()
    {
        var unitOfWork = UnitOfWork();

        unitOfWork.ProductRepository().Add(new Product { Name = "Generated" });
        unitOfWork.ProductRepository().Add(new Product { Id = 1, Name = "Explicit" });
        unitOfWork.Commit();

        _store.Rows<Product>().Select(p => p.Name).Should().BeEquivalentTo(["Generated", "Explicit"]);
    }

    [Fact]
    public void Commit_WhoseGeneratedKeyCollides_WritesNothing_AndTakesTheKeysBack()
    {
        var store = new InMemoryStore(options => options.UseKeyGenerator(() => new CountdownGenerator()));
        store.Seed(new Ticket { Id = 99, Title = "Taken" });
        var unitOfWork = new InMemoryUnitOfWork<Guid>(store, Guid.Empty);
        var first = new Ticket();
        var second = new Ticket();
        unitOfWork.Repository<Ticket, short>().AddRange([first, second]);

        var commit = () => unitOfWork.Commit();

        commit.Should().Throw<InvalidOperationException>();
        first.Id.Should().Be(0);
        second.Id.Should().Be(0);
        store.Rows<Ticket>().Select(t => t.Title).Should().Equal("Taken");
    }

    [Fact]
    public void CustomKeyGenerator_GeneratesKeysOfItsType()
    {
        var store = new InMemoryStore(options => options.UseKeyGenerator(() => new CountdownGenerator()));
        var unitOfWork = new InMemoryUnitOfWork<Guid>(store, Guid.Empty);
        var first = new Ticket();
        var second = new Ticket();

        unitOfWork.Repository<Ticket, short>().AddRange([first, second]);
        unitOfWork.Commit();

        first.Id.Should().Be(100);
        second.Id.Should().Be(99);
    }

    [Fact]
    public void Add_WithoutAKey_TheStoreCantGenerate_Throws_AndWritesNothing()
    {
        var unitOfWork = UnitOfWork();
        unitOfWork.ProductRepository().Add(new Product());
        unitOfWork.Repository<Country, string>().Add(new Country { Name = "Nowhere" });

        var commit = () => unitOfWork.Commit();

        commit.Should().Throw<InvalidOperationException>();
        _store.Rows<Product>().Should().BeEmpty();
    }

    private InMemoryUnitOfWork<Guid> UnitOfWork() => new(_store, Guid.Empty, timeProvider: _clock);

    private sealed class CountdownGenerator : IKeyGenerator<short>
    {
        private short _next = 100;

        public short Next() => _next--;

        public void Observe(short key)
        {
        }
    }
}
