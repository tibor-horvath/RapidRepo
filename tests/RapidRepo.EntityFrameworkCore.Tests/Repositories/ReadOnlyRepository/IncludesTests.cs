using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using RapidRepo.EntityFrameworkCore.Tests.Repositories.TestData;
using RapidRepo.Repositories;

namespace RapidRepo.EntityFrameworkCore.Tests.Repositories.ReadOnlyRepository;

/// <summary>
/// How the EF provider translates the provider-neutral <see cref="ReadOptions{TEntity}.Includes"/>, and honours
/// <see cref="ReadOptions.Track"/>.
/// </summary>
public class IncludesTests : BaseReadOnlyRepositoryTest
{
    private sealed class CompanyRepository(DbContext dbContext) : EfReadOnlyRepository<Company, Guid>(dbContext);

    private Guid SeedCompany()
    {
        var ada = new Employee { FirstName = "Ada", LastName = "Lovelace" };
        var company = new Company
        {
            Name = "Analytical Engines",
            Employees =
            [
                ada,
                new Employee { FirstName = "Alan", LastName = "Turing", Manager = ada },
                new Employee { FirstName = "Grace", LastName = "Hopper", Manager = ada },
            ],
        };

        _dbContext.Companies.Add(company);
        _dbContext.SaveChanges();
        DetachAllEntities();
        return company.Id;
    }

    private int TuringId() => _dbContext.Employees.AsNoTracking().Single(e => e.LastName == "Turing").Id;

    [Fact]
    public void Includes_LoadAReference()
    {
        SeedCompany();

        var turing = _sut.GetById(TuringId(), new ReadOptions<Employee>
        {
            Includes = Includes<Employee>.Of(e => e.Manager),
            Track = false,
        });

        turing!.Manager!.LastName.Should().Be("Lovelace");
    }

    [Fact]
    public void Includes_ThenInclude_FromEachElementOfACollection()
    {
        var companyId = SeedCompany();
        var companies = new CompanyRepository(_dbContext);

        var company = companies.GetById(companyId, new ReadOptions<Company>
        {
            Includes = Includes<Company>.Of(c => c.Employees).ThenInclude(e => e.Manager),
            Track = false,
        });

        company!.Employees.Should().HaveCount(3);
        company.Employees.Single(e => e.LastName == "Turing").Manager!.LastName.Should().Be("Lovelace");
    }

    [Fact]
    public void Includes_FilteredNavigation_LoadsOnlyTheMatchingElements()
    {
        var companyId = SeedCompany();
        var companies = new CompanyRepository(_dbContext);

        var company = companies.GetById(companyId, new ReadOptions<Company>
        {
            Includes = Includes<Company>.Of(c => c.Employees.Where(e => e.LastName != "Hopper")),
            Track = false,
        });

        company!.Employees.Select(e => e.LastName).Should().BeEquivalentTo(["Lovelace", "Turing"]);
    }

    [Fact]
    public void Includes_SeveralPaths_AreAllLoaded()
    {
        var companyId = SeedCompany();
        var companies = new CompanyRepository(_dbContext);

        // The second path starts from the entity again, and ThenInclude extends that one, not the first.
        var includes = Includes<Company>
            .Of(c => c.Employees)
            .Include(c => c.Employees).ThenInclude(e => e.Manager);

        includes.Paths.Should().HaveCount(2);
        includes.Paths[0].Navigations.Should().HaveCount(1);
        includes.Paths[1].Navigations.Should().HaveCount(2);

        var company = companies.GetById(companyId, new ReadOptions<Company> { Includes = includes, Track = false });

        company!.Employees.Single(e => e.LastName == "Turing").Manager.Should().NotBeNull();
    }

