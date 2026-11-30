using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Immutable;

namespace RapidRepo.Analyzers;

/// <summary>What an argument of a removed 9.x read overload meant.</summary>
internal enum ArgumentRole
{
    Selector,
    Condition,
    OrderBy,
    PageIndex,
    PageSize,
    Options,
    CancellationToken,
}

/// <summary>A call that matches one removed 9.x read overload: which method, which entity, and what each argument meant.</summary>
internal sealed class RemovedOverloadMatch(
    string methodName,
    ITypeSymbol entity,
    ImmutableDictionary<ArgumentRole, int> roles)
{
    /// <summary>Gets the method called, such as <c>GetAllPaged</c>.</summary>
    public string MethodName { get; } = methodName;

    /// <summary>Gets the repository's entity type.</summary>
    public ITypeSymbol Entity { get; } = entity;

    /// <summary>Gets the index of each argument in the call, by what it meant in 9.x.</summary>
    public ImmutableDictionary<ArgumentRole, int> Roles { get; } = roles;

    /// <summary>Gets a value indicating whether the call is <c>EfReadOnlyRepository.BuildQuery</c>, which has no builder overload.</summary>
    public bool IsBuildQuery => MethodName == RemovedReadOverloads.BuildQuery;

    /// <summary>Gets what the call passes that 10.0 no longer takes, for the diagnostic message.</summary>
    public string Reason =>
        (Roles.ContainsKey(ArgumentRole.Selector), Roles.ContainsKey(ArgumentRole.Condition), Roles.ContainsKey(ArgumentRole.OrderBy)) switch
        {
            (true, true, _) => "a selector and a condition",
            (true, false, _) => "a selector and an orderBy",
            (false, _, true) => "an orderBy",
            _ => "a condition",
        };
}

/// <summary>
/// The 9.x read overloads that RapidRepo 10.0 removed, and the matching of a call that no longer binds to one of them.
/// </summary>
/// <remarks>
/// The overloads no longer exist in a 10.0 compilation, so their parameter lists are kept here. A call matches an
/// overload when every argument fits the parameter it binds to by name or position, judged by its shape: a lambda, a
/// <c>null</c> or <c>default</c> literal, or the type of the expression. A call that matches no overload, or more
/// than one, isn't matched.
/// </remarks>
internal static class RemovedReadOverloads
{
    public const string BuildQuery = "BuildQuery";

    private const string RolePropertyPrefix = "Role.";

    private static readonly ImmutableHashSet<string> ReadMethods = ImmutableHashSet.Create(
        "GetFirst", "GetFirstAsync", "GetFirstOrDefault", "GetFirstOrDefaultAsync",
        "GetSingle", "GetSingleAsync", "GetSingleOrDefault", "GetSingleOrDefaultAsync",
        "GetAll", "GetAllAsync", "GetAllPaged", "GetAllPagedAsync");

    /// <summary>Gets a value indicating whether <paramref name="name"/> is a method that had a removed overload.</summary>
    public static bool HasRemovedOverloads(string name) => name == BuildQuery || ReadMethods.Contains(name);

    /// <summary>
    /// Matches a call that doesn't bind against the removed overloads of the repository method it names.
    /// </summary>
    /// <returns>The match, or <see langword="null"/> when the call matches no removed overload, or more than one.</returns>
    public static RemovedOverloadMatch? Match(InvocationExpressionSyntax invocation, SemanticModel model, KnownTypes types)
    {
        if (MethodName(invocation) is not { } name || !HasRemovedOverloads(name))
            return null;

        var symbolInfo = model.GetSymbolInfo(invocation);
        if (symbolInfo.Symbol is not null || symbolInfo.CandidateReason != CandidateReason.OverloadResolutionFailure)
            return null;

        if (symbolInfo.CandidateSymbols.OfType<IMethodSymbol>().Select(m => types.EntityOf(m.ContainingType)).FirstOrDefault(e => e is not null)
            is not { } entity)
        {
            return null;
        }

        var arguments = invocation.ArgumentList.Arguments;
        RemovedOverloadMatch? match = null;

        foreach (var signature in Signatures(name))
        {
            if (Bind(signature, name == BuildQuery, arguments, model, types) is not { } roles)
                continue;

            if (match is not null)
                return null;

            match = new RemovedOverloadMatch(name, entity, roles);
        }

        return match;
    }

    /// <summary>Gets the name of the method <paramref name="invocation"/> calls, whatever the receiver.</summary>
    public static string? MethodName(InvocationExpressionSyntax invocation) =>
        invocation.Expression switch
        {
            MemberAccessExpressionSyntax access => access.Name.Identifier.ValueText,
            MemberBindingExpressionSyntax binding => binding.Name.Identifier.ValueText,
            SimpleNameSyntax simple => simple.Identifier.ValueText,
            _ => null,
        };

