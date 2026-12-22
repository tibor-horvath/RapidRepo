using AwesomeAssertions;
using RapidRepo.Dtos;
using RapidRepo.Testing.Tests.TestData;

namespace RapidRepo.Testing.Tests;

/// <summary>
/// The grouped aggregates run their selectors as a database would: captured values are read once per query, not once
/// per row, and string matches never match <see langword="null"/>.
/// </summary>
public class GroupedAggregateTests
{
    [Fact]
    public void CountBy_ReadsACapturedValueInTheKeySelector_Once()
    {
        var products = Products(new Product { Price = 5 }, new Product { Price = 10 }, new Product { Price = 20 });
        var threshold = new Threshold(8m);

        var groups = products.CountBy(p => p.Price > threshold.Next);

        threshold.Reads.Should().Be(1);
        groups.Should().BeEquivalentTo([new Group<bool, long>(false, 1), new Group<bool, long>(true, 2)]);
    }

    [Fact]
    public void SumBy_ReadsCapturedValuesInBothSelectors_Once()
    {
        var products = Products(new Product { Price = 5 }, new Product { Price = 10 }, new Product { Price = 20 });
        var threshold = new Threshold(8m);
        var factor = new Threshold(2m);

        var groups = products.SumBy(p => p.Price > threshold.Next, p => p.Price * factor.Next);

        threshold.Reads.Should().Be(1);
        factor.Reads.Should().Be(1);
        groups.Should().BeEquivalentTo([new Group<bool, decimal>(false, 10m), new Group<bool, decimal>(true, 60m)]);
    }

    [Fact]
    public void CountBy_AStringMatchInTheKey_NeverMatchesNull()
    {
        var products = Products(new Product { Name = "Apple" }, new Product { Name = null! });

        products.CountBy(p => p.Name.StartsWith("A")).Should().BeEquivalentTo(
            [new Group<bool, long>(true, 1), new Group<bool, long>(false, 1)]);
    }

    private static Repositories.Interfaces.IRepository<Product, long> Products(params Product[] seed)
    {
        var store = new InMemoryStore();
        store.Seed(seed);
        return new InMemoryUnitOfWork<Guid>(store, Guid.Empty).ProductRepository();
    }

    /// <summary>A captured value that changes each time it is read, and counts the reads.</summary>
    private sealed class Threshold(decimal start)
    {
        private decimal _value = start;

        public int Reads { get; private set; }

        public decimal Next
        {
            get
            {
                Reads++;
                return _value++;
            }
        }
    }
}
