using AwesomeAssertions;
using RapidRepo.Testing.Tests.TestData;

namespace RapidRepo.Testing.Tests;

public class EntityClonerTests
{
    private static readonly EntityCloner Cloner = EntityCloner.Default;

    [Fact]
    public void Clone_CopiesValues_AndLeavesNavigationsOut()
    {
        var product = new Product { Id = 3, Name = "P", Supplier = new Supplier { Name = "S" } };
        product.Reviews.Add(new Review { Text = "R" });

        var copy = (Product)Cloner.Clone(product);

        copy.Should().NotBeSameAs(product);
        copy.Id.Should().Be(3);
        copy.Name.Should().Be("P");
        copy.Supplier.Should().BeNull();
        copy.Reviews.Should().BeEmpty().And.NotBeSameAs(product.Reviews, "a get-only collection gets a new, empty instance");
    }

    [Fact]
    public void Clone_CopiesOwnedObjectsAndValueCollections_Deeply()
    {
        var product = new Product { Size = new Dimensions { Width = 2 } };
        product.Labels.Add("new");

        var copy = (Product)Cloner.Clone(product);
        product.Size.Width = 9;
        product.Labels.Add("sale");

        copy.Size.Width.Should().Be(2);
        copy.Labels.Should().Equal("new");
    }

    [Fact]
    public void AreEqual_DetectsChangesToValuesOwnedObjectsAndValueCollections()
    {
        var product = new Product { Name = "P" };
        var original = Cloner.Clone(product);

        Cloner.AreEqual(original, product).Should().BeTrue();

        product.Size.Height = 1;
        Cloner.AreEqual(original, product).Should().BeFalse();

        product.Size.Height = 0;
        product.Labels.Add("x");
        Cloner.AreEqual(original, product).Should().BeFalse();
    }

    [Fact]
    public void AreEqual_IgnoresNavigations()
    {
        var product = new Product();
        var original = Cloner.Clone(product);

        product.Supplier = new Supplier();
        product.Reviews.Add(new Review());

        Cloner.AreEqual(original, product).Should().BeTrue();
    }
}
