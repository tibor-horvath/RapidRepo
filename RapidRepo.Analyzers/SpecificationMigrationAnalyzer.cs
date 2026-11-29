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

    /// <summary>The <c>IReadOnlyRepository</c> methods that have overloads 10.0 removes.</summary>
    private static readonly ImmutableHashSet<string> ReadMethods = ImmutableHashSet.Create(
        "GetFirst", "GetFirstAsync", "GetFirstOrDefault", "GetFirstOrDefaultAsync",
        "GetSingle", "GetSingleAsync", "GetSingleOrDefault", "GetSingleOrDefaultAsync",
        "GetAll", "GetAllAsync", "GetAllPaged", "GetAllPagedAsync");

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

        // Cheap filter first: only the contract's own read methods can be flagged.
        if (!ReadMethods.Contains(method.Name))
            return;

        if (FindContractMember(method, readOnlyRepository) is not { } contract)
            return;

        // Read the parameters from the contract member, not the called method: an override may rename them, and
        // arguments map to parameters by position.
        int? orderBy = null;
        int? selector = null;
        int? condition = null;
        foreach (var parameter in contract.Parameters)
        {
            if (parameter.Name == "orderBy" &&
                SymbolEqualityComparer.Default.Equals(parameter.Type.OriginalDefinition, sortOrder))
                orderBy = parameter.Ordinal;
            else if (parameter.Name == "selector")
                selector = parameter.Ordinal;
            else if (parameter.Name == "condition")
                condition = parameter.Ordinal;
        }

        string? reason = null;
        if (orderBy is { } orderByOrdinal && IsPassed(invocation, orderByOrdinal))
            reason = "an orderBy";
        else if (selector is not null && condition is { } conditionOrdinal && IsPassed(invocation, conditionOrdinal))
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

    private static bool IsPassed(IInvocationOperation invocation, int parameterOrdinal)
    {
        foreach (var argument in invocation.Arguments)
        {
            if (argument.Parameter?.Ordinal != parameterOrdinal)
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
