using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using RapidRepo.EntityFrameworkCore.Tests.Repositories.ReadOnlyRepository.TestData;
using RapidRepo.EntityFrameworkCore.Tests.Repositories.TestData;
using RapidRepo.Repositories;
using RapidRepo.Repositories.Interfaces;

namespace RapidRepo.EntityFrameworkCore.Tests.Repositories.ReadOnlyRepository;

/// <summary>
/// The builder overloads on <see cref="EfReadOnlyRepository{TEntity, TId}"/>: they must be callable on a class-typed
/// receiver, where default interface members are not visible, and forward to the specification overloads.
/// </summary>
public class SpecificationBuilderReadTests : BaseReadOnlyRepositoryTest
{
    private void Seed()
    {
        _dbContext.Employees.AddRange(
            new Employee { FirstName = "Ada", LastName = "Lovelace" },
            new Employee { FirstName = "Alan", LastName = "Turing" },
            new Employee { FirstName = "Grace", LastName = "Hopper" });
        _dbContext.SaveChanges();
        DetachAllEntities();
    }

    [Fact]
    public void AClassReceiver_InfersTheEntityType()
    {
        Seed();

        _sut.GetAll(spec => spec.Where(e => e.FirstName.StartsWith("A")).OrderByDescending(e => e.LastName))
            .Select(e => e.LastName).Should().Equal("Turing", "Lovelace");
        _sut.GetAll(spec => spec.OrderBy(e => e.LastName).Select(e => new { e.LastName }))
            .Select(e => e.LastName).Should().Equal("Hopper", "Lovelace", "Turing");
        _sut.GetAllPaged(spec => spec.All().OrderBy(e => e.LastName), pageIndex: 2, pageSize: 2)
            .Results.Select(e => e.LastName).Should().Equal("Turing");
        _sut.Count(spec => spec.Where(e => e.LastName != "Hopper")).Should().Be(2);
        _sut.GetSingle(spec => spec.Where(e => e.LastName == "Hopper")).FirstName.Should().Be("Grace");
    }

    [Fact]
    public void AnInterfaceReceiver_InfersTheEntityType()
    {
        Seed();
        IReadOnlyEmployeeRepository repository = _sut;

        repository.GetAll(spec => spec.OrderBy(e => e.LastName)).Select(e => e.LastName)
            .Should().Equal("Hopper", "Lovelace", "Turing");
        repository.GetFirst(spec => spec.OrderByDescending(e => e.LastName).Select(e => new { e.FirstName }))
            .FirstName.Should().Be("Alan");
        repository.Any(spec => spec.Where(e => e.LastName == "Turing")).Should().BeTrue();
    }

    [Fact]
    public void BuilderReads_TakeTheOptions()
    {
        Seed();

        _sut.GetAll(spec => spec.All(), new EfReadOptions<Employee> { Track = false });
        _dbContext.ChangeTracker.Entries<Employee>().Should().BeEmpty();

        _sut.GetAll(spec => spec.All());
        _dbContext.ChangeTracker.Entries<Employee>().Should().HaveCount(3);
    }

    [Fact]
    public async Task AsyncBuilderReads_PassTheCancellationToken()
    {
        Seed();
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        (await _sut.GetAllAsync(spec => spec.OrderBy(e => e.LastName), cancellationToken: CancellationToken.None))
            .Should().HaveCount(3);

        Func<Task>[] reads =
        [
            () => _sut.GetAllAsync(spec => spec.All(), cancellationToken: cancelled.Token),
            () => _sut.GetAllAsync(spec => spec.All().Select(e => new { e.Id }), cancellationToken: cancelled.Token),
            () => _sut.CountAsync(spec => spec.All(), cancellationToken: cancelled.Token),
            () => _sut.GetAllPagedAsync(spec => spec.All(), cancellationToken: cancelled.Token),
            () => ((IReadOnlyEmployeeRepository)_sut).GetFirstOrDefaultAsync(spec => spec.All(), cancellationToken: cancelled.Token),
        ];

        foreach (var read in reads)
            await read.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public void ANullBuilder_Throws()
    {
        IReadOnlyRepository<Employee, int> repository = _sut;

        Action[] reads =
        [
            () => _sut.GetAll((Func<SpecificationBuilder<Employee>, Specification<Employee>>)null!),
            () => _sut.GetAll((Func<SpecificationBuilder<Employee>, Specification<Employee, Employee>>)null!),
            () => repository.Count((Func<SpecificationBuilder<Employee>, Specification<Employee>>)null!),
        ];

        foreach (var read in reads)
            read.Should().Throw<ArgumentNullException>().WithParameterName("build");
    }

    [Fact]
    public async Task ABuilderThatReturnsNull_Throws_RatherThanReadingEveryEntity()
    {
        IReadOnlyRepository<Employee, int> repository = _sut;

        Action[] reads =
        [
            () => _sut.GetAll((SpecificationBuilder<Employee> _) => null!),
            () => _sut.GetFirst<string>((SpecificationBuilder<Employee> _) => null!),
            () => repository.Count((SpecificationBuilder<Employee> _) => null!),
            () => _sut.GetAllPaged((SpecificationBuilder<Employee> _) => null!),
        ];
        foreach (var read in reads)
            read.Should().Throw<ArgumentNullException>().WithParameterName("build").WithMessage("*spec.All()*");

        await _sut.Invoking(r => r.GetAllAsync((SpecificationBuilder<Employee> _) => null!))
            .Should().ThrowAsync<ArgumentNullException>();
        _sut.GetAll(spec => spec.All()).Should().BeEmpty("spec.All() is the way to read every entity");
    }

    [Fact]
    public void BuilderReads_ReachAnOverriddenSpecificationOverload()
    {
        var repository = new CountingRepository(_dbContext);

        repository.GetAll(spec => spec.All());
        ((IReadOnlyRepository<Employee, int>)repository).GetAll(spec => spec.All());

        repository.SpecificationReads.Should().Be(2);
    }

    [Fact]
    public void ConditionAndSelectorReads_ReachAnOverriddenSpecificationOverload()
    {
        var repository = new CountingRepository(_dbContext);

        repository.GetAll();
        repository.GetAll(e => e.FirstName == "Ada");
        repository.GetAll(e => new { e.LastName });

        repository.SpecificationReads.Should().Be(2, "the selector read goes through the projecting overload");
        repository.ProjectingReads.Should().Be(1);
    }

    private sealed class CountingRepository(DbContext dbContext) : EfReadOnlyRepository<Employee, int>(dbContext)
    {
        public int SpecificationReads { get; private set; }

        public int ProjectingReads { get; private set; }

        public override IEnumerable<Employee> GetAll(Specification<Employee>? specification = null, ReadOptions? options = null)
        {
            SpecificationReads++;
            return base.GetAll(specification, options);
        }

        public override IEnumerable<TResult> GetAll<TResult>(
            Specification<Employee, TResult> specification,
            ReadOptions? options = null)
        {
            ProjectingReads++;
            return base.GetAll(specification, options);
        }
    }
}
