using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RapidRepo.SourceGenerators;

internal static class PropertyDiscoverer
{
    private const string BaseEntityFqn        = "RapidRepo.Entities.BaseEntity`1";
    private const string DbSetFqn             = "Microsoft.EntityFrameworkCore.DbSet`1";
    private const string DbContextFqn         = "Microsoft.EntityFrameworkCore.DbContext";
    private const string UoWPropertyAttrFqn   = "RapidRepo.Attributes.UnitOfWorkPropertyAttribute";

    private static readonly SymbolDisplayFormat RepositoryTypeArgumentFormat = new(
        globalNamespaceStyle: SymbolDisplayGlobalNamespaceStyle.Omitted,
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypes,
        genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
        miscellaneousOptions: SymbolDisplayMiscellaneousOptions.UseSpecialTypes);

    internal static IReadOnlyList<PropertyModel> Discover(
        Compilation compilation,
        List<DiagnosticInfo> diagnostics,
        INamedTypeSymbol classSymbol,
        IReadOnlyList<UnitOfWorkSource> sources,
        ImmutableArray<string> includeNamespaces,
        ImmutableArray<string> excludeNamespaces)
    {
        var roots             = RepositoryRoots.For(compilation);
        var iRepositoryDef    = roots.Repository;
        var baseEntityDef     = compilation.GetTypeByMetadataName(BaseEntityFqn);
        var dbSetDef          = compilation.GetTypeByMetadataName(DbSetFqn);

        // entity type symbol → PropertyModel (DbSet-backed, may be replaced by custom repo)
        var byEntity = new Dictionary<ITypeSymbol, PropertyModel>(SymbolEqualityComparer.Default);
        // property name → entity (for RRUOW002 detection)
        var nameToEntity = new Dictionary<string, ITypeSymbol>(StringComparer.Ordinal);

        // ── 1. Generic repository properties: DbSet-backed and entity sources ─
        if (baseEntityDef is not null && iRepositoryDef is not null)
        {
            foreach (var source in sources)
            {
                if (source.IsEntity)
                {
                    AddGenericRepository(Pluralizer.PluralizeNoun(source.Type.Name), source.Type, source.EntityKeyType!);
                    continue;
                }

                if (dbSetDef is null) continue;

                foreach (var member in GetAllMembers(source.Type))
                {
                    if (member is not IPropertySymbol prop) continue;
                    if (prop.IsStatic || prop.DeclaredAccessibility != Accessibility.Public) continue;
                    if (prop.Type is not INamedTypeSymbol propType) continue;
                    if (!SymbolEqualityComparer.Default.Equals(propType.OriginalDefinition, dbSetDef)) continue;

                    var entityType = propType.TypeArguments[0] as INamedTypeSymbol;
                    if (entityType is null) continue;

                    // RRUOW001: entity must inherit BaseEntity<TKey>
                    var keyType = FindBaseEntityKeyType(entityType, baseEntityDef);
                    if (keyType is null)
                    {
                        diagnostics.Add(DiagnosticInfo.Create(
                            Diagnostics.EntityNotBaseEntity,
                            classSymbol.Locations.FirstOrDefault(),
                            entityType.Name));
                        continue;
                    }

                    AddGenericRepository(prop.Name, entityType, keyType);
                }
            }
        }

        // Adds an IRepository<TEntity, TKey> property backed by GetRepository<TEntity, TKey>(). The first source to
        // supply an entity wins; a different entity under an existing property name is RRUOW002.
        void AddGenericRepository(string propertyName, INamedTypeSymbol entityType, ITypeSymbol keyType)
        {
            var entityTypeDisplay = entityType.ToDisplayString(RepositoryTypeArgumentFormat);
            var keyTypeDisplay    = keyType.ToDisplayString(RepositoryTypeArgumentFormat);

            var entityNs   = UsingNamespace(entityType.ContainingNamespace);
            var keyNs      = UsingNamespace(keyType.ContainingNamespace);
            var namespaces = new List<string> { "RapidRepo.Repositories.Interfaces" };
            if (entityNs is not null) namespaces.Add(entityNs);

            // A key printed as a C# keyword (int, long, string) needs no using; anything printed by name does, also
            // System types such as Guid, or the generated code only compiles with implicit usings.
            if (keyNs is not null && SyntaxFacts.GetKeywordKind(keyTypeDisplay) == SyntaxKind.None)
                namespaces.Add(keyNs);
            var typeDisplay       = $"IRepository<{entityTypeDisplay}, {keyTypeDisplay}>";
            var impl              = $"GetRepository<{entityTypeDisplay}, {keyTypeDisplay}>()";

            var typeKey = iRepositoryDef!.Construct(entityType, keyType).ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

            var model = new PropertyModel(
                propertyName, typeDisplay, impl, namespaces, typeKey,
                entityType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));

            if (byEntity.ContainsKey(entityType))
                return;

            if (nameToEntity.TryGetValue(propertyName, out var existingEntity)
                && !SymbolEqualityComparer.Default.Equals(existingEntity, entityType))
            {
                diagnostics.Add(DiagnosticInfo.Create(
                    Diagnostics.DuplicatePropertyName,
                    classSymbol.Locations.FirstOrDefault(),
                    propertyName,
                    byEntity[existingEntity].TypeDisplay,
                    typeDisplay));
                return;
            }

            byEntity[entityType]        = model;
            nameToEntity[propertyName]  = entityType;
        }

