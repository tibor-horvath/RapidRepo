using AwesomeAssertions;
using RapidRepo.Repositories;
using System.Linq.Expressions;

namespace RapidRepo.Tests.Repositories;

public class SpecificationTests
{
    private sealed class Person
    {
        public string Name { get; init; } = "";
        public int Age { get; init; }
        public bool IsActive { get; init; }
    }

    private sealed class ActivePeople() : Specification<Person>(p => p.IsActive, SortOrder<Person>.By(p => p.Name));

    private static readonly Person[] People =
    [
        new() { Name = "Ada", Age = 36, IsActive = true },
        new() { Name = "Bob", Age = 17, IsActive = true },
        new() { Name = "Cy", Age = 52, IsActive = false },
        new() { Name = "Di", Age = 12, IsActive = false },
    ];

    private static string[] Match(Specification<Person> specification) =>
        specification.Criteria is null
            ? People.Select(p => p.Name).ToArray()
            : People.Where(specification.Criteria.Compile()).Select(p => p.Name).ToArray();

    [Fact]
    public void New_WithoutArguments_HasNoCriteriaAndNoOrder()
    {
        var specification = new Specification<Person>();

        specification.Criteria.Should().BeNull();
        specification.Order.Should().BeNull();
    }

    [Fact]
    public void Where_SetsCriteria()
    {
        Match(Specification<Person>.Where(p => p.Age >= 18)).Should().Equal("Ada", "Cy");
    }

