using System.Linq;
using Microsoft.CodeAnalysis;

namespace RapidRepo.SourceGenerators;

/// <summary>
/// The repository interfaces every repository property type derives from: <c>IRepository&lt;,&gt;</c>,
/// <c>IReadOnlyRepository&lt;,&gt;</c> and <c>IWriteRepository&lt;,&gt;</c>, as far as the compilation has them.
/// </summary>
internal sealed class RepositoryRoots
{
    private const string IRepositoryFqn   = "RapidRepo.Repositories.Interfaces.IRepository`2";
    private const string IReadOnlyRepoFqn = "RapidRepo.Repositories.Interfaces.IReadOnlyRepository`2";
    private const string IWriteRepoFqn    = "RapidRepo.Repositories.Interfaces.IWriteRepository`2";

    private readonly INamedTypeSymbol[] _definitions;

    private RepositoryRoots(INamedTypeSymbol? repository, INamedTypeSymbol[] definitions)
    {
        Repository = repository;
        _definitions = definitions;
    }

    /// <summary><c>IRepository&lt;,&gt;</c>, or <see langword="null"/> when the compilation lacks it.</summary>
    public INamedTypeSymbol? Repository { get; }

    /// <summary>Whether the compilation has none of the repository interfaces.</summary>
    public bool IsEmpty => _definitions.Length == 0;

    public static RepositoryRoots For(Compilation compilation)
    {
        var repository = compilation.GetTypeByMetadataName(IRepositoryFqn);
        var definitions = new[] { repository, compilation.GetTypeByMetadataName(IReadOnlyRepoFqn), compilation.GetTypeByMetadataName(IWriteRepoFqn) }
            .Where(t => t is not null)
            .Select(t => t!)
            .ToArray();

        return new RepositoryRoots(repository, definitions);
    }

    /// <summary>Whether <paramref name="type"/> is a constructed repository interface, such as <c>IRepository&lt;User, Guid&gt;</c>.</summary>
    public bool IsRoot(INamedTypeSymbol type) =>
        type.IsGenericType && _definitions.Any(d => SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, d));

    /// <summary>The first repository interface <paramref name="type"/> derives from, or <see langword="null"/>.</summary>
    public INamedTypeSymbol? FindIn(INamedTypeSymbol type) => type.AllInterfaces.FirstOrDefault(IsRoot);
}
