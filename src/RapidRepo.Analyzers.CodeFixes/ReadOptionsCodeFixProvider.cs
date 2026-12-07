using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Editing;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Simplification;
using System.Collections.Immutable;
using System.Composition;

namespace RapidRepo.Analyzers.CodeFixes;

/// <summary>
/// Fixes RRMIG003 and RRMIG004, moving read options off EF Core:
/// <list type="bullet">
/// <item>
/// RRMIG003 rewrites <c>Include = q =&gt; q.Include(a).ThenInclude(b)</c> as
/// <c>Includes = Includes&lt;TEntity&gt;.Of(a).ThenInclude(b)</c>. When that leaves nothing EF Core specific in a
/// <c>new EfReadOptions&lt;TEntity&gt;</c> passed as <c>ReadOptions</c>, it also makes it
/// <c>new ReadOptions&lt;TEntity&gt;</c>, so one pass does both.
/// </item>
/// <item>RRMIG004 makes such a <c>new EfReadOptions&lt;TEntity&gt;</c> a <c>new ReadOptions&lt;TEntity&gt;</c>.</item>
/// </list>
/// Both add <c>using RapidRepo.Repositories;</c> where needed, and are offered only when the document has no more
/// errors afterwards than before.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ReadOptionsCodeFixProvider))]
[Shared]
public sealed class ReadOptionsCodeFixProvider : CodeFixProvider
{
    /// <summary>The equivalence key of the RRMIG003 rewrite.</summary>
    public const string IncludesEquivalence = "RRMIG003.Includes";

    /// <summary>The equivalence key of the RRMIG004 rewrite.</summary>
    public const string ReadOptionsEquivalence = "RRMIG004.ReadOptions";

    private static readonly SyntaxAnnotation Rewritten = new("RapidRepo.ReadOptionsCodeFix.Rewritten");

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        ImmutableArray.Create(EfIncludeAnalyzer.DiagnosticId, NeutralReadOptionsAnalyzer.DiagnosticId);

    /// <inheritdoc />
    /// <remarks>
    /// Not the batch fixer: every fix in a file adds the same <c>using</c>, which it takes for conflicting edits and
    /// drops all but one, so a solution-wide fix would need as many runs as the busiest file has diagnostics.
    /// </remarks>
    public override FixAllProvider GetFixAllProvider() => SequentialFixAll.Instance;

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
            return;

