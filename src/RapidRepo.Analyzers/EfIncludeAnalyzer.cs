using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;

namespace RapidRepo.Analyzers;

/// <summary>
/// Reports RRMIG003, as a suggestion, where <c>EfReadOptions&lt;TEntity&gt;.Include</c> is set: the provider-neutral
/// <c>ReadOptions&lt;TEntity&gt;.Includes</c> loads the same data without an EF Core reference.
/// </summary>
/// <remarks>
/// <c>Include</c> keeps working, so this is informational and never fails a build, warnings as errors included. The
/// RRMIG003 code fix rewrites an <c>Include</c> whose body is a plain <c>q.Include(…).ThenInclude(…)</c> chain;
/// anything else, such as a string path or a conditional, keeps the suggestion without a fix.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EfIncludeAnalyzer : DiagnosticAnalyzer
{
    /// <summary>The diagnostic ID.</summary>
    public const string DiagnosticId = "RRMIG003";

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Use provider-neutral Includes",
        messageFormat: "'EfReadOptions<{0}>.Include' needs EF Core. 'Includes' on ReadOptions<{0}> loads the same data with any provider.",
        category: MigrationRules.Category,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description:
            "ReadOptions<TEntity>.Includes describes related data with expression trees, so code that only reads " +
            "through the repository contract needs no EF Core reference. EfReadOptions<TEntity>.Include keeps " +
            "working. The code fix rewrites an Include that is a plain Include/ThenInclude chain.",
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

            start.RegisterSyntaxNodeAction(node => Analyze(node, types.EfReadOptions), SyntaxKind.SimpleAssignmentExpression);
        });
    }

    private static void Analyze(SyntaxNodeAnalysisContext context, INamedTypeSymbol efReadOptions)
    {
        var assignment = (AssignmentExpressionSyntax)context.Node;

        if (EfInclude.Match(assignment, context.SemanticModel, efReadOptions, context.CancellationToken) is not { } entity)
            return;

        context.ReportDiagnostic(Diagnostic.Create(
            Rule,
            assignment.Left.GetLocation(),
            entity.ToMinimalDisplayString(context.SemanticModel, assignment.SpanStart)));
    }
}

/// <summary>
/// Recognises an assignment to <c>EfReadOptions&lt;TEntity&gt;.Include</c>, and the shape of its value, for RRMIG003
/// and its code fix.
/// </summary>
internal static class EfInclude
{
    private const string PropertyName = "Include";

    private const string EfQueryableExtensionsMetadataName = "Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions";

    /// <summary>
    /// The entity type when <paramref name="assignment"/> sets <c>EfReadOptions&lt;TEntity&gt;.Include</c> in an
    /// object initializer; otherwise <see langword="null"/>.
    /// </summary>
    public static ITypeSymbol? Match(
        AssignmentExpressionSyntax assignment,
        SemanticModel model,
        INamedTypeSymbol efReadOptions,
        CancellationToken cancellationToken)
    {
        if (assignment.Left is not IdentifierNameSyntax { Identifier.ValueText: PropertyName })
            return null;

        if (model.GetSymbolInfo(assignment.Left, cancellationToken).Symbol is not IPropertySymbol property
            || !SymbolEqualityComparer.Default.Equals(property.ContainingType.OriginalDefinition, efReadOptions))
        {
            return null;
        }

        return property.ContainingType.TypeArguments[0];
    }

    /// <summary>
    /// The calls of <paramref name="value"/>, innermost first, when it is a lambda <c>q =&gt; q.Include(…)</c>
    /// followed by any <c>Include</c> and <c>ThenInclude</c> calls, each with one argument and no explicit type
    /// arguments, and each EF Core's own expression overload; otherwise <see langword="null"/>. A call of the same
    /// name that binds elsewhere, such as a consumer's extension or EF Core's string-path <c>Include</c>, may do
    /// something <c>Includes</c> does not, so it is not rewritten.
    /// </summary>
    public static IReadOnlyList<InvocationExpressionSyntax>? Chain(
        ExpressionSyntax value,
        SemanticModel model,
        CancellationToken cancellationToken)
    {
        var (parameter, body) = value switch
        {
            SimpleLambdaExpressionSyntax simple => (simple.Parameter.Identifier.ValueText, simple.ExpressionBody),
            ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters.Count: 1 } parenthesized =>
                (parenthesized.ParameterList.Parameters[0].Identifier.ValueText, parenthesized.ExpressionBody),
            _ => (null, null),
        };

        if (parameter is null || body is null)
            return null;

        var calls = new List<InvocationExpressionSyntax>();
        var current = body;

        while (current is InvocationExpressionSyntax
               {
                   Expression: MemberAccessExpressionSyntax { Name: IdentifierNameSyntax name } access,
                   ArgumentList.Arguments: { Count: 1 } arguments,
               } invocation
               && arguments[0] is { NameColon: null, RefKindKeyword.RawKind: 0 }
               && name.Identifier.ValueText is "Include" or "ThenInclude")
        {
            calls.Insert(0, invocation);
            current = access.Expression;
        }

        if (calls.Count == 0
            || current is not IdentifierNameSyntax root
            || root.Identifier.ValueText != parameter
            || ((MemberAccessExpressionSyntax)calls[0].Expression).Name.Identifier.ValueText != "Include"
            || !calls.All(call => IsEfNavigationCall(call, model, cancellationToken)))
        {
            return null;
        }

        return calls;
    }

    /// <summary>
    /// Whether <paramref name="call"/> binds to an <c>Include</c> or <c>ThenInclude</c> of EF Core's
    /// <c>EntityFrameworkQueryableExtensions</c> that takes a navigation expression.
    /// </summary>
    private static bool IsEfNavigationCall(InvocationExpressionSyntax call, SemanticModel model, CancellationToken cancellationToken) =>
        model.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol method
        && method.ContainingType?.ToDisplayString() == EfQueryableExtensionsMetadataName
        && method.Parameters.LastOrDefault()?.Type is INamedTypeSymbol { Name: "Expression", IsGenericType: true };
}
