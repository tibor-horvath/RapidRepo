using AwesomeAssertions;

namespace RapidRepo.Testing.Tests;

/// <summary>
/// RapidRepo.Testing goes into application test projects: it must not pull in EF Core, a test framework, or
/// anything else besides RapidRepo.
/// </summary>
public class PackageDependencyTests
{
    [Fact]
    public void TheAssembly_ReferencesOnlyRapidRepoAndTheFramework()
    {
        var references = typeof(InMemoryStore).Assembly
            .GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(name => !name.StartsWith("System", StringComparison.Ordinal) && name != "netstandard" && name != "mscorlib")
            .ToList();

        references.Should().Equal("RapidRepo");
    }
}