        // ── 2. Custom repository interfaces (consumer assembly only) ──────────
        if (!roots.IsEmpty)
        {
            var uowPropAttrDef = compilation.GetTypeByMetadataName(UoWPropertyAttrFqn);

            // entity type symbol → the custom repository interface chosen for it so far (for RRUOW005 detection)
            var customByEntity = new Dictionary<ITypeSymbol, INamedTypeSymbol>(SymbolEqualityComparer.Default);

            foreach (var type in compilation.Assembly.GlobalNamespace.GetAllTypes())
            {
                if (!type.IsType || type.TypeKind != TypeKind.Interface) continue;
                if (type.IsGenericType) continue;

                var ns = UsingNamespace(type.ContainingNamespace) ?? string.Empty;
                if (!PassesNamespaceFilters(ns, includeNamespaces, excludeNamespaces)) continue;

                // Find the entity type via the first implemented repo interface
                if (roots.FindIn(type) is not { } root) continue;

                var entityType = root.TypeArguments[0];

                // Derive property name
                string propertyName;
                var uowPropAttr = uowPropAttrDef is not null
                    ? type.GetAttributes().FirstOrDefault(a =>
                        SymbolEqualityComparer.Default.Equals(a.AttributeClass?.OriginalDefinition, uowPropAttrDef))
                    : null;

                if (uowPropAttr?.ConstructorArguments.Length > 0
                    && uowPropAttr.ConstructorArguments[0].Value is string overrideName
                    && !string.IsNullOrWhiteSpace(overrideName))
                {
                    propertyName = overrideName;
                }
                else
                {
                    propertyName = Pluralizer.Pluralize(type.Name);
                }

                // RRUOW002: duplicate property name from a different entity
                if (nameToEntity.TryGetValue(propertyName, out var existingEntity)
                    && !SymbolEqualityComparer.Default.Equals(existingEntity, entityType)
                    && !byEntity.ContainsKey(entityType))
                {
                    diagnostics.Add(DiagnosticInfo.Create(
                        Diagnostics.DuplicatePropertyName,
                        classSymbol.Locations.FirstOrDefault(),
                        propertyName,
                        byEntity[existingEntity].TypeDisplay,
                        type.Name));
                    continue;
                }

                // The using stays so that nothing else in the generated files resolves differently than before; the
                // custom repository itself is named in full, so two interfaces of the same name in different
                // namespaces, or a nested interface, still bind.
                var ifaceNs     = UsingNamespace(type.ContainingNamespace);
                var namespaces  = ifaceNs is null ? new List<string>() : new List<string> { ifaceNs };
                var typeDisplay = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

                var model = new PropertyModel(
                    propertyName, typeDisplay, $"ResolveRepository<{typeDisplay}>()", namespaces, typeDisplay,
                    entityType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));

                // RRUOW005: a second custom repository for the same entity. The later one keeps winning, as it did
                // before the diagnostic existed; the diagnostic only makes the choice visible.
                if (customByEntity.TryGetValue(entityType, out var previousCustom))
                {
                    diagnostics.Add(DiagnosticInfo.Create(
                        Diagnostics.DuplicateCustomRepository,
                        classSymbol.Locations.FirstOrDefault(),
                        entityType.Name,
                        previousCustom.Name,
                        type.Name));
                }

                customByEntity[entityType] = type;

                // Custom repo replaces DbSet-backed entry for the same entity
                if (byEntity.TryGetValue(entityType, out var existing))
                    nameToEntity.Remove(existing.Name);

                byEntity[entityType]         = model;
                nameToEntity[propertyName]   = entityType;
            }
        }

        return Sort(byEntity.Values);
    }

    /// <summary>
    /// The order generated properties are written in. Every generated file sorts with it, so adding properties from
    /// another source never reorders the existing ones.
    /// </summary>
    internal static IReadOnlyList<PropertyModel> Sort(IEnumerable<PropertyModel> properties) =>
        properties.OrderBy(p => p.Name).ToList();

    // The namespace a using directive needs for a type, or null for the global namespace, which needs none
    // (and whose display string, "<global namespace>", is not valid C#).
    private static string? UsingNamespace(INamespaceSymbol? ns) =>
        ns is null || ns.IsGlobalNamespace ? null : ns.ToDisplayString();

    internal static ITypeSymbol? FindBaseEntityKeyType(INamedTypeSymbol entity, INamedTypeSymbol baseEntityDef)
    {
        var current = entity.BaseType;
        while (current is not null)
        {
            if (current.IsGenericType
                && SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, baseEntityDef))
            {
                return current.TypeArguments[0];
            }
            current = current.BaseType;
        }
        return null;
    }

    private static IEnumerable<ISymbol> GetAllMembers(INamedTypeSymbol type)
    {
        var current = (INamedTypeSymbol?)type;
        while (current is not null)
        {
            foreach (var m in current.GetMembers())
                yield return m;
            current = current.BaseType;
        }
    }

    private static bool PassesNamespaceFilters(
        string ns,
        ImmutableArray<string> includes,
        ImmutableArray<string> excludes)
    {
        foreach (var ex in excludes)
            if (MatchesNamespacePrefix(ns, ex)) return false;

        if (includes.IsEmpty) return true;

        foreach (var inc in includes)
            if (MatchesNamespacePrefix(ns, inc)) return true;

        return false;
    }

    private static bool MatchesNamespacePrefix(string ns, string prefix) =>
        string.Equals(ns, prefix, StringComparison.Ordinal)
        || ns.StartsWith(prefix + ".", StringComparison.Ordinal);
}

internal static class NamespaceExtensions
{
    internal static IEnumerable<INamedTypeSymbol> GetAllTypes(this INamespaceSymbol ns)
    {
        foreach (var type in ns.GetTypeMembers())
            yield return type;

        foreach (var childNs in ns.GetNamespaceMembers())
            foreach (var type in childNs.GetAllTypes())
                yield return type;
    }
}
