using AwesomeAssertions;
using RapidRepo.Entities;
using RapidRepo.Repositories;

namespace RapidRepo.Tests.Repositories;

public class SpecificationEvaluatorTests
{
    private sealed class Item : BaseEntity<int>
    {
        public string Name { get; set; } = "";
    }

    private static readonly Item[] Items =
    [
        new() { Id = 3, Name = "c" },
        new() { Id = 1, Name = "b" },
        new() { Id = 2, Name = "b" },
        new() { Id = 4, Name = "a" },
    ];

    [Fact]
    public void AnUnorderedRead_DropsTheOrder_UnlessTheSpecificationIsWindowed()
    {
        var byName = new Specification<Item>().OrderBy(i => i.Name);

        SpecificationEvaluator.OrderOf<Item, int>(byName, ordered: false).Should().BeNull();
        SpecificationEvaluator.OrderOf<Item, int>(byName.Take(2), ordered: false).Should().BeSameAs(byName.Order);
        SpecificationEvaluator.OrderOf<Item, int>(byName, ordered: true).Should().BeSameAs(byName.Order);
    }

    [Fact]
    public void AWindowWithoutAnOrder_ReadsByAscendingId()
    {
        var read = Apply(new Specification<Item>().Skip(1).Take(2), ordered: false);

        read.Select(i => i.Id).Should().Equal(2, 3);
    }

    [Fact]
    public void Apply_FiltersThenSortsThenWindows()
    {
        var spec = Specification<Item>.Where(i => i.Id != 4).OrderBy(i => i.Name).ThenByDescending(i => i.Id).Skip(1).Take(2);

        Apply(spec).Select(i => i.Id).Should().Equal(1, 3);
    }

    [Fact]
    public void Project_ReadsADistinctProjectionOnce()
    {
        var names = SpecificationEvaluator.Project<Item, int, string>(
            Items.AsQueryable(),
            new Specification<Item>().Select(i => i.Name).Distinct());

        names.Should().BeEquivalentTo(["a", "b", "c"]);
    }

    [Fact]
    public void EnsureCountable_RejectsADistinctProjection_Only()
    {
        var projected = new Specification<Item>().Select(i => i.Name);

        SpecificationEvaluator.EnsureCountable<Item>(null).Should().BeNull();
        SpecificationEvaluator.EnsureCountable<Item>(projected).Should().BeSameAs(projected);
        ((Action)(() => SpecificationEvaluator.EnsureCountable<Item>(projected.Distinct())))
            .Should().Throw<NotSupportedException>();
    }

    private static List<Item> Apply(Specification<Item> spec, bool ordered = true) =>
        SpecificationEvaluator.Apply<Item, int>(Items.AsQueryable(), spec, ordered).ToList();
}
