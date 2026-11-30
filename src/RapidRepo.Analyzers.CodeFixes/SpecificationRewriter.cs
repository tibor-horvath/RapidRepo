using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Editing;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Simplification;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Immutable;
using System.Text;

namespace RapidRepo.Analyzers.CodeFixes;

/// <summary>
/// Rewrites a call to a removed 9.x read overload as a specification read: the condition becomes <c>Where</c>, the
/// order becomes <c>OrderBy</c>/<c>ThenBy</c>, and the selector becomes <c>Select</c>, last.
/// </summary>
/// <remarks>
/// The rewrite is checked before it is offered: it returns <see langword="null"/> unless the rewritten call binds
/// without errors, so a fix never swaps one error for another.
/// </remarks>
internal sealed class SpecificationRewriter
{
    private static readonly SyntaxAnnotation Rewritten = new("RapidRepo.RRMIG002.Rewritten");

    private readonly Document _document;
    private readonly InvocationExpressionSyntax _invocation;
    private readonly ImmutableDictionary<ArgumentRole, int> _roles;
    private readonly SemanticModel _model;
    private readonly ITypeSymbol _entity;
    private readonly SourceText _text;

    private SpecificationRewriter(
        Document document,
        InvocationExpressionSyntax invocation,
        ImmutableDictionary<ArgumentRole, int> roles,
        SemanticModel model,
        ITypeSymbol entity,
        SourceText text)
    {
        _document = document;
        _invocation = invocation;
        _roles = roles;
        _model = model;
        _entity = entity;
        _text = text;
    }

    /// <summary>
    /// Rewrites <paramref name="invocation"/>, the call a RRMIG002 diagnostic reported.
    /// </summary>
    /// <param name="document">The document of the call.</param>
    /// <param name="invocation">The call.</param>
    /// <param name="roles">What each argument meant in 9.x, from the diagnostic.</param>
    /// <param name="explicitType">
    /// <see langword="true"/> for <c>Specification&lt;TEntity&gt;.Where(...)</c>; <see langword="false"/> for the
    /// builder lambda <c>spec =&gt; spec.Where(...)</c>, which <c>BuildQuery</c> doesn't have.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The rewritten document, or <see langword="null"/> when no rewrite compiles.</returns>
    public static async Task<Document?> RewriteAsync(
        Document document,
        InvocationExpressionSyntax invocation,
        ImmutableDictionary<ArgumentRole, int> roles,
        bool explicitType,
        CancellationToken cancellationToken)
    {
        var model = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        if (model is null || KnownTypes.From(model.Compilation) is not { } types)
            return null;

        if (RemovedReadOverloads.Match(invocation, model, types) is not { } match)
            return null;

        var text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
        var rewriter = new SpecificationRewriter(document, invocation, roles, model, match.Entity, text);
        var useExplicitType = explicitType || match.IsBuildQuery;

        // Positional arguments keep their positions in 10.0; naming them is the fallback when that doesn't bind.
        return await rewriter.TryAsync(useExplicitType, nameRemaining: false, cancellationToken).ConfigureAwait(false)
            ?? await rewriter.TryAsync(useExplicitType, nameRemaining: true, cancellationToken).ConfigureAwait(false);
    }

    private async Task<Document?> TryAsync(bool explicitType, bool nameRemaining, CancellationToken cancellationToken)
    {
        if (!TryHoist(out var locals, out var statement, out var replaced))
            return null;

        var newInvocation = _invocation
            .WithExpression(WithoutTypeArguments(_invocation.Expression))
            .WithArgumentList(SyntaxFactory.ParseArgumentList(ArgumentListText(explicitType, nameRemaining, replaced))
                .WithTriviaFrom(_invocation.ArgumentList))
            .WithAdditionalAnnotations(Rewritten);

        if (explicitType)
            newInvocation = AnnotateSpecificationType(newInvocation);

        var editor = await DocumentEditor.CreateAsync(_document, cancellationToken).ConfigureAwait(false);
        if (statement is not null)
            editor.InsertBefore(statement, locals);
        editor.ReplaceNode(_invocation, newInvocation);

        var document = editor.GetChangedDocument();
        if (explicitType)
        {
            document = await ImportAdder.AddImportsAsync(document, Simplifier.AddImportsAnnotation, cancellationToken: cancellationToken).ConfigureAwait(false);
            document = await Simplifier.ReduceAsync(document, Simplifier.Annotation, cancellationToken: cancellationToken).ConfigureAwait(false);
            document = await Formatter.FormatAsync(document, Formatter.Annotation, cancellationToken: cancellationToken).ConfigureAwait(false);
        }

        return await BindsAsync(document, cancellationToken).ConfigureAwait(false) ? document : null;
    }

