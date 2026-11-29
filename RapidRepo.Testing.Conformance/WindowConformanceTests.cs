using AwesomeAssertions;
using RapidRepo.Repositories;
using Xunit;

namespace RapidRepo.Testing.Conformance;

/// <summary>
/// Windows (<c>Skip</c>/<c>Take</c>), distinct projections and the <c>Max</c>/<c>Min</c> aggregates through the
/// neutral read contract.
/// </summary>
/// <typeparam name="TStore">The provider's store.</typeparam>
public abstract class WindowConformanceTests<TStore> : ConformanceTests<TStore>
    where TStore : IConformanceStore, new()
{
    private static readonly ReadOptions IncludeDeleted = new() { IncludeDeleted = true };

    private Widget[] SeedRanked() => SeedWidgets(
        new Widget { Name = "Delta", Rank = 2 },
        new Widget { Name = "Alpha", Rank = 1 },
        new Widget { Name = "Echo", Rank = 2 },
        new Widget { Name = "Bravo", Rank = 3 },
        new Widget { Name = "Charlie", Rank = 1 });

    [Fact]
    public void Take_ReadsTheFirstEntities_InTheOrder()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().GetAll(spec => spec.OrderBy(w => w.Name).Take(2)).Select(w => w.Name))
            .Should().Equal("Alpha", "Bravo");
    }

    [Fact]
    public async Task SkipAndTake_ReadAWindowInTheMiddle()
    {
        SeedRanked();

        var names = await InNewSession(s => s.Widgets().GetAllAsync(
            spec => spec.OrderByDescending(w => w.Rank).ThenBy(w => w.Name).Skip(1).Take(3)));

        names.Select(w => w.Name).Should().Equal("Delta", "Echo", "Alpha");
    }

    [Fact]
    public void AWindowWithoutAnOrder_ReadsByAscendingId()
    {
        var ids = SeedRanked().Select(w => w.Id).Order().ToList();

        InNewSession(s => s.Widgets().GetAll(spec => spec.Skip(1).Take(2)).Select(w => w.Id))
            .Should().Equal(ids[1], ids[2]);
    }

    [Fact]
    public void Take0_ReadsNothing()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().GetAll(spec => spec.Take(0))).Should().BeEmpty();
        InNewSession(s => s.Widgets().Count(spec => spec.Take(0))).Should().Be(0);
    }

    [Fact]
    public async Task CountAndAny_ApplyTheWindowFirst()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().Count(spec => spec.Skip(3))).Should().Be(2);
        InNewSession(s => s.Widgets().Count(spec => spec.Where(w => w.Rank < 3).Take(10))).Should().Be(4);
        (await InNewSession(s => s.Widgets().CountAsync(spec => spec.Take(3)))).Should().Be(3);
        InNewSession(s => s.Widgets().Any(spec => spec.Skip(5))).Should().BeFalse();
        InNewSession(s => s.Widgets().Any(spec => spec.Skip(4))).Should().BeTrue();
    }

    [Fact]
    public void GetSingle_ChecksUniquenessInsideTheWindow()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().GetSingle(spec => spec.Where(w => w.Rank == 2).OrderBy(w => w.Name).Take(1)).Name)
            .Should().Be("Delta", "two widgets have rank 2, but the window holds one");
    }

    [Fact]
    public void AProjectedWindow_ProjectsTheWindowedEntities()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().GetAll(spec => spec.OrderBy(w => w.Name).Select(w => w.Name).Skip(1).Take(2)))
            .Should().Equal("Bravo", "Charlie");
    }

    [Fact]
    public async Task Distinct_ReadsEachProjectedValueOnce()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().GetAll(spec => spec.All().Select(w => w.Rank).Distinct()))
            .Should().BeEquivalentTo([1, 2, 3]);
        (await InNewSession(s => s.Widgets().GetAllAsync(spec => spec.Where(w => w.Rank < 3).Select(w => w.Rank).Distinct())))
            .Should().BeEquivalentTo([1, 2]);
    }

    [Fact]
    public void Count_RejectsADistinctProjection()
    {
        SeedRanked();

        var count = () => InNewSession(s => s.Widgets().Count(new Specification<Widget>().Select(w => w.Rank).Distinct()));

        count.Should().Throw<NotSupportedException>();
    }

    [Fact]
    public async Task MaxAndMin_CompareTheMatchingEntities()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().Max(w => w.Rank)).Should().Be(3);
        InNewSession(s => s.Widgets().Min(w => w.Rank, spec => spec.Where(w => w.Rank > 1))).Should().Be(2);
        InNewSession(s => s.Widgets().Max(w => w.Name)).Should().Be("Echo");
        (await InNewSession(s => s.Widgets().MinAsync(w => w.Name))).Should().Be("Alpha");
        (await InNewSession(s => s.Widgets().MaxAsync(w => w.Rank, spec => spec.Where(w => w.Name != "Bravo")))).Should().Be(2);
    }

    [Fact]
    public void MaxAndMin_ApplyTheWindow_AndIgnoreTheOrderOtherwise()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().Max(w => w.Rank, spec => spec.OrderBy(w => w.Name).Take(2)))
            .Should().Be(3, "the window holds Alpha (1) and Bravo (3)");
        InNewSession(s => s.Widgets().Min(w => w.Rank, spec => spec.OrderByDescending(w => w.Name)))
            .Should().Be(1, "without a window, the order changes nothing");
    }

    [Fact]
    public async Task MaxAndMin_OnNoEntities_FollowLinq()
    {
        var max = () => InNewSession(s => s.Widgets().Max(w => w.Rank));
        var minAsync = () => InNewSession(s => s.Widgets().MinAsync(w => w.Rank));

        max.Should().Throw<InvalidOperationException>("a non-nullable value has no maximum of nothing");
        await minAsync.Should().ThrowAsync<InvalidOperationException>();
        InNewSession(s => s.Widgets().Max(w => (int?)w.Rank)).Should().BeNull();
        (await InNewSession(s => s.Widgets().MinAsync(w => (int?)w.Rank))).Should().BeNull();
    }

    [Fact]
    public void MaxAndMin_SkipSoftDeletedEntities_UnlessTheOptionsIncludeThem()
    {
        var notes = SeedNotes(new Note { Title = "kept", Rank = 1 }, new Note { Title = "gone", Rank = 9 });
        Commit(s => s.Notes().DeleteById(notes[1].Id));

        InNewSession(s => s.Notes().Max(n => n.Rank)).Should().Be(1);
        InNewSession(s => s.Notes().Max(n => n.Rank, options: IncludeDeleted)).Should().Be(9);
    }
}
