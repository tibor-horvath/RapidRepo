using AwesomeAssertions;
using RapidRepo.Entities;
using RapidRepo.Repositories;
using System.Linq.Expressions;
using System.Reflection;

namespace RapidRepo.Tests.Repositories;

/// <summary>
/// The portable subset: what every provider must translate, and the message for what falls outside it.
/// </summary>
public class PortableExpressionsTests
{
    public sealed class Owner : BaseEntity<int>
    {
        public string Name { get; set; } = "";
    }

    public sealed class Address
    {
        public string City { get; set; } = "";

        /// <summary>A method named CompareTo that implements no comparison contract.</summary>
        public int CompareTo(string other) => string.CompareOrdinal(City, other);
    }

    public sealed class Item : BaseEntity<int>
    {
        public string Name { get; set; } = "";

        public string? Note { get; set; }

        public int Rank { get; set; }

        public int? OwnerId { get; set; }

        public Owner? Owner { get; set; }

        public Address Address { get; set; } = new();

        public List<Owner> Owners { get; set; } = [];

        public List<int> Scores { get; set; } = [];

        public Guid Code { get; set; }
    }

    private sealed record Row(string Name, int Rank);

    private static readonly int[] Ranks = [1, 2];

    // ── Conditions ─────────────────────────────────────────────────────────────

    public static TheoryData<Expression<Func<Item, bool>>> PortableConditions()
    {
        var name = "a";
        var id = 3;
        var names = new List<string> { "a" };
        return new()
        {
            i => i.Rank > 1 && i.Name != name,
            i => !(i.Rank == 1) || i.Note == null,
            i => 2 <= i.Rank,
            i => i.OwnerId == id,
            i => id.Equals(i.Id),
            i => i.Name.Length > 2,
            i => i.Address.City == "Pécs",
            i => i.Name.StartsWith(name) || i.Name.EndsWith("z") || i.Name.Contains("m"),
            i => names.Contains(i.Name),
            i => Ranks.Contains(i.Rank),
            i => string.Compare(i.Name, name) > 0,
            i => i.Name.CompareTo(name) <= 0,
            i => i.Rank > name.ToUpperInvariant().Length,
            i => i.OwnerId != null,
            i => i.Code.CompareTo(Guid.Empty) > 0,
        };
    }

    [Theory]
    [MemberData(nameof(PortableConditions))]
    public void EnsureCondition_AcceptsThePortableSubset(Expression<Func<Item, bool>> condition)
    {
        var check = () => PortableExpressions.EnsureCondition(condition);

        check.Should().NotThrow();
    }

    public static TheoryData<Expression<Func<Item, bool>>, string> NonPortableConditions() => new()
    {
        { i => IsTop(i.Rank), "*IsTop*" },
        { i => i.Name.ToUpperInvariant() == "A", "*ToUpperInvariant*" },
        { i => i.Owner!.Name == "x", "*Owner*navigates*" },
        { i => i.Name.StartsWith(i.Note!), "*StartsWith*" },
        { i => i.Owners.Any(), "*Any*" },
        { i => i.Address.CompareTo("x") > 0, "*CompareTo*" },
    };

    [Theory]
    [MemberData(nameof(NonPortableConditions))]
    public void EnsureCondition_RejectsWhatIsNotPortable_NamingTheLambdaAndTheNode(Expression<Func<Item, bool>> condition, string message)
    {
        var check = () => PortableExpressions.EnsureCondition(condition);

        check.Should().Throw<NotSupportedException>().WithMessage(message).WithMessage("*condition*");
    }

    [Fact]
    public void EnsureCondition_AcceptsAnAllowedMethod()
    {
        Expression<Func<Item, bool>> condition = i => IsTop(i.Rank);
        var isTop = typeof(PortableExpressionsTests).GetMethod(nameof(IsTop), BindingFlags.NonPublic | BindingFlags.Static)!;

        var check = () => PortableExpressions.EnsureCondition(condition, [isTop]);

        check.Should().NotThrow();
    }

    [Fact]
    public void EnsureCondition_AGenericMethodDefinition_AllowsEveryInstantiation()
    {
        Expression<Func<Item, bool>> condition = i => Same(i.Rank, 1) && Same(i.Name, "a");
        var same = typeof(PortableExpressionsTests).GetMethod(nameof(Same), BindingFlags.NonPublic | BindingFlags.Static)!;

        var check = () => PortableExpressions.EnsureCondition(condition, [same]);

        check.Should().NotThrow();
    }