    /// <summary>
    /// Gets a value indicating whether the rewritten call binds without errors.
    /// </summary>
    private static async Task<bool> BindsAsync(Document document, CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var model = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        if (root is null || model is null)
            return false;

        var rewritten = root.GetAnnotatedNodes(Rewritten).FirstOrDefault();

        return rewritten is not null
            && !model.GetDiagnostics(rewritten.Span, cancellationToken).Any(d => d.Severity == DiagnosticSeverity.Error);
    }

    // ---------------------------------------------------------------- Arguments

    private string ArgumentListText(bool explicitType, bool nameRemaining, IReadOnlyDictionary<ArgumentRole, string> replaced)
    {
        var layout = Layout.Of(_invocation, _text);
        var arguments = new List<string>();

        if (SpecificationText(explicitType, replaced, layout) is { } specification)
            arguments.Add(specification);

        foreach (var argument in RemainingArguments())
        {
            arguments.Add(nameRemaining && argument.Argument.NameColon is null
                ? $"{RoleName(argument.Role)}: {argument.Argument.Expression.WithoutTrivia()}"
                : argument.Argument.WithoutTrivia().ToString());
        }

        return "(" + layout.Open + string.Join(layout.Separator, arguments) + ")";
    }

    /// <summary>The arguments that keep their meaning in 10.0, in their original order.</summary>
    private IEnumerable<(ArgumentRole Role, ArgumentSyntax Argument)> RemainingArguments() =>
        _roles
            .Where(r => r.Key is not (ArgumentRole.Selector or ArgumentRole.Condition or ArgumentRole.OrderBy))
            .OrderBy(r => r.Value)
            .Select(r => (r.Key, _invocation.ArgumentList.Arguments[r.Value]));

    private static string RoleName(ArgumentRole role) =>
        role switch
        {
            ArgumentRole.PageIndex => "pageIndex",
            ArgumentRole.PageSize => "pageSize",
            ArgumentRole.Options => "options",
            ArgumentRole.CancellationToken => "cancellationToken",
            _ => throw new ArgumentOutOfRangeException(nameof(role)),
        };

    // ---------------------------------------------------------------- The specification

    /// <summary>
    /// The specification argument: <c>spec =&gt; spec.Where(c).OrderBy(k).Select(s)</c>, or
    /// <c>Specification&lt;T&gt;.Where(c)...</c> with an explicit type, or <see langword="null"/> when the call
    /// passed only <c>null</c>s and needs no specification.
    /// </summary>
    private string? SpecificationText(bool explicitType, IReadOnlyDictionary<ArgumentRole, string> replaced, Layout layout)
    {
        var steps = new List<string>();

        if (Expression(ArgumentRole.Condition, replaced) is { } condition)
            steps.Add($"Where({condition})");

        if (_roles.TryGetValue(ArgumentRole.OrderBy, out var orderIndex)
            && !RemovedReadOverloads.IsNullOrDefault(_invocation.ArgumentList.Arguments[orderIndex].Expression))
        {
            steps.AddRange(replaced.TryGetValue(ArgumentRole.OrderBy, out var local)
                ? [$"OrderBy({local})"]
                : OrderSteps(_invocation.ArgumentList.Arguments[orderIndex].Expression));
        }

        if (Expression(ArgumentRole.Selector, replaced) is { } selector)
            steps.Add($"Select({selector})");

        if (steps.Count == 0)
            return null;

        // The builder and Specification<T> start with Where or an order; a projection alone starts from every entity.
        var startsWithStep = steps[0].StartsWith("Where(", StringComparison.Ordinal) || steps[0].StartsWith("OrderBy", StringComparison.Ordinal);

        string start;
        string lambda;
        if (explicitType)
        {
            // Specification<T> has a static Where; any other first step chains on a new instance.
            var type = SpecificationType();
            start = steps[0].StartsWith("Where(", StringComparison.Ordinal) ? type : $"new {type}()";
            lambda = "";
        }
        else
        {
            var parameter = BuilderParameterName();
            start = startsWithStep ? parameter : parameter + ".All()";
            lambda = parameter + " => ";
        }

        return lambda + start + string.Concat(steps.Select(step => layout.Step + "." + step));
    }

    /// <summary>The text of a condition or selector argument, or its hoisted local; <see langword="null"/> when not passed.</summary>
    private string? Expression(ArgumentRole role, IReadOnlyDictionary<ArgumentRole, string> replaced)
    {
        if (!_roles.TryGetValue(role, out var index))
            return null;

        var expression = _invocation.ArgumentList.Arguments[index].Expression;
        if (RemovedReadOverloads.IsNullOrDefault(expression))
            return null;

        return replaced.TryGetValue(role, out var local) ? local : expression.WithoutTrivia().ToString();
    }

