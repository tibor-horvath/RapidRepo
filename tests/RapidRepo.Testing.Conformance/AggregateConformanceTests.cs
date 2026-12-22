using AwesomeAssertions;
using RapidRepo.Dtos;
using RapidRepo.Repositories;
using Xunit;

namespace RapidRepo.Testing.Conformance;

/// <summary>
/// The numeric and grouped aggregates (<c>Sum</c>, <c>Average</c>, <c>CountBy</c> and <c>SumBy</c>) through the
/// neutral read contract: LINQ's rules for empty sets and nulls, windows, soft delete and distinct specifications.
/// Tenancy is covered by <see cref="TenantConformanceTests{TStore}"/>.
/// </summary>
/// <typeparam name="TStore">The provider's store.</typeparam>
public abstract class AggregateConformanceTests<TStore> : ConformanceTests<TStore>
    where TStore : IConformanceStore, new()
{
    private static readonly ReadOptions IncludeDeleted = new() { IncludeDeleted = true };

    // Ranks 2, 1, 2, 3, 1: a sum of 9 and an average of 1.8. Two widgets have no tag.
    private Widget[] SeedRanked() => SeedWidgets(
        new Widget { Name = "Delta", Rank = 2, Tag = "even" },
        new Widget { Name = "Alpha", Rank = 1, Tag = "odd" },
        new Widget { Name = "Echo", Rank = 2 },
        new Widget { Name = "Bravo", Rank = 3, Tag = "odd" },
        new Widget { Name = "Charlie", Rank = 1 });

    private static readonly Specification<Widget> DistinctRanks = new Specification<Widget>().Select(w => w.Rank).Distinct();

    // ── Sum ────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Sum_AddsUpTheMatchingEntities()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().Sum(w => w.Rank)).Should().Be(9);
        InNewSession(s => s.Widgets().Sum(w => w.Rank, spec => spec.Where(w => w.Rank > 1))).Should().Be(7);
        InNewSession(s => s.Widgets().Sum(w => w.Rank, Specification<Widget>.Where(w => w.Name != "Bravo"))).Should().Be(6);
        (await InNewSession(s => s.Widgets().SumAsync(w => w.Rank))).Should().Be(9);
        (await InNewSession(s => s.Widgets().SumAsync(w => w.Rank, spec => spec.Where(w => w.Rank == 1)))).Should().Be(2);
    }

    [Fact]
    public async Task Sum_HasAnOverloadPerNumericType()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().Sum(w => (long)w.Rank)).Should().Be(9L);
        InNewSession(s => s.Widgets().Sum(w => (decimal)w.Rank)).Should().Be(9m);
        InNewSession(s => s.Widgets().Sum(w => (double)w.Rank)).Should().Be(9d);
        InNewSession(s => s.Widgets().Sum(w => (float)w.Rank)).Should().Be(9f);
        (await InNewSession(s => s.Widgets().SumAsync(w => (long?)w.Rank))).Should().Be(9L);
        (await InNewSession(s => s.Widgets().SumAsync(w => (decimal?)w.Rank))).Should().Be(9m);
        (await InNewSession(s => s.Widgets().SumAsync(w => (double?)w.Rank))).Should().Be(9d);
        (await InNewSession(s => s.Widgets().SumAsync(w => (float?)w.Rank))).Should().Be(9f);
    }

    [Fact]
    public void Sum_AppliesTheWindow_AndIgnoresTheOrderOtherwise()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().Sum(w => w.Rank, spec => spec.OrderBy(w => w.Name).Take(2)))
            .Should().Be(4, "the window holds Alpha (1) and Bravo (3)");
        InNewSession(s => s.Widgets().Sum(w => w.Rank, spec => spec.OrderByDescending(w => w.Name)))
            .Should().Be(9, "without a window, the order changes nothing");
    }

    [Fact]
    public async Task Sum_OfNoEntities_IsZero_AlsoForANullableSelector()
    {
        InNewSession(s => s.Widgets().Sum(w => w.Rank)).Should().Be(0);
        InNewSession(s => s.Widgets().Sum(w => (int?)w.Rank)).Should().Be(0);
        (await InNewSession(s => s.Widgets().SumAsync(w => (decimal?)w.Rank))).Should().Be(0m);
    }

    [Fact]
    public void Sum_SkipsNullValues()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().Sum(w => w.Tag == null ? null : (int?)w.Rank))
            .Should().Be(6, "the untagged widgets (2 and 1) have no value");
        InNewSession(s => s.Widgets().Sum(w => w.Tag == null ? null : (int?)w.Rank, spec => spec.Where(w => w.Tag == null)))
            .Should().Be(0, "a sum of nothing but nulls is 0, as in LINQ");
    }

    // ── Average ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Average_OfIntegers_IsADouble()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().Average(w => w.Rank)).Should().BeApproximately(1.8, 1e-9);
        InNewSession(s => s.Widgets().Average(w => (long)w.Rank, spec => spec.Where(w => w.Rank > 1)))
            .Should().BeApproximately(7 / 3d, 1e-9);
        (await InNewSession(s => s.Widgets().AverageAsync(w => w.Rank, spec => spec.Where(w => w.Rank == 2))))
            .Should().Be(2d);
    }

    [Fact]
    public async Task Average_HasAnOverloadPerNumericType()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().Average(w => (decimal)w.Rank)).Should().Be(1.8m);
        InNewSession(s => s.Widgets().Average(w => (double)w.Rank)).Should().BeApproximately(1.8, 1e-9);
        InNewSession(s => s.Widgets().Average(w => (float)w.Rank)).Should().BeApproximately(1.8f, 1e-5f);
        (await InNewSession(s => s.Widgets().AverageAsync(w => (int?)w.Rank)))!.Value.Should().BeApproximately(1.8, 1e-9);
        (await InNewSession(s => s.Widgets().AverageAsync(w => (decimal?)w.Rank))).Should().Be(1.8m);
    }

    [Fact]
    public void Average_AppliesTheWindow()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().Average(w => w.Rank, spec => spec.OrderBy(w => w.Name).Skip(2).Take(2)))
            .Should().Be(1.5, "the window holds Charlie (1) and Delta (2)");
    }

    [Fact]
    public async Task Average_OfNoEntities_FollowsLinq()
    {
        var average = () => InNewSession(s => s.Widgets().Average(w => w.Rank));
        var averageAsync = () => InNewSession(s => s.Widgets().AverageAsync(w => (decimal)w.Rank));

        average.Should().Throw<InvalidOperationException>("a non-nullable value has no average of nothing");
        await averageAsync.Should().ThrowAsync<InvalidOperationException>();
        InNewSession(s => s.Widgets().Average(w => (int?)w.Rank)).Should().BeNull();
        (await InNewSession(s => s.Widgets().AverageAsync(w => (double?)w.Rank))).Should().BeNull();
    }

    [Fact]
    public void Average_SkipsNullValues()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().Average(w => w.Tag == null ? null : (int?)w.Rank))
            .Should().Be(2d, "only the tagged widgets (2, 1 and 3) count");
    }

    // ── CountBy ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task CountBy_CountsTheMatchingEntitiesPerKey()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().CountBy(w => w.Rank)).Should().BeEquivalentTo(
            [new Group<int, long>(1, 2), new Group<int, long>(2, 2), new Group<int, long>(3, 1)]);
        InNewSession(s => s.Widgets().CountBy(w => w.Rank, spec => spec.Where(w => w.Rank > 1))).Should().BeEquivalentTo(
            [new Group<int, long>(2, 2), new Group<int, long>(3, 1)]);
        (await InNewSession(s => s.Widgets().CountByAsync(w => w.Rank, Specification<Widget>.Where(w => w.Rank < 2))))
            .Should().BeEquivalentTo([new Group<int, long>(1, 2)]);
    }

    [Fact]
    public void CountBy_PutsTheNullKeysInOneGroup()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().CountBy(w => w.Tag)).Should().BeEquivalentTo(
            [new Group<string?, long>(null, 2), new Group<string?, long>("even", 1), new Group<string?, long>("odd", 2)]);
    }

    [Fact]
    public async Task CountBy_AppliesTheWindow()
    {
        SeedRanked();

        (await InNewSession(s => s.Widgets().CountByAsync(w => w.Rank, spec => spec.OrderBy(w => w.Name).Take(3))))
            .Should().BeEquivalentTo(
                [new Group<int, long>(1, 2), new Group<int, long>(3, 1)],
                "the window holds Alpha (1), Bravo (3) and Charlie (1)");
    }

    [Fact]
    public async Task GroupedAggregates_OfNoEntities_AreEmpty()
    {
        InNewSession(s => s.Widgets().CountBy(w => w.Rank)).Should().BeEmpty();
        (await InNewSession(s => s.Widgets().SumByAsync(w => w.Rank, w => w.Rank))).Should().BeEmpty();
    }

    // ── SumBy ──────────────────────────────────────────────────────────────────

    [Fact]
    public async Task SumBy_AddsUpTheMatchingEntitiesPerKey()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().SumBy(w => w.Tag, w => w.Rank)).Should().BeEquivalentTo(
            [new Group<string?, int>(null, 3), new Group<string?, int>("even", 2), new Group<string?, int>("odd", 4)]);
        InNewSession(s => s.Widgets().SumBy(w => w.Tag, w => (decimal)w.Rank, spec => spec.Where(w => w.Rank > 1)))
            .Should().BeEquivalentTo(
                [new Group<string?, decimal>(null, 2m), new Group<string?, decimal>("even", 2m), new Group<string?, decimal>("odd", 3m)]);
        (await InNewSession(s => s.Widgets().SumByAsync(w => w.Rank, w => (long)w.Rank, spec => spec.OrderBy(w => w.Name).Take(2))))
            .Should().BeEquivalentTo([new Group<int, long>(1, 1L), new Group<int, long>(3, 3L)]);
    }

    [Fact]
    public void SumBy_OfANullableValue_SkipsNulls()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().SumBy(w => w.Rank, w => w.Tag == null ? null : (double?)w.Rank))
            .Should().BeEquivalentTo(
                [new Group<int, double?>(1, 1d), new Group<int, double?>(2, 2d), new Group<int, double?>(3, 3d)]);
    }

    // ── Shared rules ───────────────────────────────────────────────────────────

    [Fact]
    public async Task Aggregates_SkipSoftDeletedEntities_UnlessTheOptionsIncludeThem()
    {
        var notes = SeedNotes(
            new Note { Title = "kept", Rank = 1 },
            new Note { Title = "kept too", Rank = 3 },
            new Note { Title = "gone", Rank = 9 });
        Commit(s => s.Notes().DeleteById(notes[2].Id));

        InNewSession(s => s.Notes().Sum(n => n.Rank)).Should().Be(4);
        InNewSession(s => s.Notes().Sum(n => n.Rank, options: IncludeDeleted)).Should().Be(13);
        (await InNewSession(s => s.Notes().AverageAsync(n => n.Rank))).Should().Be(2d);
        InNewSession(s => s.Notes().CountBy(n => n.Rank > 2)).Should().BeEquivalentTo(
            [new Group<bool, long>(false, 1), new Group<bool, long>(true, 1)]);
        InNewSession(s => s.Notes().SumBy(n => n.Rank > 2, n => n.Rank, options: IncludeDeleted)).Should().BeEquivalentTo(
            [new Group<bool, int>(false, 1), new Group<bool, int>(true, 12)]);
    }

    [Fact]
    public async Task Aggregates_RejectADistinctProjection()
    {
        SeedRanked();

        var reads = new Func<IConformanceSession, object>[]
        {
            s => s.Widgets().Sum(w => w.Rank, DistinctRanks),
            s => s.Widgets().Average(w => w.Rank, DistinctRanks),
            s => s.Widgets().CountBy(w => w.Rank, DistinctRanks),
            s => s.Widgets().SumBy(w => w.Rank, w => w.Rank, DistinctRanks),
        };

        foreach (var read in reads)
            ((Action)(() => InNewSession(read))).Should().Throw<NotSupportedException>();

        var sumAsync = () => InNewSession(s => s.Widgets().SumAsync(w => w.Rank, DistinctRanks));
        await sumAsync.Should().ThrowAsync<NotSupportedException>();
    }

    [Fact]
    public void Aggregates_RejectANullSelector()
    {
        var reads = new Func<IConformanceSession, object>[]
        {
            s => s.Widgets().Sum((System.Linq.Expressions.Expression<Func<Widget, int>>)null!),
            s => s.Widgets().Average((System.Linq.Expressions.Expression<Func<Widget, decimal>>)null!, spec => spec.All()),
            s => s.Widgets().CountBy<int>(null!),
            s => s.Widgets().SumBy(w => w.Rank, (System.Linq.Expressions.Expression<Func<Widget, long>>)null!),
        };

        foreach (var read in reads)
            ((Action)(() => InNewSession(read))).Should().Throw<ArgumentNullException>();
    }
}