    [Fact]
    public void Where_Null_Throws()
    {
        var act = () => Specification<Person>.Where(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void And_RequiresBothConditions()
    {
        Match(Specification<Person>.Where(p => p.IsActive).And(p => p.Age >= 18)).Should().Equal("Ada");
    }

    [Fact]
    public void Or_AcceptsEitherCondition()
    {
        Match(Specification<Person>.Where(p => p.Age < 13).Or(p => p.Age > 50)).Should().Equal("Cy", "Di");
    }

    [Fact]
    public void Not_Negates()
    {
        Match(Specification<Person>.Where(p => p.IsActive).Not()).Should().Equal("Cy", "Di");
    }

    [Fact]
    public void Operators_ComposeLikeTheMethods()
    {
        var active = Specification<Person>.Where(p => p.IsActive);
        var adult = Specification<Person>.Where(p => p.Age >= 18);

        Match(active & adult).Should().Equal("Ada");
        Match(active | adult).Should().Equal("Ada", "Bob", "Cy");
        Match(!active).Should().Equal("Cy", "Di");
        Match(!(active | adult)).Should().Equal("Di");
    }

    [Fact]
    public void And_WithEmptySpecification_KeepsTheOtherCriteria()
    {
        var active = Specification<Person>.Where(p => p.IsActive);

        Match(new Specification<Person>() & active).Should().Equal("Ada", "Bob");
        Match(active & new Specification<Person>()).Should().Equal("Ada", "Bob");
    }

    [Fact]
    public void SortOrderKeys_CannotBeChangedThroughTheSpecification()
    {
        var specification = new ActivePeople();

        var change = () => ((IList<SortKey>)specification.Order!.Keys)[0] = default;

        change.Should().Throw<NotSupportedException>();
    }

    [Fact]
    public void Or_WithEmptySpecification_MatchesEverything()
    {
        var specification = Specification<Person>.Where(p => p.IsActive) | new Specification<Person>();

        specification.Criteria.Should().BeNull();
    }

    [Fact]
    public void Not_OfEmptySpecification_MatchesNothing()
    {
        Match(!new Specification<Person>()).Should().BeEmpty();
    }

    [Fact]
    public void Composition_RebindsParameters_WithoutInvokeNodes()
    {
        var specification = !(Specification<Person>.Where(a => a.IsActive) & Specification<Person>.Where(b => b.Age > 1))
            | Specification<Person>.Where(c => c.Name == "Cy");

        var criteria = specification.Criteria!;
        var finder = new NodeFinder();
        finder.Visit(criteria.Body);

        finder.HasInvoke.Should().BeFalse();
        finder.Parameters.Should().OnlyContain(p => p == criteria.Parameters[0]);
    }

    [Fact]
    public void Composition_KeepsLeftOrder_ElseTakesRightOrder()
    {
        var byName = SortOrder<Person>.By(p => p.Name);
        var byAge = SortOrder<Person>.By(p => p.Age);

        (new Specification<Person>(order: byName) & new Specification<Person>(order: byAge)).Order.Should().BeSameAs(byName);
        (new Specification<Person>() | new Specification<Person>(order: byAge)).Order.Should().BeSameAs(byAge);
        (!new Specification<Person>(order: byName)).Order.Should().BeSameAs(byName);
    }

    [Fact]
    public void OrderBy_ReplacesTheOrder_AndThenByExtendsIt()
    {
        var specification = Specification<Person>.Where(p => p.IsActive)
            .OrderBy(p => p.Age)
            .OrderByDescending(p => p.Name)
            .ThenBy(p => p.Age);

        specification.Order!.Keys.Select(k => k.Descending).Should().Equal(true, false);
        specification.Order.Keys.Select(k => k.Key.ReturnType).Should().Equal(typeof(string), typeof(int));
        specification.Criteria.Should().NotBeNull();
    }

    [Fact]
    public void OrderBy_Null_RemovesTheOrder()
    {
        new ActivePeople().OrderBy((SortOrder<Person>?)null).Order.Should().BeNull();
    }

    [Fact]
    public void ThenBy_WithoutOrder_Throws()
    {
        var act = () => new Specification<Person>().ThenBy(p => p.Age);

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Methods_ReturnNewInstances_LeavingTheOriginalUnchanged()
    {
        var original = new ActivePeople();
        var criteria = original.Criteria;
        var order = original.Order;

        _ = original.And(p => p.Age > 1).Or(p => p.Age < 1).Not().OrderBy(p => p.Age).Select(p => new { p.Name });

        original.Criteria.Should().BeSameAs(criteria);
        original.Order.Should().BeSameAs(order);
    }

    [Fact]
    public void Subclass_NamesAReusableQuery()
    {
        var specification = new ActivePeople();

        Match(specification).Should().Equal("Ada", "Bob");
        specification.Order!.Keys.Should().ContainSingle();
    }

    [Fact]
    public void Select_KeepsCriteriaAndOrder_AndSetsTheSelector()
    {
        var specification = new ActivePeople().Select(p => new { p.Name });

        specification.Criteria.Should().NotBeNull();
        specification.Order.Should().NotBeNull();
        specification.Selector.Compile()(People[0]).Name.Should().Be("Ada");
    }

    [Fact]
    public void ProjectingSpecification_RefiningMethods_KeepTheSelector()
    {
        var specification = Specification<Person>.Where(p => p.IsActive)
            .Select(p => new { p.Name })
            .And(p => p.Age >= 18)
            .Or(p => p.Age > 50)
            .OrderBy(p => p.Age)
            .ThenByDescending(p => p.Name);

        specification.Selector.Should().NotBeNull();
        specification.Order!.Keys.Should().HaveCount(2);
        Match(specification).Should().Equal("Ada", "Cy");
    }

    [Fact]
    public void ProjectingSpecification_NullSelector_Throws()
    {
        var act = () => new Specification<Person, string>(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    private sealed class NodeFinder : ExpressionVisitor
    {
        public bool HasInvoke { get; private set; }

        public List<ParameterExpression> Parameters { get; } = [];

        protected override Expression VisitInvocation(InvocationExpression node)
        {
            HasInvoke = true;
            return base.VisitInvocation(node);
        }

        protected override Expression VisitParameter(ParameterExpression node)
        {
            Parameters.Add(node);
            return base.VisitParameter(node);
        }
    }
}
