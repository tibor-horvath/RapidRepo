using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using System.Collections.Immutable;

namespace RapidRepo.Analyzers;

/// <summary>
/// Reports RRMIG002 on calls to the <c>IReadOnlyRepository</c> read overloads that RapidRepo 10.0 removes: those
/// passing an <c>orderBy</c>, and those passing a <c>selector</c> together with a <c>condition</c>.
/// </summary>
/// <remarks>
/// <c>[Obsolete]</c> cannot do this: condition-only calls such as <c>GetAll(e =&gt; e.IsActive)</c> bind to the same
/// overloads and stay valid in 10.0, so only the arguments decide. An argument that is a <c>null</c> or
/// <c>default</c> literal counts as not passed.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SpecificationMigrationAnalyzer : DiagnosticAnalyzer
{
    /// <summary>The diagnostic ID, shared with the <c>[Obsolete]</c> members RapidRepo.EntityFrameworkCore marks.</summary>
    public const string DiagnosticId = "RRMIG002";

    private const string HelpLink =
        "https://github.com/tibor-horvath/RapidRepo/blob/master/docs/migration/9.x-to-10.0.md";

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Repository read overload is deprecated",
        messageFormat:
            "'{0}' with {1} is deprecated and will be removed in RapidRepo 10.0. Pass a Specification<{2}> instead.",
        category: "RapidRepo.Migration",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description:
            "RapidRepo 10.0 removes the read overloads that take an orderBy, or a selector together with a condition. " +
            "Express the order and the projection with a Specification<TEntity> instead. Condition-only calls stay valid.",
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
            var readOnlyRepository = start.Compilation.GetTypeByMetadataName(
                "RapidRepo.Repositories.Interfaces.IReadOnlyRepository`2");
            var sortOrder = start.Compilation.GetTypeByMetadataName("RapidRepo.Repositories.SortOrder`1");

            if (readOnlyRepository is null || sortOrder is null)
                return;

            start.RegisterOperationAction(
                operation => Analyze(operation, readOnlyRepository, sortOrder),
                OperationKind.Invocation);
        });
    }

    private static void Analyze(OperationAnalysisContext context, INamedTypeSymbol readOnlyRepository, INamedTypeSymbol sortOrder)
    {
        var invocation = (IInvocationOperation)context.Operation;
        var method = invocation.TargetMethod;

        // Cheap filters first: only methods with the parameters in question can be flagged.
        var hasOrderBy = false;
        var hasSelector = false;
        var hasCondition = false;
        foreach (var parameter in method.Parameters)
        {
            if (parameter.Name == "orderBy" &&
                SymbolEqualityComparer.Default.Equals(parameter.Type.OriginalDefinition, sortOrder))
                hasOrderBy = true;
            else if (parameter.Name == "selector")
                hasSelector = true;
            else if (parameter.Name == "condition")
                hasCondition = true;
        }

        if (!hasOrderBy && !(hasSelector && hasCondition))
            return;

        if (FindContractMember(method, readOnlyRepository) is not { } contract)
            return;

        string? reason = null;
        if (hasOrderBy && IsPassed(invocation, "orderBy"))
            reason = "an orderBy";
        else if (hasSelector && hasCondition && IsPassed(invocation, "condition"))
            reason = "a selector and a condition";

        if (reason is null)
            return;

        var entity = contract.ContainingType.TypeArguments[0];
        var location = invocation.Syntax is { } syntax ? GetNameLocation(syntax) : Location.None;

        context.ReportDiagnostic(Diagnostic.Create(
            Rule,
            location,
            method.Name,
            reason,
            entity.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));
    }

    /// <summary>
    /// Finds the <c>IReadOnlyRepository</c> member the call binds to: the method itself on an interface receiver, or
    /// the interface member it implements on a class receiver. Methods of other types are ignored, even when their
    /// parameters look alike.
    /// </summary>
    private static IMethodSymbol? FindContractMember(IMethodSymbol method, INamedTypeSymbol readOnlyRepository)
    {
        var type = method.ContainingType;
        if (SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, readOnlyRepository))
            return method;

        var definition = method.OriginalDefinition;
        foreach (var contract in type.AllInterfaces)
        {
            if (!SymbolEqualityComparer.Default.Equals(contract.OriginalDefinition, readOnlyRepository))
                continue;

            foreach (var member in contract.GetMembers(method.Name))
            {
                if (member is IMethodSymbol candidate &&
                    type.FindImplementationForInterfaceMember(candidate) is IMethodSymbol implementation &&
                    IsSameOrOverrides(definition, implementation.OriginalDefinition))
                    return candidate;
            }
        }

        return null;
    }

    private static bool IsSameOrOverrides(IMethodSymbol method, IMethodSymbol implementation)
    {
        for (IMethodSymbol? current = method; current is not null; current = current.OverriddenMethod?.OriginalDefinition)
        {
            if (SymbolEqualityComparer.Default.Equals(current, implementation))
                return true;
        }

        return false;
    }

    private static bool IsPassed(IInvocationOperation invocation, string parameterName)
    {
        foreach (var argument in invocation.Arguments)
        {
            if (argument.Parameter?.Name != parameterName)
                continue;

            if (argument.ArgumentKind != ArgumentKind.Explicit)
                return false;

            var value = argument.Value.ConstantValue;
            return !(value.HasValue && value.Value is null);
        }

        return false;
    }

    private static Location GetNameLocation(SyntaxNode syntax)
    {
        // Point at the method name rather than the whole call, which may span many lines.
        if (syntax is Microsoft.CodeAnalysis.CSharp.Syntax.InvocationExpressionSyntax call)
        {
            return call.Expression switch
            {
                Microsoft.CodeAnalysis.CSharp.Syntax.MemberAccessExpressionSyntax access => access.Name.GetLocation(),
                Microsoft.CodeAnalysis.CSharp.Syntax.MemberBindingExpressionSyntax binding => binding.Name.GetLocation(),
                _ => call.Expression.GetLocation(),
            };
        }

        return syntax.GetLocation();
    }
}