    [Fact]
    public void EnsureCondition_AnAllowedMethod_MayTakeTheEntityItself()
    {
        Expression<Func<Item, bool>> condition = i => IsVip(i);
        var isVip = typeof(PortableExpressionsTests).GetMethod(nameof(IsVip), BindingFlags.NonPublic | BindingFlags.Static)!;

        var allowed = () => PortableExpressions.EnsureCondition(condition, [isVip]);
        var notAllowed = () => PortableExpressions.EnsureCondition(condition);

        allowed.Should().NotThrow();
        notAllowed.Should().Throw<NotSupportedException>();
    }

    [Fact]
    public void EnsureCondition_Null_Throws()
    {
        var check = () => PortableExpressions.EnsureCondition(null!);

        check.Should().Throw<ArgumentNullException>();
    }

    // ── Sort keys ──────────────────────────────────────────────────────────────

    [Fact]
    public void EnsureSortKey_AcceptsADirectProperty_EvenBoxed()
    {
        Expression<Func<Item, object>> boxed = i => i.Rank;
        Expression<Func<Item, string>> name = i => i.Name;

        Expression<Func<Item, object?>> nullable = i => i.OwnerId;

        PortableExpressions.EnsureSortKey(boxed);
        PortableExpressions.EnsureSortKey(name);
        PortableExpressions.EnsureSortKey(nullable);
    }

    [Fact]
    public void EnsureSortKey_WithoutTheEntityParameter_Throws()
    {
        Expression<Func<int>> key = () => 1;

        var check = () => PortableExpressions.EnsureSortKey(key);

        check.Should().Throw<NotSupportedException>().WithMessage("*sort key*");
    }

    public static TheoryData<Expression<Func<Item, object?>>> NonPortableSortKeys() => new()
    {
        i => i.Name.Length,
        i => i.Address.City,
        i => i.Rank + 1,
        i => i.Owner,
        i => i.Address,
        i => i.Scores,
    };

    [Theory]
    [MemberData(nameof(NonPortableSortKeys))]
    public void EnsureSortKey_RejectsAnythingButADirectScalarProperty(Expression<Func<Item, object?>> key)
    {
        var check = () => PortableExpressions.EnsureSortKey(key);

        check.Should().Throw<NotSupportedException>().WithMessage("*sort key*");
    }

    // ── Selectors ──────────────────────────────────────────────────────────────

    public static TheoryData<Expression<Func<Item, object?>>> PortableSelectors() => new()
    {
        i => i,
        i => i.Owner!.Name,
        i => new { i.Name, Twice = i.Rank * 2 },
        i => new Row(i.Name + "!", i.Rank),
        i => new Address { City = i.Note ?? "none" },
        i => new[] { i.Rank, i.Id },
        i => i.Rank > 1 ? "high" : "low",
        i => i.Name.StartsWith("a"),
    };

    [Theory]
    [MemberData(nameof(PortableSelectors))]
    public void EnsureSelector_AcceptsProjections(Expression<Func<Item, object?>> selector)
    {
        var check = () => PortableExpressions.EnsureSelector(selector);

        check.Should().NotThrow();
    }

    public static TheoryData<Expression<Func<Item, object?>>, string> NonPortableSelectors() => new()
    {
        { i => Describe(i), "*Describe*" },
        { i => i.Name.Trim(), "*Trim*" },
        { i => i.Owners.Count(), "*Count*" },
    };

    [Theory]
    [MemberData(nameof(NonPortableSelectors))]
    public void EnsureSelector_RejectsMethodCallsOnTheEntity(Expression<Func<Item, object?>> selector, string message)
    {
        var check = () => PortableExpressions.EnsureSelector(selector);

        check.Should().Throw<NotSupportedException>().WithMessage(message).WithMessage("*selector*");
    }

    private static bool IsTop(int rank) => rank > 10;

    private static bool Same<T>(T left, T right) => EqualityComparer<T>.Default.Equals(left, right);

    private static string Describe(Item item) => item.Name;

    private static bool IsVip(Item item) => item.Rank > 10;
}
