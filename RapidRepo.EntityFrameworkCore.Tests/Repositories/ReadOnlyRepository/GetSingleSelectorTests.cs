using AwesomeAssertions;
using RapidRepo.EntityFrameworkCore.Tests.Repositories.TestData;

namespace RapidRepo.EntityFrameworkCore.Tests.Repositories.ReadOnlyRepository;
public class GetSingleSelectorTests : BaseReadOnlyRepositoryTest
{
    [Fact]
    public void GetSingle_WithSelector_ShouldReturnSingleEntity()
    {
        // Arrange
        var employee1 = new Employee
        {
            FirstName = "John",
            LastName = "Doe",
            DateOfBirth = new DateTime(1990, 1, 1),
        };

        var employee2 = new Employee
        {
            FirstName = "Luke",
            LastName = "Lucky",
            DateOfBirth = new DateTime(1990, 1, 1),
        };

        _dbContext.Employees.Add(employee1);
        _dbContext.Employees.Add(employee2);
        _dbContext.SaveChanges();
        DetachAllEntities();

        // Act
        var result = _sut.GetSingle(spec => spec.Where(x => x.FirstName == "John").Select(e => new { e.FirstName, e.LastName }));

        // Assert
        result.Should().BeEquivalentTo(new { employee1.FirstName, employee1.LastName });
    }

    [Fact]
    public void GetSingle_WithSelector_ShouldThrowArgumentNullException_WhenSelectorIsNull()
    {
        // Act
        Action act = () => _sut.GetSingle<string>(selector: null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }
}