    /// <summary>Writes the roles into diagnostic properties, so the code fix rewrites exactly what was reported.</summary>
    public static ImmutableDictionary<string, string?> ToProperties(RemovedOverloadMatch match) =>
        match.Roles.ToImmutableDictionary(r => RolePropertyPrefix + r.Key, r => (string?)r.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));

    /// <summary>Reads the roles written by <see cref="ToProperties"/>.</summary>
    public static ImmutableDictionary<ArgumentRole, int> RolesFrom(ImmutableDictionary<string, string?> properties) =>
        properties
            .Where(p => p.Key.StartsWith(RolePropertyPrefix, StringComparison.Ordinal) && p.Value is not null)
            .ToImmutableDictionary(
                p => (ArgumentRole)Enum.Parse(typeof(ArgumentRole), p.Key.Substring(RolePropertyPrefix.Length)),
                p => int.Parse(p.Value!, System.Globalization.CultureInfo.InvariantCulture));

    /// <summary>The parameter lists of the removed overloads of <paramref name="name"/>, by role.</summary>
    private static IEnumerable<ArgumentRole[]> Signatures(string name)
    {
        if (name == BuildQuery)
        {
            yield return [ArgumentRole.Condition, ArgumentRole.OrderBy, ArgumentRole.Options];
            yield break;
        }

        var tail = new List<ArgumentRole>();
        if (name.StartsWith("GetAllPaged", StringComparison.Ordinal))
            tail.AddRange([ArgumentRole.PageIndex, ArgumentRole.PageSize]);
        tail.Add(ArgumentRole.Options);
        if (name.EndsWith("Async", StringComparison.Ordinal))
            tail.Add(ArgumentRole.CancellationToken);

        // The single reads never had an orderBy, so only their projection with a condition was removed.
        if (name.StartsWith("GetSingle", StringComparison.Ordinal))
        {
            yield return [ArgumentRole.Selector, ArgumentRole.Condition, .. tail];
            yield break;
        }

        yield return [ArgumentRole.Condition, ArgumentRole.OrderBy, .. tail];
        yield return [ArgumentRole.Selector, ArgumentRole.Condition, ArgumentRole.OrderBy, .. tail];
    }

    /// <summary>
    /// Binds the arguments to <paramref name="signature"/> the way the compiler would, by name and then by position,
    /// and checks that each fits its parameter.
    /// </summary>
    /// <returns>The roles, or <see langword="null"/> when the arguments don't fit or pass nothing 10.0 removed.</returns>
    private static ImmutableDictionary<ArgumentRole, int>? Bind(
        ArgumentRole[] signature,
        bool isBuildQuery,
        SeparatedSyntaxList<ArgumentSyntax> arguments,
        SemanticModel model,
        KnownTypes types)
    {
        var roles = ImmutableDictionary.CreateBuilder<ArgumentRole, int>();

        for (var i = 0; i < arguments.Count; i++)
        {
            var argument = arguments[i];
            if (!argument.RefKindKeyword.IsKind(SyntaxKind.None))
                return null;

            ArgumentRole role;
            if (argument.NameColon is { } nameColon)
            {
                if (!TryRoleNamed(nameColon.Name.Identifier.ValueText, out role) || Array.IndexOf(signature, role) < 0)
                    return null;
            }
            else if (i < signature.Length)
            {
                role = signature[i];
            }
            else
            {
                return null;
            }

            if (roles.ContainsKey(role) || !Fits(role, argument.Expression, model, types))
                return null;

            roles[role] = i;
        }

        var projection = Array.IndexOf(signature, ArgumentRole.Selector) >= 0;
        if (projection && !roles.ContainsKey(ArgumentRole.Selector))
            return null;

        // What 10.0 removed: an orderBy anywhere, a selector with a condition, and BuildQuery's condition. A call that
        // passes none of them binds in 10.0, or fails for another reason.
        var removed = roles.ContainsKey(ArgumentRole.OrderBy)
            || (projection || isBuildQuery) && roles.ContainsKey(ArgumentRole.Condition);

        return removed ? roles.ToImmutable() : null;
    }

    private static bool TryRoleNamed(string name, out ArgumentRole role)
    {
        switch (name)
        {
            case "selector": role = ArgumentRole.Selector; return true;
            case "condition": role = ArgumentRole.Condition; return true;
            case "orderBy": role = ArgumentRole.OrderBy; return true;
            case "pageIndex": role = ArgumentRole.PageIndex; return true;
            case "pageSize": role = ArgumentRole.PageSize; return true;
            case "options": role = ArgumentRole.Options; return true;
            case "cancellationToken": role = ArgumentRole.CancellationToken; return true;
            default: role = default; return false;
        }
    }

    /// <summary>Gets a value indicating whether <paramref name="expression"/> can be the argument for <paramref name="role"/>.</summary>
    private static bool Fits(ArgumentRole role, ExpressionSyntax expression, SemanticModel model, KnownTypes types)
    {
        var isLambda = expression is LambdaExpressionSyntax;
        var isNull = IsNullOrDefault(expression);
        var type = isLambda || isNull ? null : model.GetTypeInfo(expression).Type;

        return role switch
        {
            ArgumentRole.Selector => isLambda || types.IsExpression(type),
            ArgumentRole.Condition => isLambda || isNull || types.IsExpression(type),
            ArgumentRole.OrderBy => isNull || types.IsSortOrder(type),
            ArgumentRole.PageIndex or ArgumentRole.PageSize => type?.SpecialType == SpecialType.System_Int32,
            ArgumentRole.Options => isNull || types.IsReadOptions(type),
            ArgumentRole.CancellationToken => expression.IsKind(SyntaxKind.DefaultLiteralExpression) || types.IsCancellationToken(type),
            _ => false,
        };
    }

    /// <summary>Gets a value indicating whether <paramref name="expression"/> is a <c>null</c> or <c>default</c> literal.</summary>
    public static bool IsNullOrDefault(ExpressionSyntax expression) =>
        expression.IsKind(SyntaxKind.NullLiteralExpression)
        || expression.IsKind(SyntaxKind.DefaultLiteralExpression)
        || expression is DefaultExpressionSyntax
        || expression is PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } suppressed
            && IsNullOrDefault(suppressed.Operand);
}

