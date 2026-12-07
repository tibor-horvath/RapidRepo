using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace RapidRepo.SourceGenerators;

[Generator]
public sealed class UnitOfWorkGenerator : IIncrementalGenerator
{
    private const string AttributeFqn = "RapidRepo.Attributes.GenerateUnitOfWorkAttribute";
    private const string DbContextFqn = "Microsoft.EntityFrameworkCore.DbContext";
    private const string BaseEntityFqn = "RapidRepo.Entities.BaseEntity`1";

    /// <summary>The tracking name of the step that builds each class's <see cref="GenerationResult"/>.</summary>
    internal const string ResultStepName = "UnitOfWorkResult";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // Only the type's metadata name leaves the attribute step. A symbol would pin the compilation it came from,
        // and be reused, stale, after edits to other files that the attribute step does not re-run for.
        var classNames = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                AttributeFqn,
                predicate: static (node, _) => node is ClassDeclarationSyntax or InterfaceDeclarationSyntax,
                transform: static (ctx, _) => ctx.TargetSymbol is INamedTypeSymbol type ? GetMetadataName(type) : null)
            .Where(static name => name is not null)
            .Select(static (name, _) => name!);

        // The discovery reads the whole compilation (DbSets, custom repository interfaces in any file), so it runs on
        // every compilation change. Its result is value-equal, so the output step below runs only when it differs.
        var results = classNames
            .Combine(context.CompilationProvider)
            .Select(static (pair, cancellationToken) => BuildResult(pair.Left, pair.Right, cancellationToken))
            .WithTrackingName(ResultStepName);

        context.RegisterSourceOutput(results, static (ctx, result) => AddOutput(ctx, result));
    }

    private static void AddOutput(SourceProductionContext context, GenerationResult result)
    {
        foreach (var diagnostic in result.Diagnostics)
            context.ReportDiagnostic(diagnostic.ToDiagnostic());

        foreach (var file in result.Files)
            context.AddSource(file.HintName, file.Source);
    }

    private static GenerationResult BuildResult(string metadataName, Compilation compilation, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var classSymbol = compilation.Assembly.GetTypeByMetadataName(metadataName);
        if (classSymbol is null)
            return GenerationResult.Empty;

        var diagnostics = new List<DiagnosticInfo>();
        var files = classSymbol.TypeKind == TypeKind.Interface
            ? BuildInterfaceFiles(diagnostics, classSymbol, compilation)
            : BuildFiles(diagnostics, classSymbol, compilation);

        return new GenerationResult(
            new EquatableArray<GeneratedFile>(files.ToImmutableArray()),
            new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutableArray()));
    }

    private static string GetMetadataName(INamedTypeSymbol type)
    {
        var name = type.MetadataName;
        for (var containing = type.ContainingType; containing is not null; containing = containing.ContainingType)
            name = $"{containing.MetadataName}+{name}";

        return type.ContainingNamespace is { IsGlobalNamespace: false } ns ? $"{ns.ToDisplayString()}.{name}" : name;
    }

    /// <summary>
    /// Builds the generated files for <paramref name="classSymbol"/>, adding any problem found to
    /// <paramref name="diagnostics"/>. Returns no files when a problem stops generation.
    /// </summary>
    private static List<GeneratedFile> BuildFiles(
        List<DiagnosticInfo> diagnostics,
        INamedTypeSymbol classSymbol,
        Compilation compilation)
    {
        var files = new List<GeneratedFile>();

        if (!TryDiscover(diagnostics, classSymbol, compilation, out var attr, out var notPartialContainer, out var ownProperties))
            return files;

        // The repository properties of the attributed interfaces the class implements. Only reachable through an
        // attributed interface, so a class that implements none generates exactly what it did before.
        var (properties, explicitImplementations) =
            MergeContractProperties(diagnostics, classSymbol, compilation, ownProperties);

        if (properties.Count == 0 && explicitImplementations.Count == 0) return files;

        // Reported only when there is something to emit: with no properties nothing is generated, as before.
        if (notPartialContainer is not null)
        {
            ReportContainingTypeNotPartial(diagnostics, notPartialContainer, classSymbol);
            return files;
        }

        var interfaceName = attr.NamedArguments
            .FirstOrDefault(n => n.Key == "RepositoriesInterfaceName").Value.Value as string
            ?? $"I{classSymbol.Name}Repositories";

        // Emit
        var ns = GetNamespace(classSymbol);

        // The class's own interface carries only what its own sources produce, as before.
        if (ownProperties.Count > 0)
        {
            files.Add(new GeneratedFile(
                BuildHintName(ns, interfaceName),
                SourceEmitter.EmitInterface(ns, interfaceName, ownProperties)));
        }

        var typeDeclarations = BuildTypeDeclarations(
            classSymbol, $"{GetClassAccessibility(classSymbol)}partial class");

        files.Add(new GeneratedFile(
            BuildHintName(ns, $"{BuildHintStem(classSymbol)}.Repositories"),
            SourceEmitter.EmitPartialClass(ns, typeDeclarations, properties, explicitImplementations)));

        return files;
    }

    /// <summary>
    /// Builds the partial part of an attributed interface, which declares its repository properties, adding any
    /// problem found to <paramref name="diagnostics"/>.
    /// </summary>
    private static List<GeneratedFile> BuildInterfaceFiles(
        List<DiagnosticInfo> diagnostics,
        INamedTypeSymbol interfaceSymbol,
        Compilation compilation)
    {
        var files = new List<GeneratedFile>();

        if (!TryDiscover(diagnostics, interfaceSymbol, compilation, out _, out var notPartialContainer, out var discovered))
            return files;

        var properties = ExcludeDeclared(diagnostics, interfaceSymbol, discovered);
        if (properties.Count == 0) return files;

        if (notPartialContainer is not null)
        {
            ReportContainingTypeNotPartial(diagnostics, notPartialContainer, interfaceSymbol);
            return files;
        }

        var ns = GetNamespace(interfaceSymbol);

        // Other parts of a partial type may leave the access modifier out, so the interface keeps whatever it declares.
        var typeDeclarations = BuildTypeDeclarations(interfaceSymbol, "partial interface");

        files.Add(new GeneratedFile(
            BuildHintName(ns, $"{BuildHintStem(interfaceSymbol)}.Repositories"),
            SourceEmitter.EmitPartialInterface(ns, typeDeclarations, properties)));

        return files;
    }

    /// <summary>
    /// Checks the attributed <paramref name="type"/> and discovers the repository properties its own attribute
    /// describes. Returns <see langword="false"/> when a problem stops generation.
    /// </summary>
    private static bool TryDiscover(
        List<DiagnosticInfo> diagnostics,
        INamedTypeSymbol type,
        Compilation compilation,
        out AttributeData attr,
        out INamedTypeSymbol? notPartialContainer,
        out IReadOnlyList<PropertyModel> properties)
    {
        attr = null!;
        notPartialContainer = null;
        properties = [];

        // RRUOW003: the type must be partial
        if (!IsPartial(type))
        {
            diagnostics.Add(DiagnosticInfo.Create(
                Diagnostics.NotPartial,
                type.Locations.FirstOrDefault(),
                type.Name));
            return false;
        }

        // RRUOW006: every containing type must be partial, so the generated part can be nested inside it
        notPartialContainer = GetContainingTypes(type).FirstOrDefault(t => !IsPartial(t));

        var found = GetGenerateAttribute(type);
        if (found is null) return false;
        attr = found;

        // Parse sources — RRUOW004 if any type is neither a DbContext nor an entity
        var sources = ParseSources(attr, compilation, diagnostics, type);
        if (sources is null) return false;

        // RRUOW007: an interface lives where the DbContext cannot be seen, so it takes entity sources only
        if (type.TypeKind == TypeKind.Interface && sources.FirstOrDefault(s => !s.IsEntity) is { } dbContext)
        {
            diagnostics.Add(DiagnosticInfo.Create(
                Diagnostics.DbContextSourceOnInterface,
                type.Locations.FirstOrDefault(),
                dbContext.Type.Name,
                type.Name));
            return false;
        }

        var includeNamespaces = ParseStringArray(attr, "IncludeNamespaces");
        var excludeNamespaces = ParseStringArray(attr, "ExcludeNamespaces");

        properties = PropertyDiscoverer.Discover(
            compilation, diagnostics, type, sources, includeNamespaces, excludeNamespaces);
        return true;
    }

    /// <summary>
    /// Adds the repository properties of every attributed interface <paramref name="classSymbol"/> implements to its
    /// own. A property the class or a base class already declares is left to it. When a name is already taken by a
    /// property of another type, the first one stays: for the same entity, such as the class's
    /// <c>IRepository&lt;FuelEntry, long&gt;</c> and the interface's custom <c>IFuelEntryRepository</c>, the interface's
    /// member is implemented explicitly; for different entities it is RRUOW002.
    /// </summary>
    private static (IReadOnlyList<PropertyModel> Properties, IReadOnlyList<ExplicitImplementation> Explicit) MergeContractProperties(
        List<DiagnosticInfo> diagnostics,
        INamedTypeSymbol classSymbol,
        Compilation compilation,
        IReadOnlyList<PropertyModel> ownProperties)
    {
        var contract = RepositoryContract.For(compilation);
        var merged = ownProperties.ToDictionary(p => p.Name, StringComparer.Ordinal);
        var explicitImplementations = new List<ExplicitImplementation>();
        var added = false;

        foreach (var iface in classSymbol.AllInterfaces)
        {
            if (GetGenerateAttribute(iface.OriginalDefinition) is null) continue;

            foreach (var property in GetContractProperties(iface, compilation, contract))
            {
                if (DeclaresMember(classSymbol, property.Name)) continue;

                if (merged.TryGetValue(property.Name, out var existing))
                {
                    if (string.Equals(existing.TypeKey, property.TypeKey, StringComparison.Ordinal))
                        continue;

                    if (string.Equals(existing.EntityKey, property.EntityKey, StringComparison.Ordinal))
                    {
                        explicitImplementations.Add(new ExplicitImplementation(
                            iface.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat), property));
                    }
                    else
                    {
                        diagnostics.Add(DiagnosticInfo.Create(
                            Diagnostics.DuplicatePropertyName,
                            classSymbol.Locations.FirstOrDefault(),
                            property.Name,
                            existing.TypeDisplay,
                            property.TypeDisplay));
                    }

                    continue;
                }

                merged[property.Name] = property;
                added = true;
            }
        }

        // Without an attributed interface, the class gets exactly the list its own sources produced, as before.
        var properties = added ? PropertyDiscoverer.Sort(merged.Values) : ownProperties;
        var sortedExplicit = explicitImplementations
            .OrderBy(e => e.Property.Name, StringComparer.Ordinal)
            .ThenBy(e => e.Interface, StringComparer.Ordinal)
            .ToList();

        return (properties, sortedExplicit);
    }

    /// <summary>
    /// The repository properties of an attributed interface. One compiled into a referenced assembly already holds
    /// its generated properties. One in this compilation does not, because a generator sees the compilation without
    /// its own output, so its attribute is discovered again here; the interface's own generation reports any problem.
    /// </summary>
    private static IEnumerable<PropertyModel> GetContractProperties(
        INamedTypeSymbol iface,
        Compilation compilation,
        RepositoryContract contract)
    {
        var declared = contract.DeclaredProperties(iface);

        var definition = iface.OriginalDefinition;
        if (!SymbolEqualityComparer.Default.Equals(definition.ContainingAssembly, compilation.Assembly))
            return declared;

        var ignored = new List<DiagnosticInfo>();
        return TryDiscover(ignored, definition, compilation, out _, out _, out var discovered)
            ? ExcludeDeclared(ignored, definition, discovered).Concat(declared)
            : declared;
    }

    /// <summary>
    /// The discovered properties an attributed interface gets generated: those it does not declare itself. A
    /// declared property of the same type stays as written; a member of that name of any other kind or type is
    /// RRUOW002. Either way the generated part leaves the name alone, so it never declares a member twice.
    /// </summary>
    private static IReadOnlyList<PropertyModel> ExcludeDeclared(
        List<DiagnosticInfo> diagnostics,
        INamedTypeSymbol iface,
        IReadOnlyList<PropertyModel> discovered)
    {
        var result = new List<PropertyModel>(discovered.Count);

        foreach (var property in discovered)
        {
            if (iface.GetMembers(property.Name).FirstOrDefault() is not { } declared)
            {
                result.Add(property);
                continue;
            }

            var declaredType = (declared as IPropertySymbol)?.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            if (string.Equals(declaredType, property.TypeKey, StringComparison.Ordinal))
                continue;

            diagnostics.Add(DiagnosticInfo.Create(
                Diagnostics.DuplicatePropertyName,
                iface.Locations.FirstOrDefault(),
                property.Name,
                declaredType ?? declared.ToDisplayString(),
                property.TypeDisplay));
        }

        return result;
    }

    /// <summary>Whether the class or one of its base classes declares a member named <paramref name="name"/>.</summary>
    private static bool DeclaresMember(INamedTypeSymbol classSymbol, string name)
    {
        for (var type = classSymbol; type is not null; type = type.BaseType)
        {
            if (!type.GetMembers(name).IsEmpty)
                return true;
        }

        return false;
    }

    private static AttributeData? GetGenerateAttribute(INamedTypeSymbol type) =>
        type.GetAttributes().FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == AttributeFqn);

    private static void ReportContainingTypeNotPartial(
        List<DiagnosticInfo> diagnostics,
        INamedTypeSymbol container,
        INamedTypeSymbol type) =>
        diagnostics.Add(DiagnosticInfo.Create(
            Diagnostics.ContainingTypeNotPartial,
            container.Locations.FirstOrDefault(),
            container.Name,
            type.Name));

    private static string? GetNamespace(INamedTypeSymbol type) =>
        type.ContainingNamespace.IsGlobalNamespace ? null : type.ContainingNamespace.ToDisplayString();

    /// <summary>
    /// The hint name stem of a type's generated part. A top-level, non-generic type keeps its historical stem, its
    /// name; nesting and arity are added only when present, so two nested or generic types of the same name don't
    /// collide.
    /// </summary>
    private static string BuildHintStem(INamedTypeSymbol type) =>
        string.Join(".", GetContainingTypes(type).Append(type).Select(t => t.MetadataName));

    /// <summary>
    /// A type's name with its type parameters, for example <c>AppUnitOfWork&lt;TUserKey&gt;</c>, and their variance,
    /// which every part of a partial interface must repeat: <c>IAppUnitOfWork&lt;out TUserKey&gt;</c>.
    /// </summary>
    private static readonly SymbolDisplayFormat TypeNameFormat = new(
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameOnly,
        genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters | SymbolDisplayGenericsOptions.IncludeVariance);

    /// <summary>
    /// The declaration lines of a generated part, from the outermost containing type down to
    /// <paramref name="type"/>, which is declared as <paramref name="keywords"/> followed by its name.
    /// </summary>
    private static List<string> BuildTypeDeclarations(INamedTypeSymbol type, string keywords) =>
        GetContainingTypes(type)
            .Select(t => $"partial {GetTypeKeyword(t)} {t.ToDisplayString(TypeNameFormat)}")
            .Append($"{keywords} {type.ToDisplayString(TypeNameFormat)}")
            .ToList();

    /// <summary>The declarations of <paramref name="type"/> in source, one per part.</summary>
    private static IEnumerable<TypeDeclarationSyntax> GetDeclarations(INamedTypeSymbol type) =>
        type.DeclaringSyntaxReferences.Select(r => r.GetSyntax()).OfType<TypeDeclarationSyntax>();

    private static bool IsPartial(INamedTypeSymbol type) =>
        GetDeclarations(type).Any(t => t.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword)));

    /// <summary>The containing types of <paramref name="type"/>, outermost first.</summary>
    private static List<INamedTypeSymbol> GetContainingTypes(INamedTypeSymbol type)
    {
        var result = new List<INamedTypeSymbol>();
        for (var containing = type.ContainingType; containing is not null; containing = containing.ContainingType)
            result.Insert(0, containing);
        return result;
    }

    private static string GetTypeKeyword(INamedTypeSymbol type) =>
        GetDeclarations(type).FirstOrDefault() switch
        {
            RecordDeclarationSyntax { ClassOrStructKeyword.RawKind: (int)SyntaxKind.StructKeyword } => "record struct",
            RecordDeclarationSyntax => "record",
            { } declaration => declaration.Keyword.Text,
            null => "class",
        };

    /// <summary>
    /// The access modifiers for the generated part, followed by a space, or empty. The generated part repeats the
    /// accessibility the class declares itself, so an <c>internal</c> class compiles and a <c>public</c> one generates
    /// what it always did. A top-level class that declares none was made <c>public</c> by the generated part, and
    /// still is; a nested one keeps its default.
    /// </summary>
    private static string GetClassAccessibility(INamedTypeSymbol classSymbol)
    {
        foreach (var declaration in GetDeclarations(classSymbol))
        {
            var modifiers = declaration.Modifiers
                .Where(m => m.Kind() is SyntaxKind.PublicKeyword or SyntaxKind.InternalKeyword
                    or SyntaxKind.PrivateKeyword or SyntaxKind.ProtectedKeyword)
                .Select(m => m.Text)
                .ToList();

            if (modifiers.Count > 0)
                return string.Join(" ", modifiers) + " ";
        }

        return classSymbol.ContainingType is null ? "public " : string.Empty;
    }

    private static string BuildHintName(string? namespaceName, string baseName)
    {
        var stem = namespaceName is null ? baseName : $"{namespaceName}.{baseName}";
        return $"{SanitizeMetadataName(stem)}.g.cs";
    }

    private static string SanitizeMetadataName(string name)
    {
        var chars = name.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            if (chars[i] is ':' or '\\' or '/' or '*' or '?' or '"' or '<' or '>' or '|')
                chars[i] = '_';
        }

        return new string(chars);
    }

    /// <summary>
    /// Classifies each type passed to the attribute as a DbContext or an entity. DbContext is matched by metadata
    /// name, so the generator needs no EF Core reference and works for consumers that do not use EF Core.
    /// </summary>
    private static List<UnitOfWorkSource>? ParseSources(
        AttributeData attr,
        Compilation compilation,
        List<DiagnosticInfo> diagnostics,
        INamedTypeSymbol classSymbol)
    {
        var dbContextBase = compilation.GetTypeByMetadataName(DbContextFqn);
        var baseEntityDef = compilation.GetTypeByMetadataName(BaseEntityFqn);

        if (attr.ConstructorArguments.Length == 0 || attr.ConstructorArguments[0].Values.IsEmpty)
            return new List<UnitOfWorkSource>();

        var result = new List<UnitOfWorkSource>();

        foreach (var arg in attr.ConstructorArguments[0].Values)
        {
            if (arg.Value is not INamedTypeSymbol typeSymbol) continue;

            if (dbContextBase is not null && InheritsFrom(typeSymbol, dbContextBase))
            {
                result.Add(UnitOfWorkSource.DbContext(typeSymbol));
                continue;
            }

            if (baseEntityDef is not null
                && !typeSymbol.IsUnboundGenericType
                && PropertyDiscoverer.FindBaseEntityKeyType(typeSymbol, baseEntityDef) is { } keyType)
            {
                result.Add(UnitOfWorkSource.Entity(typeSymbol, keyType));
                continue;
            }

            diagnostics.Add(DiagnosticInfo.Create(
                Diagnostics.InvalidSource,
                classSymbol.Locations.FirstOrDefault(),
                typeSymbol.Name));
            return null;
        }

        return result;
    }

    private static ImmutableArray<string> ParseStringArray(AttributeData attr, string argName)
    {
        var namedArg = default(KeyValuePair<string, TypedConstant>);
        foreach (var n in attr.NamedArguments)
        {
            if (n.Key == argName) { namedArg = n; break; }
        }

        if (namedArg.Key is null) return ImmutableArray<string>.Empty;

        var builder = ImmutableArray.CreateBuilder<string>();
        foreach (var v in namedArg.Value.Values)
        {
            if (v.Value is string s) builder.Add(s);
        }
        return builder.ToImmutable();
    }

    private static bool InheritsFrom(INamedTypeSymbol type, INamedTypeSymbol baseType)
    {
        var current = type.BaseType;
        while (current is not null)
        {
            if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, baseType.OriginalDefinition))
                return true;
            current = current.BaseType;
        }
        return false;
    }
}