    [Fact]
    public void EfReadOptions_AppliesIncludes_AndInclude()
    {
        var companyId = SeedCompany();
        var companies = new CompanyRepository(_dbContext);

        var company = companies.GetById(companyId, new EfReadOptions<Company>
        {
            Includes = Includes<Company>.Of(c => c.Employees),
            Include = q => q.Include(c => c.Employees).ThenInclude(e => e.Manager),
            Track = false,
        });

        company!.Employees.Should().HaveCount(3);
        company.Employees.Single(e => e.LastName == "Turing").Manager!.LastName.Should().Be("Lovelace");
    }

    [Fact]
    public void Includes_ThenInclude_FromABaseTypeOfAReference_Translates()
    {
        // IThenIncludable is covariant, so a ThenInclude may start from a base type of the reference it follows.
        // The translator must pass EF that base type, as EF's own covariant ThenInclude would; translation only, as
        // the test model has no navigation declared on a base type.
        var includes = Includes<Employee>.Of(e => e.Manager).ThenInclude((RapidRepo.Entities.BaseEntity<int> m) => m.Id);

        var translate = () => RapidRepo.EntityFrameworkCore.Internal.IncludeTranslator.Apply(_dbContext.Employees.AsQueryable(), includes);

        translate.Should().NotThrow().Which.Expression.ToString().Should().Contain("ThenInclude");
    }

    [Fact]
    public void Includes_AreImmutable()
    {
        var root = Includes<Company>.Of(c => c.Employees);

        var extended = root.ThenInclude(e => e.Manager);
        var other = root.Include(c => c.Employees);

        root.Paths.Should().ContainSingle().Which.Navigations.Should().HaveCount(1);
        extended.Paths.Should().ContainSingle().Which.Navigations.Should().HaveCount(2);
        other.Paths.Should().HaveCount(2);
    }

    [Fact]
    public void Includes_PathsAndNavigations_CannotBeChangedThroughACast()
    {
        var includes = Includes<Company>.Of(c => c.Employees).ThenInclude(e => e.Manager);

        var setPath = () => ((IList<IncludePath>)includes.Paths)[0] = includes.Paths[0];
        var setNavigation = () => ((IList<System.Linq.Expressions.LambdaExpression>)includes.Paths[0].Navigations)[0] =
            includes.Paths[0].Navigations[1];

        setPath.Should().Throw<NotSupportedException>();
        setNavigation.Should().Throw<NotSupportedException>();
    }

    [Fact]
    public void ReadOptions_TrackFalse_ReturnsDetachedEntities()
    {
        SeedCompany();

        var result = _sut.GetAll(e => e.LastName == "Turing", options: new ReadOptions { Track = false }).Single();

        _dbContext.Entry(result).State.Should().Be(EntityState.Detached);
    }

    [Fact]
    public void ReadOptions_ByDefault_Track()
    {
        SeedCompany();

        new ReadOptions().Track.Should().BeTrue();
        new ReadOptions<Employee>().Track.Should().BeTrue();
        new EfReadOptions<Employee>().Track.Should().BeTrue();

        var result = _sut.GetAll(e => e.LastName == "Turing", options: new ReadOptions<Employee>()).Single();

        _dbContext.Entry(result).State.Should().Be(EntityState.Unchanged);
    }

    [Fact]
    public void ReadOptions_ForAnotherEntityType_OnlyIncludeDeletedApplies()
    {
        SeedCompany();

        // Track = false and the includes are meant for Company; for Employee only IncludeDeleted carries over.
        var options = new ReadOptions<Company> { Track = false, Includes = Includes<Company>.Of(c => c.Employees) };

        var result = _sut.GetAll(options: options).ToList();

        result.Should().OnlyContain(e => _dbContext.Entry(e).State == EntityState.Unchanged);
    }

    [Fact]
    public void EfReadOptions_Track_IsTheSameValueAsReadOptionsTrack()
    {
        var options = new EfReadOptions<Employee> { Track = false };

        ((ReadOptions)options).Track.Should().BeFalse();
        ((ReadOptions<Employee>)options).Track.Should().BeFalse();
    }
}