/// <summary>The RapidRepo and framework types the matching needs, resolved once per compilation.</summary>
internal sealed class KnownTypes
{
    private readonly INamedTypeSymbol _readOnlyRepository;
    private readonly INamedTypeSymbol _sortOrder;
    private readonly INamedTypeSymbol _readOptions;
    private readonly INamedTypeSymbol? _expression;
    private readonly INamedTypeSymbol? _cancellationToken;

    private KnownTypes(
        INamedTypeSymbol readOnlyRepository,
        INamedTypeSymbol sortOrder,
        INamedTypeSymbol readOptions,
        INamedTypeSymbol? expression,
        INamedTypeSymbol? cancellationToken)
    {
        _readOnlyRepository = readOnlyRepository;
        _sortOrder = sortOrder;
        _readOptions = readOptions;
        _expression = expression;
        _cancellationToken = cancellationToken;
    }

    /// <summary>Resolves the types, or returns <see langword="null"/> when the compilation doesn't reference RapidRepo.</summary>
    public static KnownTypes? From(Compilation compilation) =>
        compilation.GetTypeByMetadataName("RapidRepo.Repositories.Interfaces.IReadOnlyRepository`2") is { } repository
        && compilation.GetTypeByMetadataName("RapidRepo.Repositories.SortOrder`1") is { } sortOrder
        && compilation.GetTypeByMetadataName("RapidRepo.Repositories.ReadOptions") is { } readOptions
            ? new KnownTypes(
                repository,
                sortOrder,
                readOptions,
                compilation.GetTypeByMetadataName("System.Linq.Expressions.Expression`1"),
                compilation.GetTypeByMetadataName("System.Threading.CancellationToken"))
            : null;

    /// <summary>Gets the entity type of a repository type: the first type argument of its <c>IReadOnlyRepository</c>.</summary>
    public ITypeSymbol? EntityOf(INamedTypeSymbol? type)
    {
        if (type is null)
            return null;

        if (SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, _readOnlyRepository))
            return type.TypeArguments[0];

        return type.AllInterfaces
            .FirstOrDefault(i => SymbolEqualityComparer.Default.Equals(i.OriginalDefinition, _readOnlyRepository))
            ?.TypeArguments[0];
    }

    public bool IsSortOrder(ITypeSymbol? type) =>
        type is INamedTypeSymbol named && SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, _sortOrder);

    public bool IsExpression(ITypeSymbol? type) =>
        type is INamedTypeSymbol named && SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, _expression);

    public bool IsReadOptions(ITypeSymbol? type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, _readOptions))
                return true;
        }

        return false;
    }

    public bool IsCancellationToken(ITypeSymbol? type) => SymbolEqualityComparer.Default.Equals(type, _cancellationToken);
}
