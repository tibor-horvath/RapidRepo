using AwesomeAssertions;
using RapidRepo.Testing.Tests.TestData;

namespace RapidRepo.Testing.Tests;

/// <summary>Bulk write behaviour of the in-memory store that the conformance suite can't pin down for every provider.</summary>
public class BulkWriteTests
{
    private readonly InMemoryStore _store = new();

    [Fact]
    public void ExecuteUpdate_AValueThatFailsForOneRow_WritesNoRow()
    {
        _store.Seed(new Product { Id = 1, Name = "a", Price = 2 }, new Product { Id = 2, Name = "b", Price = 0 });
        var unitOfWork = new InMemoryUnitOfWork<Guid>(_store, Guid.Empty);

        // The first row's value computes; the second row's divides by zero.
        var update = () => unitOfWork.ExecuteUpdate<Product>(p => true, s => s.SetFrom(p => p.Price, p => 1 / p.Price));

        update.Should().Throw<DivideByZeroException>();
        _store.Rows<Product>().OrderBy(p => p.Id).Select(p => p.Price).Should().Equal(2m, 0m);
    }
}
