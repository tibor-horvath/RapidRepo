using AwesomeAssertions;
using RapidRepo.Entities;
using RapidRepo.Repositories;
using System.Linq.Expressions;

namespace RapidRepo.Tests.Repositories;

/// <summary>
/// The window (<c>Skip</c>/<c>Take</c>) and <c>Distinct</c> rules of <see cref="Specification{TEntity}"/>.
/// </summary>
public class SpecificationWindowTests
{
    private sealed class Item : BaseEntity<int>
    {
        public string Name { get; set; } = "";
    }

    private static readonly Expression<Func<Item, bool>> Named = i => i.Name != "";

    [Fact]
    public void ANewSpecification_IsNotWindowed()
    {
        var spec = new Specification<Item>();

        spec.Offset.Should().BeNull();
        spec.Limit.Should().BeNull();
        spec.IsWindowed.Should().BeFalse();
    }

    [Theory]
    [InlineData(new[] { "Take:10", "Take:5" }, null, 5)]
    [InlineData(new[] { "Take:5", "Take:10" }, null, 5)]
    [InlineData(new[] { "Skip:2", "Skip:3" }, 5, null)]
    [InlineData(new[] { "Take:10", "Skip:2" }, 2, 8)]
    [InlineData(new[] { "Skip:2", "Take:10" }, 2, 10)]
    [InlineData(new[] { "Take:3", "Skip:5" }, 5, 0)]
    [InlineData(new[] { "Take:0" }, null, 0)]
    public void SkipAndTake_ComposeLikeLinq(string[] calls, int? offset, int? limit)
    {
        var spec = calls.Aggregate(new Specification<Item>(), Apply);

        spec.Offset.Should().Be(offset);
        spec.Limit.Should().Be(limit);
    }

    [Theory]
    [InlineData((object)new[] { "Take:10", "Take:5" })]
    [InlineData((object)new[] { "Take:10", "Skip:2" })]
    [InlineData((object)new[] { "Skip:2", "Take:10" })]
    [InlineData((object)new[] { "Take:3", "Skip:5" })]
    [InlineData((object)new[] { "Skip:1", "Skip:1", "Take:2" })]
    public void SkipAndTake_ReadWhatLinqReads(string[] calls)
    {
        var items = Enumerable.Range(1, 20).ToArray();
        var spec = calls.Aggregate(new Specification<Item>(), Apply);

        var windowed = items.Skip(spec.Offset ?? 0).Take(spec.Limit ?? int.MaxValue);
        var linq = calls.Aggregate(
            items.AsEnumerable(),
            (rows, call) => call.Split(':') switch
            {
                ["Skip", var n] => rows.Skip(int.Parse(n)),
                [_, var n] => rows.Take(int.Parse(n)),
                _ => throw new ArgumentException(call),
            });

        windowed.Should().Equal(linq);
    }

    [Fact]
    public void SkipAndTake_RejectNegativeCounts()
    {
        var spec = new Specification<Item>();

        ((Action)(() => spec.Skip(-1))).Should().Throw<ArgumentOutOfRangeException>();
        ((Action)(() => spec.Take(-1))).Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Skip_RejectsAnOffsetBeyondIntMaxValue()
    {
        var spec = new Specification<Item>().Skip(int.MaxValue);

        ((Action)(() => spec.Skip(1))).Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void AWindowedSpecification_KeepsItsCriteriaAndOrder_ButCanNoLongerChangeThem()
    {
        var spec = Specification<Item>.Where(Named).OrderBy(i => i.Name).Take(5);

        spec.Criteria.Should().BeSameAs(Named);
        spec.Order.Should().NotBeNull();

        var changes = new Action[]
        {
            () => spec.And(Named),
            () => spec.Or(Named),
            () => spec.Not(),
            () => spec.OrderBy(i => i.Id),
            () => spec.OrderByDescending(i => i.Id),
            () => spec.OrderBy(SortOrder<Item>.By(i => i.Id)),
            () => spec.ThenBy(i => i.Id),
            () => spec.ThenByDescending(i => i.Id),
            () => _ = spec & new Specification<Item>(),
            () => _ = new Specification<Item>() | spec,
            () => _ = !spec,
        };

        foreach (var change in changes)
            change.Should().Throw<InvalidOperationException>().WithMessage("*Skip or Take*");
    }

    [Fact]
    public void Select_KeepsTheWindow_AndProjectedSkipAndTakeKeepTheProjection()
    {
        Expression<Func<Item, string>> name = i => i.Name;

        var projected = Specification<Item>.Where(Named).Skip(2).Select(name).Take(3);

        projected.Selector.Should().BeSameAs(name);
        projected.Criteria.Should().BeSameAs(Named);
        projected.Offset.Should().Be(2);
        projected.Limit.Should().Be(3);
    }

    [Fact]
    public void Distinct_ReadsEachProjectedValueOnce_AndKeepsTheCriteria()
    {
        var spec = Specification<Item>.Where(Named).Select(i => i.Name).Distinct();

        spec.IsDistinct.Should().BeTrue();
        spec.Criteria.Should().BeSameAs(Named);
        spec.And(i => i.Id > 1).IsDistinct.Should().BeTrue("refining the criteria keeps it distinct");
    }

    [Fact]
    public void Distinct_RejectsAnOrderOrAWindow_InEitherOrder()
    {
        var projected = new Specification<Item>().Select(i => i.Name);

        var invalid = new Action[]
        {
            () => projected.OrderBy(i => i.Name).Distinct(),
            () => projected.Take(5).Distinct(),
            () => projected.Skip(5).Distinct(),
            () => projected.Distinct().OrderBy(i => i.Name),
            () => projected.Distinct().OrderByDescending(i => i.Name),
            () => projected.Distinct().Take(5),
            () => projected.Distinct().Skip(5),
        };

        foreach (var call in invalid)
            call.Should().Throw<NotSupportedException>().WithMessage("*DISTINCT*");
    }

    [Fact]
    public void Builder_StartsAWindowedSpecification()
    {
        default(SpecificationBuilder<Item>).Take(3).Limit.Should().Be(3);
        default(SpecificationBuilder<Item>).Skip(4).Offset.Should().Be(4);
    }

    private static Specification<Item> Apply(Specification<Item> spec, string call) =>
        call.Split(':') switch
        {
            ["Skip", var n] => spec.Skip(int.Parse(n)),
            ["Take", var n] => spec.Take(int.Parse(n)),
            _ => throw new ArgumentException(call),
        };
}
