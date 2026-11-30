using AwesomeAssertions;
using RapidRepo.Dtos;
using System.Runtime.CompilerServices;

namespace RapidRepo.Tests.Dtos;

public class PagedTests
{
    [Theory]
    [InlineData(0, 10, 0)]
    [InlineData(1, 10, 1)]
    [InlineData(10, 10, 1)]
    [InlineData(11, 10, 2)]
    [InlineData(2_147_483_647, 10, 214_748_365)]
    [InlineData(3_000_000_000, 1_000, 3_000_000)]
    [InlineData(long.MaxValue, int.MaxValue, 4_294_967_299)]
    public void TotalPages_CountsAPartialPage_WithoutOverflowing(long totalCount, int pageSize, long totalPages)
    {
        var page = new Paged<string> { TotalCount = totalCount, PageSize = pageSize, Page = 1 };

        page.TotalPages.Should().Be(totalPages);
    }

    [Fact]
    public void ADefaultPage_HasNoPages()
    {
        var page = new Paged<string>();

        page.TotalPages.Should().Be(0, "a page size of 0 must not divide by zero");
        page.HasNext.Should().BeFalse();
        page.HasPrevious.Should().BeFalse();
        page.Results.Should().BeEmpty();
    }

    [Fact]
    public void HasNext_ComparesAgainstPagesBeyondIntMaxValue()
    {
        var page = new Paged<string> { TotalCount = long.MaxValue, PageSize = 1, Page = int.MaxValue };

        page.HasNext.Should().BeTrue();
    }

    [Fact]
    public void EveryProperty_IsInitOnly()
    {
        var writable = typeof(Paged<string>).GetProperties().Where(p => p.CanWrite).ToList();

        writable.Should().NotBeEmpty();
        writable.Should().OnlyContain(
            p => p.SetMethod!.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit)),
            "the counts and page position must not be reassigned after the read");
    }

    [Fact]
    public void With_MapsAPage_AndKeepsItConsistent()
    {
        var page = new Paged<int> { Results = [1, 2], TotalCount = 5, Page = 1, PageSize = 2 };

        var mapped = page with { TotalCount = 3 };

        mapped.TotalPages.Should().Be(2);
        page.TotalPages.Should().Be(3, "the original page is unchanged");
    }
}
