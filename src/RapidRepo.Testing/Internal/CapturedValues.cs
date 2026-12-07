using System.Linq.Expressions;

namespace RapidRepo.Testing.Internal;

/// <summary>
/// Evaluates the parts of a query's lambdas that don't read a lambda parameter, once, before the query runs, as a
/// database provider does when it turns them into query parameters. Run as LINQ to objects, they would otherwise be
/// evaluated once per row.
/// </summary>
/// <remarks>
/// A condition whose captured left side decides <c>&amp;&amp;</c>, <c>||</c> or <c>?:</c> skips the other side, so
/// <c>e =&gt; filter == null || e.Rank &gt; filter.Min</c> never reads <c>filter.Min</c> when there is no filter.
/// </remarks>
internal sealed class CapturedValues : ExpressionVisitor
{
    private static readonly CapturedValues Outer = new();

    private CapturedValues()
    {
    }

    /// <summary>The query with the captured values in its lambdas replaced by constants.</summary>
    public static Expression Evaluate(Expression query) => Outer.Visit(query);

    protected override Expression VisitLambda<T>(Expression<T> node) =>
        node.Update(new Evaluator(ParameterFree.Of(node.Body)).Visit(node.Body)!, node.Parameters);

    /// <summary>Replaces each largest parameter-free part of a lambda body with its value.</summary>
    private sealed class Evaluator(HashSet<Expression> parameterFree) : ExpressionVisitor
    {
        public override Expression? Visit(Expression? node)
        {
            if (node is null || !parameterFree.Contains(node) || !CanEvaluate(node))
                return base.Visit(node);

            return Expression.Constant(Expression.Lambda(node).Compile().DynamicInvoke(), node.Type);
        }

        protected override Expression VisitBinary(BinaryExpression node)
        {
            if (node.NodeType is ExpressionType.AndAlso or ExpressionType.OrElse
                && parameterFree.Contains(node.Left)
                && node.Left.Type == typeof(bool)
                && Visit(node.Left) is ConstantExpression { Value: bool left })
            {
                var decides = node.NodeType == ExpressionType.OrElse ? left : !left;
                return decides ? Expression.Constant(left) : Visit(node.Right)!;
            }

            return base.VisitBinary(node);
        }

        protected override Expression VisitConditional(ConditionalExpression node)
        {
            if (parameterFree.Contains(node.Test) && Visit(node.Test) is ConstantExpression { Value: bool test })
                return Visit(test ? node.IfTrue : node.IfFalse)!;

            return base.VisitConditional(node);
        }

        private static bool CanEvaluate(Expression node) =>
            node is not (ConstantExpression or LambdaExpression or UnaryExpression { NodeType: ExpressionType.Quote })
            && node.Type != typeof(void)
            && !node.Type.IsByRefLike
            && !typeof(IQueryable).IsAssignableFrom(node.Type);
    }

    /// <summary>Finds the nodes of an expression that read no parameter, of any lambda.</summary>
    private sealed class ParameterFree : ExpressionVisitor
    {
        private readonly HashSet<Expression> _free = new(ReferenceEqualityComparer.Instance);
        private bool _readsParameter;

        public static HashSet<Expression> Of(Expression body)
        {
            var finder = new ParameterFree();
            finder.Visit(body);
            return finder._free;
        }

        public override Expression? Visit(Expression? node)
        {
            if (node is null)
                return null;

            var outer = _readsParameter;
            _readsParameter = false;

            base.Visit(node);

            if (node is ParameterExpression)
                _readsParameter = true;

            if (!_readsParameter)
                _free.Add(node);

            _readsParameter |= outer;
            return node;
        }
    }
}
