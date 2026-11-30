using AwesomeAssertions;
using RapidRepo.EntityFrameworkCore.Tests.Repositories.TestData;

namespace RapidRepo.EntityFrameworkCore.Tests.Repositories.ReadOnlyRepository;
public class GetSingleOrDefaultAsyncSelectorTests : BaseReadOnlyRepositoryTest
{
    [Fact]
    public async Task GetSingleOrDefault_WithSelector_ShouldReturnSingleEntity()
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
        var result = await _sut.GetSingleOrDefaultAsync(spec => spec.Where(x => x.FirstName == "John").Select(e => new { e.FirstName, e.LastName }));

        // Assert
        result.Should().BeEquivalentTo(new { employee1.FirstName, employee1.LastName });
    }

    [Fact]
    public async Task GetSingleOrDefault_WithSelector_ShouldReturnDefaultEntity()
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
        var result = await _sut.GetSingleOrDefaultAsync(spec => spec.Where(x => x.FirstName == "Jack").Select(e => new { e.FirstName, e.LastName }));

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetSingleOrDefaultAsync_WithSelector_ShouldThrowArgumentNullException_WhenSelectorIsNull()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => _sut.GetSingleOrDefaultAsync<string>(selector: null!));
    }
}