    /// <summary>
    /// The order as specification steps: a <c>SortOrder&lt;T&gt;.By(k).ThenBy(k2)</c> chain is inlined as
    /// <c>OrderBy(k)</c>, <c>ThenBy(k2)</c>; any other expression is passed as <c>OrderBy(order)</c>.
    /// </summary>
    private IEnumerable<string> OrderSteps(ExpressionSyntax order) =>
        TryInlineOrder(order, out var steps) ? steps : [$"OrderBy({order.WithoutTrivia()})"];

    /// <summary>
    /// Reads a <c>SortOrder&lt;T&gt;.By(k)</c> or <c>ByDescending(k)</c> call, optionally followed by
    /// <c>ThenBy(k)</c> and <c>ThenByDescending(k)</c> calls, as the specification steps that sort the same way.
    /// </summary>
    private bool TryInlineOrder(ExpressionSyntax order, out IReadOnlyList<string> steps)
    {
        var reversed = new List<string>();
        steps = reversed;

        for (var current = order; ; )
        {
            if (current is not InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access } call
                || call.ArgumentList.Arguments.Count != 1)
            {
                return false;
            }

            var key = call.ArgumentList.Arguments[0].Expression.WithoutTrivia().ToString();
            switch (access.Name.Identifier.ValueText)
            {
                case "ThenBy" or "ThenByDescending" when access.Name is IdentifierNameSyntax:
                    reversed.Add($"{access.Name.Identifier.ValueText}({key})");
                    current = access.Expression;
                    continue;

                case ("By" or "ByDescending") when IsSortOrderType(access.Expression):
                    reversed.Add($"{(access.Name.Identifier.ValueText == "By" ? "OrderBy" : "OrderByDescending")}({key})");
                    reversed.Reverse();
                    return true;

                default:
                    return false;
            }
        }
    }

    private bool IsSortOrderType(ExpressionSyntax expression) =>
        _model.GetSymbolInfo(expression).Symbol is INamedTypeSymbol { MetadataName: "SortOrder`1" } type
        && type.ContainingNamespace.ToDisplayString() == "RapidRepo.Repositories";

    /// <summary>
    /// The builder lambda's parameter: <c>spec</c>, or <c>s</c>, <c>s1</c>, ... when that name is taken where the
    /// call is, or by the arguments it wraps.
    /// </summary>
    private string BuilderParameterName()
    {
        var used = new HashSet<string>(
            _invocation.ArgumentList.DescendantTokens().Where(t => t.IsKind(SyntaxKind.IdentifierToken)).Select(t => t.ValueText));

        return Candidates().First(name =>
            !used.Contains(name) && _model.LookupSymbols(_invocation.SpanStart, name: name).IsEmpty);

        static IEnumerable<string> Candidates()
        {
            yield return "spec";
            yield return "s";
            for (var i = 1; ; i++)
                yield return "s" + i;
        }
    }

    // ---------------------------------------------------------------- Evaluation order

    /// <summary>
    /// Moves a condition, order or selector that may have side effects into a local before the statement, in their
    /// original order. The rewrite puts the condition before the selector, and a builder runs later, inside the read.
    /// </summary>
    /// <returns><see langword="false"/> when an argument must move but the call isn't in a statement it can precede.</returns>
    private bool TryHoist(
        out IEnumerable<SyntaxNode> locals,
        out StatementSyntax? statement,
        out IReadOnlyDictionary<ArgumentRole, string> replaced)
    {
        var moves = _roles
            .Where(r => r.Key is ArgumentRole.Selector or ArgumentRole.Condition or ArgumentRole.OrderBy)
            .Select(r => (Role: r.Key, Index: r.Value, Expression: _invocation.ArgumentList.Arguments[r.Value].Expression))
            .Where(r => !RemovedReadOverloads.IsNullOrDefault(r.Expression) && !IsSideEffectFree(r.Expression))
            .OrderBy(r => r.Index)
            .ToList();

        locals = [];
        replaced = new Dictionary<ArgumentRole, string>();
        statement = null;

        if (moves.Count == 0)
            return true;

        statement = _invocation.FirstAncestorOrSelf<StatementSyntax>();
        if (statement?.Parent is not (BlockSyntax or SwitchSectionSyntax))
            return false;

        var names = new Dictionary<ArgumentRole, string>();
        var declarations = new List<SyntaxNode>();
        var indentation = Indentation(statement);
        var newLine = _text.ToString().Contains("\r\n") ? "\r\n" : "\n";

        foreach (var move in moves)
        {
            var name = LocalName(move.Role, statement.SpanStart, names.Values);
            names[move.Role] = name;
            declarations.Add(SyntaxFactory.ParseStatement($"{indentation}var {name} = {move.Expression.WithoutTrivia()};{newLine}"));
        }

        locals = declarations;
        replaced = names;
        return true;
    }

    private string LocalName(ArgumentRole role, int position, IEnumerable<string> taken)
    {
        var stem = role switch
        {
            ArgumentRole.Selector => "selector",
            ArgumentRole.Condition => "condition",
            _ => "order",
        };

        var used = new HashSet<string>(taken);
        for (var i = 0; ; i++)
        {
            var name = i == 0 ? stem : stem + i;
            if (!used.Contains(name) && _model.LookupSymbols(position, name: name).IsEmpty)
                return name;
        }
    }

    /// <summary>
    /// Gets a value indicating whether evaluating <paramref name="expression"/> later, or in another order, can't
    /// change what the program does: lambdas, literals, locals, parameters, fields, properties, and
    /// <c>SortOrder&lt;T&gt;</c> factory chains.
    /// </summary>
    private bool IsSideEffectFree(ExpressionSyntax expression) =>
        expression switch
        {
            LambdaExpressionSyntax or LiteralExpressionSyntax or IdentifierNameSyntax
                or ThisExpressionSyntax or BaseExpressionSyntax or DefaultExpressionSyntax or TypeOfExpressionSyntax => true,
            ParenthesizedExpressionSyntax parenthesized => IsSideEffectFree(parenthesized.Expression),
            PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } suppressed =>
                IsSideEffectFree(suppressed.Operand),
            MemberAccessExpressionSyntax access => IsSideEffectFree(access.Expression) || IsSortOrderType(access.Expression),
            InvocationExpressionSyntax => TryInlineOrder(expression, out _),
            _ => false,
        };

    // ---------------------------------------------------------------- Syntax helpers

    private static ExpressionSyntax WithoutTypeArguments(ExpressionSyntax expression) =>
        expression switch
        {
            MemberAccessExpressionSyntax { Name: GenericNameSyntax generic } access =>
                access.WithName(SyntaxFactory.IdentifierName(generic.Identifier)),
            MemberBindingExpressionSyntax { Name: GenericNameSyntax generic } binding =>
                binding.WithName(SyntaxFactory.IdentifierName(generic.Identifier)),
            GenericNameSyntax generic => SyntaxFactory.IdentifierName(generic.Identifier).WithTriviaFrom(generic),
            _ => expression,
        };

    /// <summary>
    /// Marks the fully qualified <c>Specification&lt;TEntity&gt;</c> of the explicit form, and nothing the caller
    /// wrote, so the import is added and the type is written in its simplest form where the call is, respecting
    /// global usings and aliases.
    /// </summary>
    private InvocationExpressionSyntax AnnotateSpecificationType(InvocationExpressionSyntax invocation)
    {
        var type = SpecificationType();

        return invocation.ReplaceNodes(
            invocation.ArgumentList.DescendantNodes()
                .Where(n => n is ExpressionSyntax && n.WithoutTrivia().ToString() == type),
            (_, rewritten) => rewritten.WithAdditionalAnnotations(Simplifier.Annotation, Simplifier.AddImportsAnnotation));
    }

    private string SpecificationType() =>
        $"global::RapidRepo.Repositories.Specification<{_entity.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}>";

    private string Indentation(SyntaxNode node)
    {
        var line = _text.Lines.GetLineFromPosition(node.SpanStart);
        var text = line.ToString();

        return text.Substring(0, text.Length - text.TrimStart().Length);
    }

    /// <summary>
    /// How the rewritten arguments are laid out: on one line when the call was, otherwise one argument and one
    /// specification step per line.
    /// </summary>
    private sealed class Layout
    {
        private Layout(string open, string separator, string step)
        {
            Open = open;
            Separator = separator;
            Step = step;
        }

        public string Open { get; }

        public string Separator { get; }

        public string Step { get; }

        public static Layout Of(InvocationExpressionSyntax invocation, SourceText text)
        {
            var arguments = invocation.ArgumentList;
            var lines = text.Lines;
            if (arguments.Arguments.Count == 0
                || lines.GetLineFromPosition(arguments.SpanStart).LineNumber == lines.GetLineFromPosition(arguments.Span.End).LineNumber)
            {
                return new Layout("", ", ", "");
            }

            var newLine = text.ToString().Contains("\r\n") ? "\r\n" : "\n";
            var first = arguments.Arguments[0];
            var firstLine = lines.GetLineFromPosition(first.SpanStart);
            var lineText = firstLine.ToString();
            var indentation = lineText.Substring(0, lineText.Length - lineText.TrimStart().Length);
            var onNewLine = firstLine.LineNumber != lines.GetLineFromPosition(arguments.OpenParenToken.SpanStart).LineNumber;

            return new Layout(
                onNewLine ? newLine + indentation : "",
                onNewLine ? "," + newLine + indentation : ", ",
                newLine + indentation + "    ");
        }
    }
}
