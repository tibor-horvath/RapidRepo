using AwesomeAssertions;
using RapidRepo.Entities;
using RapidRepo.Repositories;
using System.Linq.Expressions;

namespace RapidRepo.Tests.Repositories;

/// <summary>
/// The keyset of a keyset read: its order, the filter that seeks past a cursor, and the rules for sort keys.
/// </summary>
public class KeysetTests
{
    private enum Level { Low, High }

    private sealed class Item : BaseEntity<int>
    {
        public string Name { get; set; } = "";

        public int Rank { get; set; }

        public Guid Code { get; set; }

        public Level Level { get; set; }

        public int? Score { get; set; }

        public string? Note { get; set; }
    }

    private static readonly Expression<Func<Item, int>> Id = i => i.Id;

    private static readonly Item[] Items = Enumerable.Range(1, 12)
        .Select(i => new Item
        {
            Id = i,
            Name = ((char)('a' + i % 3)).ToString(),
            Rank = i % 4,
            Code = new Guid(i, 0, 0, new byte[8]),
            Level = (Level)(i % 2),
        })
        .ToArray();

    [Fact]
    public void For_AppendsTheTieBreaker_UnlessTheOrderAlreadyHasIt()
    {
        Describe(Keyset<Item>.For(null, Id)).Should().Be("Item: Id");
        Describe(Keyset<Item>.For(SortOrder<Item>.ByDescending(i => i.Rank), Id)).Should().Be("Item: Rank desc, Id");
        Describe(Keyset<Item>.For(SortOrder<Item>.ByDescending(i => i.Id).ThenBy(i => i.Rank), Id))
            .Should().Be("Item: Id desc, Rank");
    }

    public static TheoryData<string> Orders => new() { "Rank", "Rank desc", "Name, Rank desc", "Code", "Level desc" };

    [Theory]
    [MemberData(nameof(Orders))]
    public void After_WalksEveryItemOnce_InTheOrder(string order)
    {
        var keyset = Keyset<Item>.For(Parse(order), Id);
        var expected = SpecificationEvaluator.ApplySortOrder(Items.AsQueryable(), keyset.Order).Select(i => i.Id).ToList();

        var walked = new List<int>();
        KeysetCursor? cursor = null;
        do
        {
            var rows = Items.AsQueryable();
            if (cursor is not null)
                rows = rows.Where(keyset.After(cursor));

            var page = SpecificationEvaluator.ApplySortOrder(rows, keyset.Order).Take(5).ToList();
            walked.AddRange(page.Select(i => i.Id));
            cursor = page.Count == 5 ? keyset.CursorOf(page[^1]) : null;
        }
        while (cursor is not null);

        walked.Should().Equal(expected);
    }

    [Fact]
    public void After_TiesStringsTheWayItSortsThem()
    {
        // A composed and a decomposed "é" compare equal under string.Compare, but not ordinally.
        Item[] items = [new() { Id = 1, Name = "é" }, new() { Id = 2, Name = "é" }];
        var keyset = Keyset<Item>.For(SortOrder<Item>.By(i => i.Name), Id);

        var after = items.AsQueryable().Where(keyset.After(keyset.CursorOf(items[0]))).ToList();

        after.Should().ContainSingle().Which.Id.Should().Be(2, "the tie falls to Id, so the row isn't skipped");
    }

    [Fact]
    public void After_ReadsTheCursorValuesAsParameters_NotLiterals()
    {
        var keyset = Keyset<Item>.For(SortOrder<Item>.By(i => i.Rank), Id);

        var filter = keyset.After(keyset.CursorOf(Items[0]));

        new ConstantFinder().Constants(filter).Should().NotContain(c => c is int, "a literal would compile a new query per page");
    }

    [Fact]
    public void After_RejectsACursorOfAnotherOrder_OrOfAnotherType()
    {
        var keyset = Keyset<Item>.For(SortOrder<Item>.By(i => i.Rank), Id);

        ((Action)(() => keyset.After(new KeysetCursor([1, 1], "Item: Name, Id"))))
            .Should().Throw<ArgumentException>().WithMessage("*belongs to the order*");
        ((Action)(() => keyset.After(new KeysetCursor(["1", 1], keyset.Description))))
            .Should().Throw<ArgumentException>().WithMessage("*Value 0*String*Int32*");
    }

    [Fact]
    public void For_RejectsNullableKeys_AndKeysThatAreNotMembers()
    {
        var invalid = new Action[]
        {
            () => Keyset<Item>.For(SortOrder<Item>.By(i => i.Score), Id),
            () => Keyset<Item>.For(SortOrder<Item>.By(i => i.Note), Id),
            () => Keyset<Item>.For(SortOrder<Item>.By(i => i.Name.Length), Id),
            () => Keyset<Item>.For(SortOrder<Item>.By(i => i.Rank + 1), Id),
        };

        foreach (var call in invalid)
            call.Should().Throw<NotSupportedException>();
    }

    [Fact]
    public void WithKeys_ReadsTheSortKeysAlongsideTheProjection()
    {
        var keyset = Keyset<Item>.For(SortOrder<Item>.ByDescending(i => i.Rank), Id);

        var row = keyset.WithKeys<string>(i => i.Name).Compile()(Items[4]);

        row.Value.Should().Be(Items[4].Name);
        row.Keys.Should().Equal(Items[4].Rank, Items[4].Id);
    }

    private static string Describe(Keyset<Item> keyset) => keyset.Description;

    private static SortOrder<Item> Parse(string order)
    {
        SortOrder<Item>? result = null;

        foreach (var part in order.Split(", "))
        {
            var descending = part.EndsWith(" desc", StringComparison.Ordinal);
            result = (part.Split(' ')[0], descending, result) switch
            {
                ("Rank", false, null) => SortOrder<Item>.By(i => i.Rank),
                ("Rank", true, null) => SortOrder<Item>.ByDescending(i => i.Rank),
                ("Rank", true, { } r) => r.ThenByDescending(i => i.Rank),
                ("Name", false, null) => SortOrder<Item>.By(i => i.Name),
                ("Code", false, null) => SortOrder<Item>.By(i => i.Code),
                ("Level", true, null) => SortOrder<Item>.ByDescending(i => i.Level),
                _ => throw new ArgumentException(order),
            };
        }

        return result!;
    }

    private sealed class ConstantFinder : ExpressionVisitor
    {
        private readonly List<object?> _constants = [];

        public List<object?> Constants(Expression expression)
        {
            Visit(expression);
            return _constants;
        }

        protected override Expression VisitConstant(ConstantExpression node)
        {
            _constants.Add(node.Value);
            return base.VisitConstant(node);
        }
    }
}
