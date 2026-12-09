using System.Linq.Expressions;

namespace RapidRepo.Repositories;

/// <summary>
/// Moves the body of a lambda onto another parameter, so lambdas combine into one expression tree without
/// <see cref="Expression.Invoke(Expression, Expression[])"/> nodes that providers can't translate.
/// </summary>
internal sealed class ParameterRebinder(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
{
    /// <summary>
    /// Gets the body of <paramref name="lambda"/>, with its single parameter replaced by <paramref name="parameter"/>.
    /// </summary>
    public static Expression Rebind(LambdaExpression lambda, ParameterExpression parameter) =>
        lambda.Parameters[0] == parameter
            ? lambda.Body
            : new ParameterRebinder(lambda.Parameters[0], parameter).Visit(lambda.Body);

    /// <inheritdoc />
    protected override Expression VisitParameter(ParameterExpression node) =>
        node == from ? to : base.VisitParameter(node);
}

/// <summary>
/// A value a LINQ provider sends as a query parameter. Providers such as EF Core parameterize a member read from a
/// captured object, the way a lambda's closure looks, but inline a <see cref="ConstantExpression"/> as a literal,
/// which compiles a new query for every distinct value.
/// </summary>
internal static class CapturedValue
{
    /// <summary>
    /// Gets an expression that reads <paramref name="value"/> as a captured variable of type <paramref name="type"/>.
    /// </summary>
    public static MemberExpression Of(object? value, Type type)
    {
        var holder = Activator.CreateInstance(typeof(Holder<>).MakeGenericType(type), value)!;

        return Expression.Property(Expression.Constant(holder), nameof(Holder<object>.Value));
    }

    /// <summary>Reads the value <paramref name="expression"/> holds, when <see cref="Of"/> built it.</summary>
    public static bool TryRead(Expression expression, out object? value)
    {
        if (expression is MemberExpression { Expression: ConstantExpression { Value: IHolder holder } })
        {
            value = holder.Value;
            return true;
        }

        value = null;
        return false;
    }

    private interface IHolder
    {
        object? Value { get; }
    }

    private sealed class Holder<T>(T value) : IHolder
    {
        public T Value { get; } = value;

        object? IHolder.Value => Value;
    }
}