        foreach (var diagnostic in context.Diagnostics)
        {
            if (Target(root, diagnostic) is not { } target
                || await FixAsync(context.Document, target, context.CancellationToken).ConfigureAwait(false) is not { } fixedDocument)
            {
                continue;
            }

            var (title, key) = target is AssignmentExpressionSyntax
                ? ("Use provider-neutral Includes", IncludesEquivalence)
                : ("Use provider-neutral ReadOptions", ReadOptionsEquivalence);

            context.RegisterCodeFix(CodeAction.Create(title, _ => Task.FromResult(fixedDocument), key), diagnostic);
        }
    }

    /// <summary>
    /// The node a diagnostic's fix rewrites: the <c>Include</c> assignment for RRMIG003, the creation for RRMIG004.
    /// </summary>
    private static SyntaxNode? Target(SyntaxNode root, Diagnostic diagnostic)
    {
        var node = root.FindNode(diagnostic.Location.SourceSpan);

        return diagnostic.Id switch
        {
            EfIncludeAnalyzer.DiagnosticId => node.FirstAncestorOrSelf<AssignmentExpressionSyntax>(),
            NeutralReadOptionsAnalyzer.DiagnosticId => node.FirstAncestorOrSelf<ObjectCreationExpressionSyntax>(),
            _ => null,
        };
    }

    private static Task<Document?> FixAsync(Document document, SyntaxNode target, CancellationToken cancellationToken) =>
        target switch
        {
            AssignmentExpressionSyntax assignment => RewriteAsync(document, assignment, cancellationToken),
            ObjectCreationExpressionSyntax creation => RewriteNeutralAsync(document, creation, cancellationToken),
            _ => Task.FromResult<Document?>(null),
        };

    /// <summary>
    /// Applies a document's fixes one after another, each to the document the previous one left, skipping any that
    /// no longer applies.
    /// </summary>
    private sealed class SequentialFixAll : DocumentBasedFixAllProvider
    {
        public static readonly SequentialFixAll Instance = new();

        protected override async Task<Document?> FixAllAsync(
            FixAllContext fixAllContext,
            Document document,
            ImmutableArray<Diagnostic> diagnostics)
        {
            var cancellationToken = fixAllContext.CancellationToken;
            var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
            if (root is null)
                return document;

            var targets = diagnostics
                .Select(d => Target(root, d))
                .OfType<SyntaxNode>()
                .Distinct()
                .ToList();

            if (targets.Count == 0)
                return document;

            // Tracked, so each target can be found again after the fixes before it have changed the document.
            var current = document.WithSyntaxRoot(root.TrackNodes(targets));

            foreach (var target in targets)
            {
                var currentRoot = await current.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
                if (currentRoot?.GetCurrentNode(target) is not { } node)
                    continue;

                if (await FixAsync(current, node, cancellationToken).ConfigureAwait(false) is { } fixedDocument)
                    current = fixedDocument;
            }

            return current;
        }
    }

    /// <summary>
    /// Rewrites the <c>Include</c> assignment, and the creation around it when nothing EF Core specific is left; or
    /// returns <see langword="null"/> when its value isn't a plain include chain or the result has new errors.
    /// </summary>
    internal static async Task<Document?> RewriteAsync(
        Document document,
        AssignmentExpressionSyntax assignment,
        CancellationToken cancellationToken)
    {
        var model = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        if (model is null || ReadOptionsTypes.From(model.Compilation) is not { } types)
            return null;

        if (EfInclude.Match(assignment, model, types.EfReadOptions, cancellationToken) is not { } entity
            || EfInclude.Chain(assignment.Right, model, cancellationToken) is not { } calls)
        {
            return null;
        }

        // q.Include(a) becomes Includes<TEntity>.Of(a); every call after it keeps its name and argument.
        var first = (MemberAccessExpressionSyntax)calls[0].Expression;
        var body = (ExpressionSyntax)calls[calls.Count - 1];

        var newBody = body.ReplaceNode(
            first,
            SyntaxFactory.MemberAccessExpression(
                    SyntaxKind.SimpleMemberAccessExpression,
                    RepositoriesType("Includes", entity),
                    SyntaxFactory.IdentifierName("Of").WithTriviaFrom(first.Name))
                .WithTriviaFrom(first));

        var newAssignment = assignment
            .WithLeft(SyntaxFactory.IdentifierName("Includes").WithTriviaFrom(assignment.Left))
            .WithRight(newBody.WithTriviaFrom(assignment.Right))
            .WithAdditionalAnnotations(Formatter.Annotation);

        SyntaxNode target = assignment;
        SyntaxNode replacement = newAssignment;

        if (assignment.Parent?.Parent is ObjectCreationExpressionSyntax creation
            && NeutralReadOptions.Match(creation, model, types, allowInclude: true, cancellationToken) is not null)
        {
            target = creation;
            replacement = WithNeutralType(creation.ReplaceNode(assignment, newAssignment), entity);
        }

        return await ReplaceAsync(document, target, replacement, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Makes <c>new EfReadOptions&lt;TEntity&gt;</c> a <c>new ReadOptions&lt;TEntity&gt;</c>, or returns
    /// <see langword="null"/> when it no longer qualifies or the result has new errors.
    /// </summary>
    internal static async Task<Document?> RewriteNeutralAsync(
        Document document,
        ObjectCreationExpressionSyntax creation,
        CancellationToken cancellationToken)
    {
        var model = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        if (model is null || ReadOptionsTypes.From(model.Compilation) is not { } types)
            return null;

        if (NeutralReadOptions.Match(creation, model, types, allowInclude: false, cancellationToken) is not { } entity)
            return null;

        return await ReplaceAsync(document, creation, WithNeutralType(creation, entity), cancellationToken).ConfigureAwait(false);
    }

    private static ObjectCreationExpressionSyntax WithNeutralType(ObjectCreationExpressionSyntax creation, ITypeSymbol entity) =>
        creation.WithType(RepositoriesType("ReadOptions", entity).WithTriviaFrom(creation.Type));

    /// <summary>
    /// A <c>RapidRepo.Repositories</c> generic type over <paramref name="entity"/>, written in full and annotated so
    /// that it is simplified and its namespace imported, which also brings the <c>ThenInclude</c> extensions in scope.
    /// </summary>
    private static TypeSyntax RepositoriesType(string name, ITypeSymbol entity) =>
        SyntaxFactory
            .ParseTypeName($"global::RapidRepo.Repositories.{name}<{entity.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}>")
            .WithAdditionalAnnotations(Simplifier.Annotation, Simplifier.AddImportsAnnotation);

    private static async Task<Document?> ReplaceAsync(
        Document document,
        SyntaxNode target,
        SyntaxNode replacement,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
            return null;

        var changed = document.WithSyntaxRoot(root.ReplaceNode(target, replacement.WithAdditionalAnnotations(Rewritten)));
        changed = await ImportAdder.AddImportsAsync(changed, Simplifier.AddImportsAnnotation, cancellationToken: cancellationToken).ConfigureAwait(false);
        changed = await Simplifier.ReduceAsync(changed, Simplifier.Annotation, cancellationToken: cancellationToken).ConfigureAwait(false);

        var before = await ErrorsAsync(document, cancellationToken).ConfigureAwait(false);
        var after = await ErrorsAsync(changed, cancellationToken).ConfigureAwait(false);
        var changedRoot = await changed.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

        if (before is null || after is null || changedRoot?.GetAnnotatedNodes(Rewritten).FirstOrDefault() is not { } rewritten)
            return null;

        // The rewritten code must have no errors of its own, and the document no more than before, so a change that
        // breaks code elsewhere, such as an overload picked differently, is caught too.
        return after.Count <= before.Count && !after.Any(d => rewritten.FullSpan.Contains(d.Location.SourceSpan))
            ? changed
            : null;
    }

    private static async Task<IReadOnlyList<Diagnostic>?> ErrorsAsync(Document document, CancellationToken cancellationToken)
    {
        var model = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        return model?.GetDiagnostics(cancellationToken: cancellationToken)
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .ToList();
    }
}
