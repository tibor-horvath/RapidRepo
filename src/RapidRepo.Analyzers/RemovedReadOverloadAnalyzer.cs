using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;

namespace RapidRepo.Analyzers;

/// <summary>
/// Reports RRMIG002 on repository reads that no longer compile in RapidRepo 10.0 because they call a removed 9.x
/// overload: one with an <c>orderBy</c>, a <c>selector</c> with a <c>condition</c>, or
/// <c>EfReadOnlyRepository.BuildQuery(condition, orderBy, options)</c>.
/// </summary>
/// <remarks>
/// The compiler reports such a call with a generic overload error, such as CS1739 or CS1503. This diagnostic says why
/// it broke, and carries what each argument meant, so the RRMIG002 code fix can rewrite it as a specification. A call
/// that matches no removed overload, or more than one, isn't reported.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RemovedReadOverloadAnalyzer : DiagnosticAnalyzer
{
    /// <summary>The diagnostic ID, the same as the 9.x warning on these calls.</summary>
    public const string DiagnosticId = "RRMIG002";

    private const string HelpLink =
        "https://github.com/tibor-horvath/RapidRepo/blob/master/docs/migration/9.x-to-10.0.md";

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Repository read overload was removed",
        messageFormat: "'{0}' with {1} was removed in RapidRepo 10.0. Pass a Specification<{2}> instead.",
        category: MigrationRules.Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description:
            "RapidRepo 10.0 removed the read overloads that take an orderBy, or a selector together with a condition, " +
            "and BuildQuery(condition, orderBy, options). Express the order and the projection with a specification. " +
            "The code fix rewrites the call.",
        helpLinkUri: HelpLink);

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(Rule);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(start =>
        {
            if (KnownTypes.From(start.Compilation) is not { } types)
                return;

            start.RegisterSyntaxNodeAction(node => Analyze(node, types), SyntaxKind.InvocationExpression);
        });
    }

    private static void Analyze(SyntaxNodeAnalysisContext context, KnownTypes types)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;

        if (RemovedReadOverloads.Match(invocation, context.SemanticModel, types) is not { } match)
            return;

        context.ReportDiagnostic(Diagnostic.Create(
            Rule,
            NameLocation(invocation),
            RemovedReadOverloads.ToProperties(match),
            match.MethodName,
            match.Reason,
            match.Entity.ToMinimalDisplayString(context.SemanticModel, invocation.SpanStart)));
    }

    /// <summary>Points at the method name rather than the whole call, which may span many lines.</summary>
    private static Location NameLocation(InvocationExpressionSyntax invocation) =>
        invocation.Expression switch
        {
            MemberAccessExpressionSyntax access => access.Name.GetLocation(),
            MemberBindingExpressionSyntax binding => binding.Name.GetLocation(),
            _ => invocation.Expression.GetLocation(),
        };
}
