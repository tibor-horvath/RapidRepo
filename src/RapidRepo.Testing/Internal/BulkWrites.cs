using RapidRepo.UnitOfWork;
using System.Linq.Expressions;
using System.Reflection;

namespace RapidRepo.Testing.Internal;

/// <summary>
/// Compiles the bulk write plans of <see cref="UnitOfWorkBase{TUserKey}"/> to run against stored rows, with the same
/// semantics as reads: captured values evaluated once, and string matches that never match <see langword="null"/>.
/// Compiled before the store is locked, since evaluating captured values may run application code.
/// </summary>
internal static class BulkWrites
{
    public static Func<TEntity, bool> Predicate<TEntity>(BulkWritePlan<TEntity> plan)
        where TEntity : class =>
        Runnable(plan.Condition).Compile();

    /// <summary>
    /// The plan's assignments as one action that reads every value from the stored row and writes it to its copy, as
    /// a database evaluates every <c>SET</c> against the row before the update.
    /// </summary>
    public static Action<TEntity, TEntity> Setters<TEntity>(BulkUpdatePlan<TEntity> plan)
        where TEntity : class
    {
        var visitor = new SetterCompiler<TEntity>();

        foreach (var assignment in plan.Assignments)
            assignment.Accept(visitor);

        var setters = visitor.Setters;

        return (stored, updated) =>
        {
            var values = setters.Select(s => s.Read(stored)).ToList();

            for (var i = 0; i < setters.Count; i++)
                setters[i].Property.SetValue(updated, values[i]);
        };
    }

    private static Expression<T> Runnable<T>(Expression<T> lambda) =>
        (Expression<T>)NullSafeStrings.Rewrite(CapturedValues.Evaluate(lambda));

    private sealed class SetterCompiler<TEntity> : IPropertyAssignmentVisitor<TEntity>
        where TEntity : class
    {
        public List<(PropertyInfo Property, Func<TEntity, object?> Read)> Setters { get; } = [];

        public void Visit<TProperty>(Expression<Func<TEntity, TProperty>> property, Expression<Func<TEntity, TProperty>> value)
        {
            var read = Runnable(value).Compile();
            Setters.Add(((PropertyInfo)((MemberExpression)property.Body).Member, row => read(row)));
        }
    }
}
