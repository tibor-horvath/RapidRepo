using RapidRepo.EntityFrameworkCore.Tests.Repositories.TestData;
using RapidRepo.UnitOfWork;

namespace RapidRepo.EntityFrameworkCore.Tests.Repositories.BaseRepository.TestData;

internal class TestUnitOfWork : EfUnitOfWork<Guid>
{
    public IEmployeeRepository Employees { get; set; }
    public ICompanyRepository Companies { get; set; }

    public TestUnitOfWork(
        TestDbContext dbContext,
        IEmployeeRepository employeeRepository,
        ICompanyRepository companies)
        // Deliberately the obsolete constructor: base(db, default) must keep choosing it over the dependencies one.
#pragma warning disable CS0618
        : base(dbContext, default)
#pragma warning restore CS0618
    {
        Employees = employeeRepository;
        Companies = companies;
    }
}
