using AwesomeAssertions;
using RapidRepo.Dtos;
using RapidRepo.Repositories;
using Xunit;

namespace RapidRepo.Testing.Conformance;

/// <summary>
/// Count-free slices (<c>GetSlice</c>) and keyset slices (<c>GetSliceAfter</c>) through the neutral read contract.
/// </summary>
/// <typeparam name="TStore">The provider's store.</typeparam>
public abstract class SliceConformanceTests<TStore> : ConformanceTests<TStore>
    where TStore : IConformanceStore, new()
{
    private Widget[] SeedRanked() => SeedWidgets(
        new Widget { Name = "Delta", Rank = 2 },
        new Widget { Name = "Alpha", Rank = 1 },
        new Widget { Name = "Echo", Rank = 2 },
        new Widget { Name = "Bravo", Rank = 3 },
        new Widget { Name = "Charlie", Rank = 1 });

    [Fact]
    public void GetSlice_ReadsThePage_AndWhetherAnotherFollows()
    {
        SeedRanked();

        var first = InNewSession(s => s.Widgets().GetSlice(spec => spec.OrderBy(w => w.Name), pageIndex: 1, pageSize: 2));
        var last = InNewSession(s => s.Widgets().GetSlice(spec => spec.OrderBy(w => w.Name), pageIndex: 3, pageSize: 2));

        first.Results.Select(w => w.Name).Should().Equal("Alpha", "Bravo");
        first.HasNext.Should().BeTrue();
        first.Next.Should().BeNull("a slice read by page number has no cursor");
        last.Results.Select(w => w.Name).Should().Equal("Echo");
        last.HasNext.Should().BeFalse();
    }

    [Fact]
    public void GetSlice_OfAFullLastPage_HasNoNext()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().GetSlice(pageIndex: 1, pageSize: 5)).HasNext.Should().BeFalse();
    }

    [Fact]
    public async Task GetSlice_WithAProjection_AndWithoutAnOrder_PagesById()
    {
        var lowRanked = SeedRanked().Where(w => w.Rank < 3).Select(w => w.Id).Order().ToList();

        var slice = await InNewSession(s => s.Widgets().GetSliceAsync(
            spec => spec.Where(w => w.Rank < 3).Select(w => w.Id),
            pageIndex: 1,
            pageSize: 3));

        slice.Results.Should().Equal(lowRanked.Take(3));
        slice.HasNext.Should().BeTrue();
    }

    [Fact]
    public void GetSliceAfter_WalksEveryEntityOnce_InTheOrderThenById()
    {
        var widgets = SeedRanked();
        var expected = widgets.OrderByDescending(w => w.Rank).ThenBy(w => w.Id).Select(w => w.Name).ToList();

        var walked = Walk(after => InNewSession(s => s.Widgets().GetSliceAfter(
            spec => spec.OrderByDescending(w => w.Rank),
            after,
            pageSize: 2)));

        walked.SelectMany(slice => slice.Results.Select(w => w.Name)).Should().Equal(expected);
        walked.Select(slice => slice.Results.Count).Should().Equal(2, 2, 1);
    }

    [Fact]
    public async Task GetSliceAfter_WithAProjection_WalksTheProjectedValues()
    {
        SeedRanked();

        var first = await InNewSession(s => s.Widgets().GetSliceAfterAsync(
            spec => spec.Where(w => w.Rank < 3).OrderBy(w => w.Name).Select(w => w.Name),
            after: null,
            pageSize: 3));
        var second = await InNewSession(s => s.Widgets().GetSliceAfterAsync(
            spec => spec.Where(w => w.Rank < 3).OrderBy(w => w.Name).Select(w => w.Name),
            first.Next,
            pageSize: 3));

        first.Results.Should().Equal("Alpha", "Charlie", "Delta");
        second.Results.Should().Equal("Echo");
        second.HasNext.Should().BeFalse();
        second.Next.Should().BeNull();
    }

    [Fact]
    public void GetSliceAfter_NeitherSkipsNorRepeats_WhenRowsAreAddedBeforeTheCursor()
    {
        SeedRanked();

        var first = InNewSession(s => s.Widgets().GetSliceAfter(spec => spec.OrderBy(w => w.Name), after: null, pageSize: 2));
        SeedWidgets(new Widget { Name = "Aardvark", Rank = 9 });
        var second = InNewSession(s => s.Widgets().GetSliceAfter(spec => spec.OrderBy(w => w.Name), first.Next, pageSize: 2));

        first.Results.Select(w => w.Name).Should().Equal("Alpha", "Bravo");
        second.Results.Select(w => w.Name).Should().Equal("Charlie", "Delta");
    }

    [Fact]
    public void GetSliceAfter_RejectsACursorOfAnotherOrder()
    {
        SeedRanked();

        var byName = InNewSession(s => s.Widgets().GetSliceAfter(spec => spec.OrderBy(w => w.Name), after: null, pageSize: 2));
        var byRank = () => InNewSession(s => s.Widgets().GetSliceAfter(spec => spec.OrderBy(w => w.Rank), byName.Next, pageSize: 2));

        byRank.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void GetSliceAfter_OfNoEntities_IsEmpty()
    {
        var slice = InNewSession(s => s.Widgets().GetSliceAfter(specification: null, after: null));

        slice.Results.Should().BeEmpty();
        slice.HasNext.Should().BeFalse();
        slice.Next.Should().BeNull();
    }

    private static List<Slice<Widget>> Walk(Func<KeysetCursor?, Slice<Widget>> read)
    {
        var slices = new List<Slice<Widget>> { read(null) };

        while (slices[^1].Next is { } next)
            slices.Add(read(next));

        return slices;
    }
}
