using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Immutable;
using System.Composition;

namespace RapidRepo.Analyzers.CodeFixes;

/// <summary>
/// Fixes RRMIG002 by rewriting the call as a specification read. It offers the builder form,
/// <c>GetAll(spec =&gt; spec.Where(...).OrderBy(...))</c>, which is also what "Fix all" applies, and the explicit
/// form, <c>GetAll(Specification&lt;Product&gt;.Where(...))</c>.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(SpecificationRewriteCodeFixProvider))]
[Shared]
public sealed class SpecificationRewriteCodeFixProvider : CodeFixProvider
{
    /// <summary>The equivalence key of the builder form, the default for "Fix all".</summary>
    public const string BuilderKey = "RRMIG002.Builder";

    /// <summary>The equivalence key of the explicit form.</summary>
    public const string ExplicitKey = "RRMIG002.Explicit";

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        ImmutableArray.Create(RemovedReadOverloadAnalyzer.DiagnosticId);

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
            return;

        foreach (var diagnostic in context.Diagnostics)
        {
            if (root.FindNode(diagnostic.Location.SourceSpan).FirstAncestorOrSelf<InvocationExpressionSyntax>() is not { } invocation)
                continue;

            var roles = RemovedReadOverloads.RolesFrom(diagnostic.Properties);
            var isBuildQuery = RemovedReadOverloads.MethodName(invocation) == RemovedReadOverloads.BuildQuery;

            // BuildQuery has no builder overload, so its only rewrite names the type.
            await RegisterAsync(context, diagnostic, invocation, roles, explicitType: isBuildQuery, "Rewrite as specification", isBuildQuery ? ExplicitKey : BuilderKey).ConfigureAwait(false);

            if (!isBuildQuery)
                await RegisterAsync(context, diagnostic, invocation, roles, explicitType: true, "Rewrite as specification (explicit type)", ExplicitKey).ConfigureAwait(false);
        }
    }

    /// <summary>Offers a rewrite only when it compiles, so a fix never swaps one error for another.</summary>
    private static async Task RegisterAsync(
        CodeFixContext context,
        Diagnostic diagnostic,
        InvocationExpressionSyntax invocation,
        ImmutableDictionary<ArgumentRole, int> roles,
        bool explicitType,
        string title,
        string equivalenceKey)
    {
        var fixedDocument = await SpecificationRewriter
            .RewriteAsync(context.Document, invocation, roles, explicitType, context.CancellationToken)
            .ConfigureAwait(false);

        if (fixedDocument is null)
            return;

        context.RegisterCodeFix(
            CodeAction.Create(title, _ => Task.FromResult(fixedDocument), equivalenceKey),
            diagnostic);
    }
}
