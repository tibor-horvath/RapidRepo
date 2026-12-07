using RapidRepo.Entities;
using System.Collections;
using System.Linq.Expressions;
using System.Reflection;

namespace RapidRepo.Repositories;

/// <summary>What a lambda checked by <see cref="PortableExpressions"/> is used for.</summary>
internal enum PortableExpressionKind
{
    Condition,
    SortKey,
    Selector,
}

/// <summary>
/// Walks a lambda and rejects the first part that reads the entity outside the portable subset (see
/// <see cref="PortableExpressions"/>). Parts that don't read the entity are captured values and are never descended
/// into.
/// </summary>
internal sealed class PortableExpressionValidator
{
    private static readonly MethodInfo StringCompare =
        typeof(string).GetMethod(nameof(string.Compare), [typeof(string), typeof(string)])!;

    private static readonly HashSet<string> StringMatchMethods =
        [nameof(string.StartsWith), nameof(string.EndsWith), nameof(string.Contains)];

    private readonly LambdaExpression _lambda;
    private readonly PortableExpressionKind _kind;
    private readonly IReadOnlyCollection<MethodInfo> _allowedMethods;
    private readonly HashSet<Expression> _readsEntity;

    private PortableExpressionValidator(
        LambdaExpression lambda,
        PortableExpressionKind kind,
        IReadOnlyCollection<MethodInfo>? allowedMethods)
    {
        _lambda = lambda;
        _kind = kind;
        _allowedMethods = allowedMethods ?? [];
        _readsEntity = EntityReads.Of(lambda);
    }

    private bool IsSelector => _kind == PortableExpressionKind.Selector;

    public static void Validate(
        LambdaExpression lambda,
        PortableExpressionKind kind,
        IReadOnlyCollection<MethodInfo>? allowedMethods)
    {
        var validator = new PortableExpressionValidator(lambda, kind, allowedMethods);

        if (kind == PortableExpressionKind.SortKey)
            validator.CheckSortKey();
        else
            validator.Check(lambda.Body);
    }

    private void CheckSortKey()
    {
        if (_lambda.Parameters.Count != 1)
            throw Reject(_lambda.Body, $"belongs to a lambda with {_lambda.Parameters.Count} parameters; a sort key takes the entity only");

        var body = StripConversions(_lambda.Body);

        if (body is not MemberExpression { Member: PropertyInfo or FieldInfo } member || member.Expression != _lambda.Parameters[0])
            throw Reject(_lambda.Body, "is not a direct property access on the entity, such as e => e.Name");

        if (IsNavigation(member.Type))
            throw Reject(member, "is a related entity, which a sort key cannot be; sort on one of its keys instead");

        // Numbers, strings, dates, enums, Guids and other single values: not an owned object or a collection.
        if (member.Type != typeof(string) && !member.Type.IsValueType)
            throw Reject(member, "is not a single value, which a sort key must be; sort on one of its properties instead");
    }

