using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace RapidRepo.SourceGenerators;

/// <summary>
/// Turns the repository properties a unit-of-work interface declares into the members a class implements them with.
/// </summary>
internal sealed class RepositoryContract
{
    private readonly RepositoryRoots _roots;

    private RepositoryContract(RepositoryRoots roots) => _roots = roots;

    internal static RepositoryContract For(Compilation compilation) => new(RepositoryRoots.For(compilation));

    /// <summary>
    /// The repository properties <paramref name="iface"/> declares itself (not those it inherits), as the class
    /// implements them. A property of any other type, or with a setter, is left to the class: the generated
    /// implementation is get-only.
    /// </summary>
    internal IEnumerable<PropertyModel> DeclaredProperties(INamedTypeSymbol iface)
    {
        foreach (var member in iface.GetMembers())
        {
            if (member is not IPropertySymbol { IsStatic: false, IsAbstract: true, IsIndexer: false, GetMethod: not null, SetMethod: null } property)
                continue;

            if (FromProperty(property) is { } model)
                yield return model;
        }
    }

    private PropertyModel? FromProperty(IPropertySymbol property)
    {
        if (property.Type is not INamedTypeSymbol { TypeKind: TypeKind.Interface } type)
            return null;

        // Written in full, so the generated file needs no using directives and cannot bind a same-named type.
        var typeDisplay = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        // IRepository<,>, IReadOnlyRepository<,> or IWriteRepository<,>: the provider creates it.
        if (_roots.IsRoot(type))
        {
            var entity = type.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            var key    = type.TypeArguments[1].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            return new PropertyModel(property.Name, typeDisplay, $"GetRepository<{entity}, {key}>()", [], typeDisplay, entity);
        }

        // A custom repository interface: resolved from the container.
        if (_roots.FindIn(type) is { } root)
        {
            var entity = root.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            return new PropertyModel(property.Name, typeDisplay, $"ResolveRepository<{typeDisplay}>()", [], typeDisplay, entity);
        }

        return null;
    }
}
