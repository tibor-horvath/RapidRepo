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

    [Fact]
    public void Clone_CopiesOwnedElementsOfACollection_AndAreEqualSeesThemChange()
    {
        var holder = new Holder();
        holder.Boxes.Add(new Dimensions { Width = 1 });

        var copy = (Holder)Cloner.Clone(holder);
        holder.Boxes[0].Width = 5;

        copy.Boxes[0].Width.Should().Be(1);
        Cloner.AreEqual(copy, holder).Should().BeFalse();
        Cloner.AreEqual(copy, Cloner.Clone(copy)).Should().BeTrue("an unchanged copy is no change");
    }

    [Fact]
    public void Clone_KeepsACollectionsComparer()
    {
        var holder = new Holder();
        holder.Tags.Add("new");

        var copy = (Holder)Cloner.Clone(holder);

        copy.Tags.Should().NotBeSameAs(holder.Tags);
        copy.Tags.Contains("NEW").Should().BeTrue();
    }

    [Fact]
    public void Clone_CopiesAStructsMutableReferences()
    {
        var holder = new Holder { Pair = new Pair { Values = [1] } };

        var copy = (Holder)Cloner.Clone(holder);
        holder.Pair.Values.Add(2);

        copy.Pair.Values.Should().Equal(1);
        Cloner.AreEqual(copy, holder).Should().BeFalse();
    }

    [Fact]
    public void AreEqual_ComparesAnOwnedObjectAgainstEachObjectItIsPairedWith()
    {
        var shared = new Dimensions { Width = 1 };
        var original = new Holder { A = shared, B = shared };
        var current = new Holder { A = new Dimensions { Width = 1 }, B = new Dimensions { Width = 2 } };

        Cloner.AreEqual(original, current).Should().BeFalse();
    }

    [Fact]
    public void Clone_OfAMutableFrameworkType_Throws_PointingToACustomCloner()
    {
        var clone = () => Cloner.Clone(new WithBuilder());

        clone.Should().Throw<NotSupportedException>().WithMessage("*StringBuilder*IEntityCloner*");
    }

    [Fact]
    public void Clone_OfACollectionItCantRebuild_Throws_RatherThanSharingIt()
    {
        var clone = () => Cloner.Clone(new WithBag());

        clone.Should().Throw<NotSupportedException>().WithMessage("*Bag*IEntityCloner*");
    }

    private sealed class Holder
    {
        public List<Dimensions> Boxes { get; } = [];

        public HashSet<string> Tags { get; } = new(StringComparer.OrdinalIgnoreCase);

        public Pair Pair { get; set; }

        public Dimensions? A { get; set; }

        public Dimensions? B { get; set; }
    }

    private struct Pair
    {
        public List<int> Values;
    }

    private sealed class WithBuilder
    {
        public System.Text.StringBuilder Text { get; } = new("text");
    }

    private sealed class WithBag
    {
        public Bag Items { get; } = new("a");
    }

    private sealed class Bag(params string[] items) : IEnumerable<string>
    {
        public IEnumerator<string> GetEnumerator() => ((IEnumerable<string>)items).GetEnumerator();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