    private void Check(Expression? node)
    {
        if (node is null || !_readsEntity.Contains(node))
            return;

        switch (node)
        {
            case ParameterExpression when IsSelector:
                return;

            case MemberExpression member:
                CheckMember(member);
                return;

            case BinaryExpression binary when IsComparison(binary.NodeType) || IsLogical(binary.NodeType):
            case BinaryExpression { NodeType: ExpressionType.Coalesce } when IsSelector:
            case BinaryExpression when IsSelector && IsArithmetic(node.NodeType):
                var operands = (BinaryExpression)node;
                Check(operands.Left);
                Check(operands.Right);
                return;

            case UnaryExpression { NodeType: ExpressionType.Not } not when not.Type == typeof(bool) || not.Type == typeof(bool?):
            case UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked }:
            case UnaryExpression { NodeType: ExpressionType.Negate or ExpressionType.NegateChecked or ExpressionType.UnaryPlus }
                when IsSelector:
                Check(((UnaryExpression)node).Operand);
                return;

            case MethodCallExpression call:
                CheckCall(call);
                return;

            case ConditionalExpression conditional when IsSelector:
                Check(conditional.Test);
                Check(conditional.IfTrue);
                Check(conditional.IfFalse);
                return;

            case NewExpression creation when IsSelector:
                CheckAll(creation.Arguments);
                return;

            case MemberInitExpression initializer when IsSelector:
                CheckInitializer(initializer);
                return;

            case NewArrayExpression { NodeType: ExpressionType.NewArrayInit } array when IsSelector:
                CheckAll(array.Expressions);
                return;

            default:
                throw Reject(node, Unsupported(node));
        }
    }

    private void CheckAll(IEnumerable<Expression> nodes)
    {
        foreach (var node in nodes)
            Check(node);
    }

    private void CheckMember(MemberExpression member)
    {
        if (!IsSelector && IsNavigation(member.Type))
            throw Reject(member, "navigates to another entity, which a condition cannot do; filter on a key instead");

        // The entity itself is a member's target, never a value of its own in a condition.
        if (member.Expression is ParameterExpression)
            return;

        Check(member.Expression);
    }

    private void CheckInitializer(MemberInitExpression initializer)
    {
        CheckAll(initializer.NewExpression.Arguments);

        foreach (var binding in initializer.Bindings)
        {
            if (binding is not MemberAssignment assignment)
                throw Reject(initializer, $"initializes '{binding.Member.Name}' with a nested collection or member initializer");

            Check(assignment.Expression);
        }
    }

    private void CheckCall(MethodCallExpression call)
    {
        var method = call.Method;

        if (IsAllowed(method))
        {
            // The provider translates the method, so it may take the entity itself.
            IEnumerable<Expression> operands = call.Object is null ? call.Arguments : [call.Object, .. call.Arguments];

            foreach (var operand in operands)
            {
                if (operand is not ParameterExpression parameter || !_lambda.Parameters.Contains(parameter))
                    Check(operand);
            }

            return;
        }

        if (IsStringMatch(method))
        {
            if (_readsEntity.Contains(call.Arguments[0]))
                throw Reject(call, $"passes the entity to string.{method.Name}, which matches only a value argument");

            Check(call.Object);
            return;
        }

        if (method == StringCompare || IsCompareTo(method) || IsEquals(method))
        {
            Check(call.Object);
            CheckAll(call.Arguments);
            return;
        }

        if (TryGetValueCollectionContains(call, out var collection, out var value))
        {
            if (_readsEntity.Contains(collection))
                throw Reject(call, "calls Contains on a collection read from the entity; Contains works on an in-memory collection of values");

            Check(value);
            return;
        }

        if (IsSelector && method.DeclaringType == typeof(string) && method.Name == nameof(string.Concat))
        {
            CheckAll(call.Arguments);
            return;
        }

        throw Reject(
            call,
            $"calls {method.DeclaringType?.Name}.{method.Name}, which providers are not required to translate");
    }

    private bool IsAllowed(MethodInfo method) =>
        _allowedMethods.Contains(method)
        || (method.IsGenericMethod && _allowedMethods.Contains(method.GetGenericMethodDefinition()));

    private static bool IsStringMatch(MethodInfo method) =>
        method.DeclaringType == typeof(string)
        && !method.IsStatic
        && StringMatchMethods.Contains(method.Name)
        && method.GetParameters() is [{ ParameterType: var type }]
        && type == typeof(string);

    /// <summary>An instance <c>Equals</c> with one argument: an equality comparison, as the id reads emit it.</summary>
    private static bool IsEquals(MethodInfo method) =>
        !method.IsStatic
        && method.Name == nameof(Equals)
        && method.ReturnType == typeof(bool)
        && method.GetParameters().Length == 1;

    /// <summary>
    /// A <c>CompareTo</c> that implements <see cref="IComparable{T}"/> or <see cref="IComparable"/>, as keyset reads
    /// emit for values without comparison operators; not any method that happens to have the name.
    /// </summary>
    private static bool IsCompareTo(MethodInfo method)
    {
        if (method.IsStatic
            || method.Name != nameof(IComparable.CompareTo)
            || method.ReturnType != typeof(int)
            || method.GetParameters() is not [{ ParameterType: var parameterType }]
            || parameterType.IsByRef
            || parameterType.IsPointer
            || method.DeclaringType is not { } type)
        {
            return false;
        }

        Type[] contracts = [typeof(IComparable<>).MakeGenericType(parameterType), typeof(IComparable)];

        return contracts.Any(contract =>
            contract.IsAssignableFrom(type)
            && (type.IsInterface
                ? type == contract
                : type.GetInterfaceMap(contract).TargetMethods.Contains(method)));
    }

    /// <summary>
    /// Recognizes <c>values.Contains(value)</c> in its three shapes: <c>Enumerable.Contains(values, value)</c>,
    /// <c>MemoryExtensions.Contains(span, value)</c> (what C# 14 binds an array's <c>Contains</c> to), and an
    /// instance <c>Contains</c> on a collection such as <see cref="List{T}"/>.
    /// </summary>
    private static bool TryGetValueCollectionContains(MethodCallExpression call, out Expression collection, out Expression value)
    {
        var method = call.Method;
        collection = value = null!;

        if (method.Name != nameof(Enumerable.Contains))
            return false;

        if (method.IsStatic
            && (method.DeclaringType == typeof(Enumerable) || method.DeclaringType == typeof(MemoryExtensions))
            && call.Arguments.Count == 2)
        {
            (collection, value) = (call.Arguments[0], call.Arguments[1]);
            return true;
        }

        if (!method.IsStatic
            && call.Object is not null
            && call.Object.Type != typeof(string)
            && typeof(IEnumerable).IsAssignableFrom(call.Object.Type)
            && call.Arguments.Count == 1)
        {
            (collection, value) = (call.Object, call.Arguments[0]);
            return true;
        }

        return false;
    }

    private string Unsupported(Expression node) => node switch
    {
        ParameterExpression => "compares the entity itself; compare one of its properties instead",
        _ when !IsSelector && (node is NewExpression or MemberInitExpression or NewArrayExpression) =>
            "creates an object, which only a selector can do",
        _ => $"is a {node.NodeType} expression, which providers are not required to translate",
    };

    private NotSupportedException Reject(Expression node, string reason)
    {
        var what = _kind switch
        {
            PortableExpressionKind.Condition => "condition",
            PortableExpressionKind.SortKey => "sort key",
            _ => "selector",
        };

        return new NotSupportedException(
            $"The {what} '{_lambda}' is not portable: '{node}' {reason}. Providers are only required to translate " +
            "the expressions listed on RapidRepo.Repositories.PortableExpressions (see 'Writing a provider' in the " +
            "RapidRepo docs).");
    }

    private static Expression StripConversions(Expression node)
    {
        while (node is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked } conversion)
            node = conversion.Operand;

        return node;
    }

    private static bool IsComparison(ExpressionType type) => type
        is ExpressionType.Equal
        or ExpressionType.NotEqual
        or ExpressionType.LessThan
        or ExpressionType.LessThanOrEqual
        or ExpressionType.GreaterThan
        or ExpressionType.GreaterThanOrEqual;

    private static bool IsLogical(ExpressionType type) => type is ExpressionType.AndAlso or ExpressionType.OrElse;

    private static bool IsArithmetic(ExpressionType type) => type
        is ExpressionType.Add
        or ExpressionType.AddChecked
        or ExpressionType.Subtract
        or ExpressionType.SubtractChecked
        or ExpressionType.Multiply
        or ExpressionType.MultiplyChecked
        or ExpressionType.Divide
        or ExpressionType.Modulo;

    /// <summary>Whether <paramref name="type"/> is an entity, or a collection of entities.</summary>
    private static bool IsNavigation(Type type) =>
        EntityTypes.IsEntity(type)
        || (type != typeof(string) && EntityTypes.ElementType(type) is { } element && EntityTypes.IsEntity(element));

    /// <summary>Finds the nodes of a lambda that read its parameters, directly or through a child.</summary>
    private sealed class EntityReads : ExpressionVisitor
    {
        private readonly HashSet<ParameterExpression> _parameters;
        private readonly HashSet<Expression> _reads = new(ReferenceEqualityComparer.Instance);
        private bool _found;

        private EntityReads(IEnumerable<ParameterExpression> parameters) => _parameters = [.. parameters];

        public static HashSet<Expression> Of(LambdaExpression lambda)
        {
            var visitor = new EntityReads(lambda.Parameters);
            visitor.Visit(lambda.Body);
            return visitor._reads;
        }

        public override Expression? Visit(Expression? node)
        {
            if (node is null)
                return null;

            var foundBefore = _found;
            _found = false;

            base.Visit(node);

            if (node is ParameterExpression parameter && _parameters.Contains(parameter))
                _found = true;

            if (_found)
                _reads.Add(node);

            _found |= foundBefore;
            return node;
        }
    }
}

/// <summary>Recognizes entity types: classes derived from <see cref="BaseEntity{TId}"/>.</summary>
internal static class EntityTypes
{
    public static bool IsEntity(Type type)
    {
        for (var current = type; current is not null && current != typeof(object); current = current.BaseType)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(BaseEntity<>))
                return true;
        }

        return false;
    }

    /// <summary>The element type of a generic collection type, or <see langword="null"/> when it is not one.</summary>
    public static Type? ElementType(Type type)
    {
        if (type.IsArray)
            return type.GetElementType();

        var enumerable = type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEnumerable<>)
            ? type
            : type.GetInterfaces().FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>));

        return enumerable?.GetGenericArguments()[0];
    }
}
