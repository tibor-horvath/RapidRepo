using AwesomeAssertions;
using RapidRepo.Repositories;
using Xunit;

namespace RapidRepo.Testing.Conformance;

/// <summary>
/// Specification reads: criteria, order, projection and composition, through every read that takes a
/// <see cref="Specification{TEntity}"/>.
/// </summary>
/// <typeparam name="TStore">The provider's store.</typeparam>
public abstract class SpecificationConformanceTests<TStore> : ConformanceTests<TStore>
    where TStore : IConformanceStore, new()
{
    private static readonly Specification<Widget> LowRank =
        Specification<Widget>.Where(w => w.Rank < 3).OrderBy(w => w.Name);

    private void SeedRanked() => SeedWidgets(
        new Widget { Name = "Delta", Rank = 2 },
        new Widget { Name = "Alpha", Rank = 1 },
        new Widget { Name = "Echo", Rank = 2 },
        new Widget { Name = "Bravo", Rank = 3 },
        new Widget { Name = "Charlie", Rank = 1 });

    [Fact]
    public void GetAll_AppliesTheCriteria_AndTheOrder()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().GetAll(LowRank).Select(w => w.Name))
            .Should().Equal("Alpha", "Charlie", "Delta", "Echo");
    }

    [Fact]
    public void GetAll_SortsByEveryKeyInTurn()
    {
        SeedRanked();

        var specification = new Specification<Widget>().OrderByDescending(w => w.Rank).ThenBy(w => w.Name);

        InNewSession(s => s.Widgets().GetAll(specification).Select(w => w.Name))
            .Should().Equal("Bravo", "Delta", "Echo", "Alpha", "Charlie");
    }

    [Fact]
    public void GetAll_WithAProjection_ReturnsTheSelectedShape_InOrder()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().GetAll(LowRank.Select(w => new WidgetName(w.Name))))
            .Should().Equal(new WidgetName("Alpha"), new WidgetName("Charlie"), new WidgetName("Delta"), new WidgetName("Echo"));
    }

    [Fact]
    public void CountAndAny_UseTheCriteria()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().Count(LowRank)).Should().Be(4);
        InNewSession(s => s.Widgets().Count(new Specification<Widget>())).Should().Be(5);
        InNewSession(s => s.Widgets().Any(Specification<Widget>.Where(w => w.Rank == 3))).Should().BeTrue();
        InNewSession(s => s.Widgets().Any(Specification<Widget>.Where(w => w.Rank == 9))).Should().BeFalse();
        InNewSession(s => s.Widgets().Any(new Specification<Widget>())).Should().BeTrue();
    }

    [Fact]
    public void GetFirst_FollowsTheOrder()
    {
        SeedRanked();

        var lastByName = new Specification<Widget>().OrderByDescending(w => w.Name);

        InNewSession(s => s.Widgets().GetFirst(lastByName).Name).Should().Be("Echo");
        InNewSession(s => s.Widgets().GetFirstOrDefault(LowRank)!.Name).Should().Be("Alpha");
        InNewSession(s => s.Widgets().GetFirst(LowRank.Select(w => new WidgetName(w.Name)))).Should().Be(new WidgetName("Alpha"));
        InNewSession(s => s.Widgets().GetFirstOrDefault(Specification<Widget>.Where(w => w.Rank == 9))).Should().BeNull();
    }

    [Fact]
    public void GetSingle_FollowsTheSingleRules()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().GetSingle(Specification<Widget>.Where(w => w.Rank == 3)).Name).Should().Be("Bravo");
        InNewSession(s => s.Widgets().GetSingleOrDefault(Specification<Widget>.Where(w => w.Rank == 9))).Should().BeNull();
        InNewSession(s => s.Widgets().GetSingle(Specification<Widget>.Where(w => w.Rank == 3).Select(w => new WidgetName(w.Name))))
            .Should().Be(new WidgetName("Bravo"));

        var severalMatch = () => InNewSession(s => s.Widgets().GetSingleOrDefault(LowRank));
        var noMatch = () => InNewSession(s => s.Widgets().GetSingle(Specification<Widget>.Where(w => w.Rank == 9)));
        severalMatch.Should().Throw<InvalidOperationException>();
        noMatch.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void GetAllPaged_PagesInTheSpecificationOrder_WithTheTotal()
    {
        SeedRanked();

        var page = InNewSession(s => s.Widgets().GetAllPaged(LowRank, pageIndex: 2, pageSize: 3));
        var projected = InNewSession(s => s.Widgets().GetAllPaged(LowRank.Select(w => new WidgetName(w.Name)), 1, 3));

        page.Results.Select(w => w.Name).Should().Equal("Echo");
        page.TotalCount.Should().Be(4);
        projected.Results.Select(w => w.Name).Should().Equal("Alpha", "Charlie", "Delta");
        projected.TotalCount.Should().Be(4);
    }

    [Fact]
    public void GetAllPaged_WithoutAnOrder_OrdersById()
    {
        var ids = SeedWidgets(new Widget { Name = "Zulu" }, new Widget { Name = "Alpha" }, new Widget { Name = "Mike" })
            .Select(w => w.Id).Order().ToList();

        InNewSession(s => s.Widgets().GetAllPaged(new Specification<Widget>(), pageIndex: 1, pageSize: 2))
            .Results.Select(w => w.Id).Should().Equal(ids[0], ids[1]);
    }

    [Fact]
    public void Composition_TranslatesInTheStore()
    {
        SeedRanked();

        var rankOne = Specification<Widget>.Where(w => w.Rank == 1);
        var rankTwo = Specification<Widget>.Where(w => w.Rank == 2);
        var startsWithA = Specification<Widget>.Where(w => w.Name.StartsWith("A"));
        var byName = new Specification<Widget>().OrderBy(w => w.Name);

        InNewSession(s => s.Widgets().GetAll((rankOne | rankTwo) & !startsWithA & byName).Select(w => w.Name))
            .Should().Equal("Charlie", "Delta", "Echo");
        InNewSession(s => s.Widgets().Count(!(rankOne | rankTwo))).Should().Be(1);
        InNewSession(s => s.Widgets().GetAll(rankOne.And(w => w.Name != "Alpha").Or(w => w.Rank == 3).OrderBy(w => w.Name))
            .Select(w => w.Name)).Should().Equal("Bravo", "Charlie");
    }

    [Fact]
    public void ANamedSpecification_IsReusableAcrossReads()
    {
        SeedRanked();
        var session = OpenSession();
        var specification = new RankAtMost(2);

        session.Widgets().GetAll(specification).Select(w => w.Name).Should().Equal("Alpha", "Charlie", "Delta", "Echo");
        session.Widgets().Count(specification).Should().Be(4);
        session.Widgets().GetAllPaged(specification, pageSize: 2).Results.Select(w => w.Name).Should().Equal("Alpha", "Charlie");
    }

    [Fact]
    public void SoftDeletedEntities_AreExcluded_UnlessTheOptionsIncludeThem()
    {
        SeedNotes(new Note { Title = "kept", Rank = 1 }, new Note { Title = "gone", Rank = 1 });
        Commit(s => s.Notes().Delete(s.Notes().GetSingle(n => n.Title == "gone")));

        var byTitle = Specification<Note>.Where(n => n.Rank == 1).OrderBy(n => n.Title);

        InNewSession(s => s.Notes().GetAll(byTitle).Select(n => n.Title)).Should().Equal("kept");
        InNewSession(s => s.Notes().GetAll(byTitle, new ReadOptions { IncludeDeleted = true }).Select(n => n.Title))
            .Should().Equal("gone", "kept");
    }

    [Fact]
    public async Task AsyncReads_MatchTheirSynchronousCounterparts()
    {
        SeedRanked();
        var session = OpenSession();

        (await session.Widgets().CountAsync(LowRank)).Should().Be(4);
        (await session.Widgets().AnyAsync(LowRank)).Should().BeTrue();
        (await session.Widgets().GetFirstAsync(LowRank)).Name.Should().Be("Alpha");
        (await session.Widgets().GetFirstOrDefaultAsync(LowRank.Select(w => new WidgetName(w.Name))))
            .Should().Be(new WidgetName("Alpha"));
        (await session.Widgets().GetSingleAsync(Specification<Widget>.Where(w => w.Rank == 3))).Name.Should().Be("Bravo");
        (await session.Widgets().GetSingleOrDefaultAsync(Specification<Widget>.Where(w => w.Rank == 9))).Should().BeNull();
        (await session.Widgets().GetAllAsync(LowRank)).Select(w => w.Name).Should().Equal("Alpha", "Charlie", "Delta", "Echo");
        (await session.Widgets().GetAllAsync(LowRank.Select(w => new WidgetName(w.Name)))).Should().HaveCount(4);
        (await session.Widgets().GetAllPagedAsync(LowRank, 2, 3)).Results.Select(w => w.Name).Should().Equal("Echo");
        (await session.Widgets().GetAllPagedAsync(LowRank.Select(w => new WidgetName(w.Name)), 1, 1)).TotalCount.Should().Be(4);
    }

    [Fact]
    public void BuilderReads_InferTheEntityType_AndTranslateInTheStore()
    {
        SeedRanked();

        InNewSession(s => s.Widgets().Any(spec => spec.Where(w => w.Rank == 3))).Should().BeTrue();
        InNewSession(s => s.Widgets().Count(spec => spec.Where(w => w.Rank < 3))).Should().Be(4);
        InNewSession(s => s.Widgets().GetFirst(spec => spec.OrderByDescending(w => w.Name)).Name).Should().Be("Echo");
        InNewSession(s => s.Widgets().GetFirstOrDefault(spec => spec.Where(w => w.Rank == 9))).Should().BeNull();
        InNewSession(s => s.Widgets().GetSingle(spec => spec.Where(w => w.Rank == 3).Select(w => new WidgetName(w.Name))))
            .Should().Be(new WidgetName("Bravo"));
        InNewSession(s => s.Widgets().GetSingleOrDefault(spec => spec.Where(w => w.Rank == 9))).Should().BeNull();
        InNewSession(s => s.Widgets().GetAll(spec => spec.Where(w => w.Rank < 3).OrderBy(w => w.Name)).Select(w => w.Name))
            .Should().Equal("Alpha", "Charlie", "Delta", "Echo");
        InNewSession(s => s.Widgets().GetAll(spec => spec.OrderBy(w => w.Name).Select(w => new WidgetName(w.Name))))
            .Should().HaveCount(5).And.StartWith(new WidgetName("Alpha"));

        var page = InNewSession(s => s.Widgets().GetAllPaged(spec => spec.Where(w => w.Rank < 3).OrderBy(w => w.Name), 2, 3));
        page.Results.Select(w => w.Name).Should().Equal("Echo");
        page.TotalCount.Should().Be(4);
        InNewSession(s => s.Widgets().GetAllPaged(spec => spec.All(), pageSize: 2)).Results.Should().HaveCount(2);
    }

    [Fact]
    public async Task AsyncBuilderReads_MatchTheirSynchronousCounterparts()
    {
        SeedRanked();
        var session = OpenSession();
        var token = CancellationToken.None;

        (await session.Widgets().AnyAsync(spec => spec.Where(w => w.Rank == 3), cancellationToken: token)).Should().BeTrue();
        (await session.Widgets().CountAsync(spec => spec.All(), cancellationToken: token)).Should().Be(5);
        (await session.Widgets().GetFirstAsync(spec => spec.OrderBy(w => w.Name), cancellationToken: token)).Name
            .Should().Be("Alpha");
        (await session.Widgets().GetFirstOrDefaultAsync(spec => spec.OrderBy(w => w.Name).Select(w => new WidgetName(w.Name))))
            .Should().Be(new WidgetName("Alpha"));
        (await session.Widgets().GetSingleAsync(spec => spec.Where(w => w.Rank == 3))).Name.Should().Be("Bravo");
        (await session.Widgets().GetSingleOrDefaultAsync(spec => spec.Where(w => w.Rank == 9))).Should().BeNull();
        (await session.Widgets().GetAllAsync(spec => spec.OrderByDescending(w => w.Name))).Select(w => w.Name)
            .Should().Equal("Echo", "Delta", "Charlie", "Bravo", "Alpha");
        (await session.Widgets().GetAllAsync(spec => spec.All().Select(w => new WidgetName(w.Name)))).Should().HaveCount(5);
        (await session.Widgets().GetAllPagedAsync(spec => spec.OrderBy(w => w.Name), 2, 4)).Results.Select(w => w.Name)
            .Should().Equal("Echo");
        (await session.Widgets().GetAllPagedAsync(spec => spec.All().Select(w => new WidgetName(w.Name)), 1, 1))
            .TotalCount.Should().Be(5);
    }

    [Fact]
    public void ANullBuilder_Throws()
    {
        var read = () => InNewSession(s => s.Widgets().GetAll((Func<SpecificationBuilder<Widget>, Specification<Widget>>)null!));

        read.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void ANullSpecification_Throws()
    {
        var read = () => InNewSession(s => s.Widgets().GetAll((Specification<Widget>)null!));

        read.Should().Throw<ArgumentNullException>();
    }

    /// <summary>A reference-type projection; 9.x specification projections require one.</summary>
    public sealed record WidgetName(string Name);

    private sealed class RankAtMost(int rank) : Specification<Widget>(w => w.Rank <= rank, SortOrder<Widget>.By(w => w.Name));
}
