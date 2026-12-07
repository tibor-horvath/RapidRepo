using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;

namespace RapidRepo.Analyzers;

/// <summary>
/// Reports RRMIG004, as a suggestion, on <c>new EfReadOptions&lt;TEntity&gt; { … }</c> that sets no EF Core specific
/// member and is passed where a <c>ReadOptions</c> is expected: <c>new ReadOptions&lt;TEntity&gt; { … }</c> reads the
/// same without an EF Core reference.
/// </summary>
/// <remarks>
/// Only a creation that is converted straight to <c>ReadOptions</c> or <c>ReadOptions&lt;TEntity&gt;</c> is reported,
/// such as a repository read's <c>options</c> argument. One stored in a variable or field of type
/// <c>EfReadOptions&lt;TEntity&gt;</c>, or passed to <c>Query(EfReadOptions&lt;TEntity&gt;)</c>, is not, since changing
/// its type would change code elsewhere. An <c>Include</c> is left to RRMIG003, whose fix also changes the type once
/// nothing EF Core specific is left.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NeutralReadOptionsAnalyzer : DiagnosticAnalyzer
{
    /// <summary>The diagnostic ID.</summary>
    public const string DiagnosticId = "RRMIG004";

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Use provider-neutral ReadOptions",
        messageFormat: "These EfReadOptions<{0}> set nothing EF Core specific. ReadOptions<{0}> reads the same with any provider.",
        category: MigrationRules.Category,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description:
            "IncludeDeleted, Track and Includes are provider-neutral members of ReadOptions<TEntity>, so options that " +
            "set only those need no EF Core reference. EfReadOptions<TEntity> keeps working. The code fix changes the type.",
        helpLinkUri: MigrationRules.IncludesAndTrackingHelpLink);

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(Rule);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(start =>
        {
            if (ReadOptionsTypes.From(start.Compilation) is not { } types)
                return;

            start.RegisterSyntaxNodeAction(node => Analyze(node, types), SyntaxKind.ObjectCreationExpression);
        });
    }

    private static void Analyze(SyntaxNodeAnalysisContext context, ReadOptionsTypes types)
    {
        var creation = (ObjectCreationExpressionSyntax)context.Node;

        if (NeutralReadOptions.Match(creation, context.SemanticModel, types, allowInclude: false, context.CancellationToken) is not { } entity)
            return;

        context.ReportDiagnostic(Diagnostic.Create(
            Rule,
            creation.Type.GetLocation(),
            entity.ToMinimalDisplayString(context.SemanticModel, creation.SpanStart)));
    }
}

/// <summary>
/// Recognises <c>new EfReadOptions&lt;TEntity&gt; { … }</c> that could be <c>new ReadOptions&lt;TEntity&gt; { … }</c>.
/// </summary>
internal static class NeutralReadOptions
{
    // The members EfReadOptions<TEntity> shares with ReadOptions<TEntity>; any other is EF Core specific.
    private static readonly ImmutableHashSet<string> NeutralMembers =
        ImmutableHashSet.Create(StringComparer.Ordinal, "IncludeDeleted", "Track", "Includes");

    /// <summary>
    /// The entity type when <paramref name="creation"/> creates <c>EfReadOptions&lt;TEntity&gt;</c> without
    /// constructor arguments, sets only provider-neutral members (and <c>Include</c> when
    /// <paramref name="allowInclude"/>, for a fix that rewrites it), and is converted straight to <c>ReadOptions</c> or
    /// <c>ReadOptions&lt;TEntity&gt;</c>; otherwise <see langword="null"/>.
    /// </summary>
    public static ITypeSymbol? Match(
        ObjectCreationExpressionSyntax creation,
        SemanticModel model,
        ReadOptionsTypes types,
        bool allowInclude,
        CancellationToken cancellationToken)
    {
        if (creation.ArgumentList is { Arguments.Count: > 0 })
            return null;

        var typeInfo = model.GetTypeInfo(creation, cancellationToken);
        if (typeInfo.Type is not INamedTypeSymbol type
            || !SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, types.EfReadOptions))
        {
            return null;
        }

        var entity = type.TypeArguments[0];

        var converted = typeInfo.ConvertedType as INamedTypeSymbol;
        var acceptsReadOptionsOfT =
            SymbolEqualityComparer.Default.Equals(converted, types.ReadOptions)
            || (SymbolEqualityComparer.Default.Equals(converted?.OriginalDefinition, types.ReadOptionsOfT)
                && SymbolEqualityComparer.Default.Equals(converted!.TypeArguments[0], entity));

        if (!acceptsReadOptionsOfT)
            return null;

        foreach (var expression in creation.Initializer?.Expressions ?? default)
        {
            if (expression is not AssignmentExpressionSyntax { Left: IdentifierNameSyntax { Identifier.ValueText: var name } })
                return null;

            if (!NeutralMembers.Contains(name) && !(allowInclude && name == "Include"))
                return null;
        }

        return entity;
    }
}
