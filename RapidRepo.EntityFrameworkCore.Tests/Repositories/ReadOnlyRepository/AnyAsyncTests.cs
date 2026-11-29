using System.Linq.Expressions;
using AwesomeAssertions;
using RapidRepo.EntityFrameworkCore.Tests.Repositories.TestData;

namespace RapidRepo.EntityFrameworkCore.Tests.Repositories.ReadOnlyRepository;
public class AnyAsyncTests : BaseReadOnlyRepositoryTest
{
    [Fact]
    public async Task AnyAsync_ShouldReturnTrue_WhenConditionIsMet()
    {
        // Arrange
        var employee = new Employee
        {
            FirstName = "John",
            LastName = "Doe",
            DateOfBirth = new DateTime(1990, 1, 1),
        };

        _dbContext.Employees.Add(employee);
        _dbContext.SaveChanges();

        // Act
        var result = await _sut.AnyAsync(e => e.Id == employee.Id);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task AnyAsync_ShouldReturnFalse_WhenConditionIsNotMet()
    {
        // Arrange
        var employee = new Employee
        {
            FirstName = "John",
            LastName = "Doe",
            DateOfBirth = new DateTime(1990, 1, 1),
        };

        _dbContext.Employees.Add(employee);
        _dbContext.SaveChanges();

        // Act
        var result = await _sut.AnyAsync(e => e.Id == employee.Id + 1);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task AnyAsync_ShouldThrowArgumentNullException_WhenConditionIsNull()
    {
        var act = async () => await _sut.AnyAsync((Expression<Func<Employee, bool>>)null!);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }
}
