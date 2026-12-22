using RapidRepo.Internal;
using RapidRepo.Repositories;
using System.Linq.Expressions;

namespace RapidRepo.Testing.Internal;

/// <summary>
/// Applies the store's strict modes to a read before it runs: what a real provider couldn't translate, and what this
/// store can't answer because it keeps rows only, throws <see cref="NotSupportedException"/>.
/// </summary>
internal sealed class QueryRules(InMemoryStoreOptions options)
{
    /// <summary>Checks the criteria, order and options of a read.</summary>
    public void CheckRead<TEntity>(Specification<TEntity>? specification, ReadOptions? readOptions)
        where TEntity : class
    {
        if (options.StrictSelectors && readOptions is ReadOptions<TEntity> { Includes: not null })
            throw RelatedDataNotSupported($"The read of {typeof(TEntity).Name} asks for related data through Includes");

        if (!options.StrictConditions || specification is null)
            return;

        if (specification.Criteria is { } criteria)
            PortableExpressions.EnsureCondition(criteria, options.AllowedMethods);

        foreach (var key in specification.Order?.Keys ?? [])
            PortableExpressions.EnsureSortKey(key.Key);
    }

    /// <summary>Checks a projection or an aggregate's selector.</summary>
    /// <summary>
    /// Checks a bulk write as a read: its condition as a read's criteria, and each computed value as a selector.
    /// </summary>
    public void CheckBulkWrite<TEntity>(UnitOfWork.BulkWritePlan<TEntity> plan)
        where TEntity : class
    {
        if (options.StrictConditions)
            PortableExpressions.EnsureCondition(plan.Condition, options.AllowedMethods);

        if (plan is UnitOfWork.BulkUpdatePlan<TEntity> update)
        {
            foreach (var assignment in update.Assignments)
                CheckSelector(assignment.ValueExpression);
        }
    }

    public void CheckSelector(LambdaExpression selector)
    {
        if (!options.StrictSelectors)
            return;

        PortableExpressions.EnsureSelector(selector, options.AllowedMethods);

        if (NavigationFinder.Find(selector) is { } navigation)
            throw RelatedDataNotSupported($"The selector '{selector}' reads '{navigation}', a related entity");
    }

    private static NotSupportedException RelatedDataNotSupported(string what) => new(
        $"{what}, which RapidRepo.Testing can't load: the in-memory store keeps rows, not relationships, so the " +
        "related entities would be missing rather than loaded. Read the related entities through their own " +
        "repository, or set InMemoryStoreOptions.StrictSelectors to false to ignore Includes.");

    /// <summary>Finds a member access that reads another entity, or a collection of them, from the lambda's entity.</summary>
    private sealed class NavigationFinder : ExpressionVisitor
    {
        private MemberExpression? _found;

        public static MemberExpression? Find(LambdaExpression lambda)
        {
            var finder = new NavigationFinder();
            finder.Visit(lambda.Body);
            return finder._found;
        }

        protected override Expression VisitMember(MemberExpression node)
        {
            if (_found is null && EntityTypes.IsNavigation(node.Type) && ReadsParameter(node.Expression))
                _found = node;

            return base.VisitMember(node);
        }

        /// <summary>Whether a member chain starts at a lambda parameter rather than at a captured value.</summary>
        private static bool ReadsParameter(Expression? node)
        {
            while (node is MemberExpression or UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.TypeAs })
                node = node is MemberExpression member ? member.Expression : ((UnaryExpression)node).Operand;

            return node is ParameterExpression;
        }
    }
}

/// <summary>
/// Rewrites <c>s.StartsWith(x)</c>, <c>s.EndsWith(x)</c> and <c>s.Contains(x)</c> to <c>s != null &amp;&amp; …</c>,
/// so a <see langword="null"/> string never matches, as in SQL, instead of throwing
/// <see cref="NullReferenceException"/>.
/// </summary>
internal sealed class NullSafeStrings : ExpressionVisitor
{
    private static readonly NullSafeStrings Instance = new();

    public static Expression Rewrite(Expression expression) => Instance.Visit(expression);

    protected override Expression VisitMethodCall(MethodCallExpression node)
    {
        var visited = (MethodCallExpression)base.VisitMethodCall(node);

        if (visited.Object is null or ConstantExpression
            || visited.Method.DeclaringType != typeof(string)
            || visited.Type != typeof(bool)
            || visited.Method.Name is not (nameof(string.StartsWith) or nameof(string.EndsWith) or nameof(string.Contains)))
        {
            return visited;
        }

        return Expression.AndAlso(Expression.NotEqual(visited.Object, Expression.Constant(null, typeof(string))), visited);
    }
}
