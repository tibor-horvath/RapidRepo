using AwesomeAssertions;
using RapidRepo.Repositories;
using RapidRepo.Testing.Tests.TestData;

namespace RapidRepo.Testing.Tests;

public class StrictModeTests
{
    [Fact]
    public void Condition_CallingAnApplicationMethodOnTheEntity_Throws()
    {
        var products = Products();

        var read = () => products.GetAll(p => IsCheap(p.Price));

        read.Should().Throw<NotSupportedException>().WithMessage("*condition*IsCheap*");
    }

    [Fact]
    public void Condition_CallingAMethodOnACapturedValue_IsEvaluatedOnce_AndAccepted()
    {
        var products = Products(new Product { Name = "A", Price = 5 });
        var limit = new { Max = 3m };

        products.Count(p => p.Price > Twice(limit.Max)).Should().Be(0);
    }

    [Fact]
    public void Condition_NavigatingToAnotherEntity_Throws()
    {
        var products = Products();

        var read = () => products.GetAll(p => p.Supplier!.Name == "Acme");

        read.Should().Throw<NotSupportedException>().WithMessage("*navigates*");
    }

    [Fact]
    public void Condition_WithStrictConditionsOff_RunsAnything()
    {
        var products = Products(options => options.StrictConditions = false, new Product { Price = 1 }, new Product { Price = 100 });

        products.Count(p => IsCheap(p.Price)).Should().Be(1);
    }

    [Fact]
    public void Condition_UsingAnAllowedMethod_IsAccepted()
    {
        var products = Products(
            options => options.AllowMethod(typeof(StrictModeTests).GetMethod(nameof(IsCheap), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!),
            new Product { Price = 1 },
            new Product { Price = 100 });

        products.Count(p => IsCheap(p.Price)).Should().Be(1);
    }

    [Fact]
    public void SortKey_ThatIsNotADirectProperty_Throws()
    {
        var products = Products();

        var read = () => products.GetAll(spec => spec.OrderBy(p => p.Name.ToUpperInvariant()));

        read.Should().Throw<NotSupportedException>().WithMessage("*sort key*");
    }

    [Fact]
    public void Selector_ProjectingToADtoWithArithmeticAndAConditional_IsAccepted()
    {
        var products = Products(new Product { Name = "A", Price = 10 });

        var result = products.GetAll(p => new PriceTag(p.Name + "!", p.Price * 2, p.Price > 5 ? "high" : "low")).Single();

        result.Should().Be(new PriceTag("A!", 20, "high"));
    }

    [Fact]
    public void Selector_CallingAnApplicationMethod_Throws()
    {
        var products = Products(new Product { Price = 10 });

        var read = () => products.GetAll(p => Format(p.Price));

        read.Should().Throw<NotSupportedException>().WithMessage("*selector*Format*");
    }

    [Fact]
    public void Selector_ReadingANavigation_Throws_BecauseTheStoreCantLoadIt()
    {
        var products = Products(new Product { Name = "A" });

        var read = () => products.GetAll(p => p.Supplier!.Name);

        read.Should().Throw<NotSupportedException>().WithMessage("*related entity*");
    }

    [Fact]
    public void Selector_WithStrictSelectorsOff_RunsAnything_ButConditionsStayChecked()
    {
        var products = Products(options => options.StrictSelectors = false, new Product { Price = 10 });

        products.GetAll(p => Format(p.Price)).Should().Equal("10.00");

        var condition = () => products.GetAll(p => IsCheap(p.Price));
        condition.Should().Throw<NotSupportedException>();
    }

    [Fact]
    public void Includes_Throw_InStrictMode()
    {
        var products = Products(new Product { Name = "A" });

        var read = () => products.GetAll(options: new ReadOptions<Product> { Includes = Includes<Product>.Of(p => p.Supplier) });

        read.Should().Throw<NotSupportedException>().WithMessage("*Includes*");
    }

    [Fact]
    public void Includes_AreIgnored_WithStrictSelectorsOff()
    {
        var products = Products(options => options.StrictSelectors = false, new Product { Name = "A" });

        var read = products.GetAll(options: new ReadOptions<Product> { Includes = Includes<Product>.Of(p => p.Supplier) });

        read.Single().Supplier.Should().BeNull();
    }

    private static bool IsCheap(decimal price) => price < 10;

    private static decimal Twice(decimal value) => value * 2;

    private static string Format(decimal price) => price.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);

    private static Repositories.Interfaces.IRepository<Product, long> Products(params Product[] seed) =>
        Products(configure: null, seed);

    private static Repositories.Interfaces.IRepository<Product, long> Products(Action<InMemoryStoreOptions>? configure, params Product[] seed)
    {
        var store = new InMemoryStore(configure);
        store.Seed(seed);
        return new InMemoryUnitOfWork<Guid>(store, Guid.Empty).ProductRepository();
    }

    private sealed record PriceTag(string Name, decimal DoublePrice, string Band);
}
