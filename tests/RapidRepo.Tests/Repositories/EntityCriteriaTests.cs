using AwesomeAssertions;
using RapidRepo.Entities;
using RapidRepo.Repositories;

namespace RapidRepo.Tests.Repositories;

/// <summary>The id criteria every repository builds its id reads and writes on.</summary>
public class EntityCriteriaTests
{
    private static readonly Item[] Items = [new() { Id = 1 }, new() { Id = 2 }, new() { Id = 3 }];

    [Fact]
    public void ById_MatchesTheEntityWithThatId()
    {
        Items.AsQueryable().Where(EntityCriteria<Item, int>.ById(2)).Should().ContainSingle().Which.Id.Should().Be(2);
    }

    [Fact]
    public void ByIds_MatchesTheEntitiesWithThoseIds()
    {
        Items.AsQueryable().Where(EntityCriteria<Item, int>.ByIds([1, 3])).Select(i => i.Id).Should().Equal(1, 3);
    }

    [Fact]
    public void NullArguments_Throw()
    {
        var byId = () => EntityCriteria<Named, string>.ById(null!);
        var byIds = () => EntityCriteria<Item, int>.ByIds(null!);

        byId.Should().Throw<ArgumentNullException>();
        byIds.Should().Throw<ArgumentNullException>();
    }

    public sealed class Item : BaseEntity<int>;

    public sealed class Named : BaseEntity<string>;
}
