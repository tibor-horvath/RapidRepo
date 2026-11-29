using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using RapidRepo.EntityFrameworkCore.Tests.Repositories.TestData;
using RapidRepo.Repositories;

namespace RapidRepo.EntityFrameworkCore.Tests.Repositories.ReadOnlyRepository;

/// <summary>
/// The EF specifics of specification reads: <see cref="EfReadOptions{TEntity}"/> hints, tracking, the order conflict
/// with <see cref="EfReadOptions{TEntity}.OrderBy"/>, and <c>BuildQuery(Specification, ReadOptions)</c>. The
/// provider-neutral behaviour is covered by the conformance suite.
/// </summary>
public class SpecificationReadTests : BaseReadOnlyRepositoryTest
{
    private static readonly Specification<Employee> ByLastName = new Specification<Employee>().OrderBy(e => e.LastName);

    private void Seed()
    {
        var manager = new Employee { FirstName = "Ada", LastName = "Lovelace" };
        _dbContext.Employees.AddRange(
            manager,
            new Employee { FirstName = "Alan", LastName = "Turing", Manager = manager },
            new Employee { FirstName = "Grace", LastName = "Hopper", Manager = manager },
            new Employee { FirstName = "Alonzo", LastName = "Church", DeletedAt = DateTime.UtcNow });
        _dbContext.SaveChanges();
        DetachAllEntities();
    }

    [Fact]
    public void GetAll_TracksEntities_UnlessTheOptionsSayOtherwise()
    {
        Seed();

        _sut.GetAll(ByLastName);
        _dbContext.ChangeTracker.Entries<Employee>().Should().HaveCount(3);

        DetachAllEntities();
        _sut.GetAll(ByLastName, new EfReadOptions<Employee> { Track = false });
        _dbContext.ChangeTracker.Entries<Employee>().Should().BeEmpty();
    }

    [Fact]
    public void Projections_AreNeverTracked()
    {
        Seed();

        _sut.GetAll(ByLastName.Select(e => new { e.LastName, e.Manager }));

        _dbContext.ChangeTracker.Entries<Employee>().Should().BeEmpty();
    }

    [Fact]
    public void Include_LoadsRelatedData()
    {
        Seed();

        var turing = _sut.GetSingle(
            Specification<Employee>.Where(e => e.LastName == "Turing"),
            new EfReadOptions<Employee> { Include = q => q.Include(e => e.Manager!) });

        turing.Manager!.LastName.Should().Be("Lovelace");
    }

#pragma warning disable RRMIG002 // These tests cover the deprecated EfReadOptions.OrderBy.
    [Fact]
    public void OrderInBothTheSpecificationAndEfOrderBy_Throws()
    {
        Seed();
        var options = new EfReadOptions<Employee> { OrderBy = q => q.OrderByDescending(e => e.LastName) };

        Action[] reads =
        [
            () => _sut.GetAll(ByLastName, options),
            () => _sut.GetFirst(ByLastName, options),
            () => _sut.GetAllPaged(ByLastName, options: options),
            () => _sut.Count(ByLastName, options),
            () => _sut.GetAll(ByLastName.Select(e => new { e.LastName }), options),
        ];

        foreach (var read in reads)
            read.Should().Throw<ArgumentException>().WithMessage("*EfReadOptions.OrderBy*");
    }

    [Fact]
    public void EfOrderBy_AloneStillOrdersASpecificationRead()
    {
        Seed();
        var options = new EfReadOptions<Employee> { OrderBy = q => q.OrderByDescending(e => e.LastName) };

        _sut.GetAll(new Specification<Employee>(), options).Select(e => e.LastName)
            .Should().Equal("Turing", "Lovelace", "Hopper");
        _sut.GetAllPaged(new Specification<Employee>(), pageSize: 2, options: options).Results.Select(e => e.LastName)
            .Should().Equal("Turing", "Lovelace");
    }
#pragma warning restore RRMIG002

    [Fact]
    public void BuildQuery_AppliesTheSpecificationAndTheOptions()
    {
        Seed();
        var repository = new QueryingRepository(_dbContext);

        repository.Names(Specification<Employee>.Where(e => e.FirstName.StartsWith("A")).OrderByDescending(e => e.LastName))
            .Should().Equal("Turing", "Lovelace");
        repository.Names(null, new ReadOptions { IncludeDeleted = true }).Should().HaveCount(4);
    }

    private sealed class QueryingRepository(DbContext dbContext) : EfReadOnlyRepository<Employee, int>(dbContext)
    {
        public List<string> Names(Specification<Employee>? specification, ReadOptions? options = null) =>
            BuildQuery(specification, options).Select(e => e.LastName).ToList();
    }
}
