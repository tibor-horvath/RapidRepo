using AwesomeAssertions;
using RapidRepo.Repositories;

namespace RapidRepo.Tests.Repositories;

public class SpecificationBuilderTests
{
    private sealed record Item(string Name, int Rank);

    private static readonly SpecificationBuilder<Item> Spec = default;

    [Fact]
    public void All_HasNoCriteriaAndNoOrder()
    {
        var specification = Spec.All();

        specification.Criteria.Should().BeNull();
        specification.Order.Should().BeNull();
    }

    [Fact]
    public void Where_SetsTheCriteria()
    {
        var specification = Spec.Where(i => i.Rank > 1);

        specification.Criteria!.Compile()(new Item("a", 2)).Should().BeTrue();
        specification.Criteria!.Compile()(new Item("a", 1)).Should().BeFalse();
        specification.Order.Should().BeNull();
    }

    [Fact]
    public void Where_RejectsNull()
    {
        var act = () => Spec.Where(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void OrderBy_SetsTheOrder_WithoutCriteria()
    {
        var ascending = Spec.OrderBy(i => i.Name);
        var descending = Spec.OrderByDescending(i => i.Rank);
        var given = Spec.OrderBy(SortOrder<Item>.By(i => i.Rank));

        ascending.Criteria.Should().BeNull();
        ascending.Order!.Keys.Should().ContainSingle().Which.Descending.Should().BeFalse();
        descending.Order!.Keys.Should().ContainSingle().Which.Descending.Should().BeTrue();
        given.Order!.Keys.Should().ContainSingle();
        Spec.OrderBy((SortOrder<Item>?)null).Order.Should().BeNull();
    }

    [Fact]
    public void TheResult_ChainsLikeAnySpecification()
    {
        var specification = Spec.Where(i => i.Rank > 1).And(i => i.Name != "x").OrderBy(i => i.Name).ThenBy(i => i.Rank)
            .Select(i => new { i.Name });

        specification.Criteria!.Compile()(new Item("a", 2)).Should().BeTrue();
        specification.Order!.Keys.Should().HaveCount(2);
        specification.Selector.Compile()(new Item("a", 2)).Name.Should().Be("a");
    }
}
