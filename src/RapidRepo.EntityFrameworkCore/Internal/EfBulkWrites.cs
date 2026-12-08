using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using RapidRepo.UnitOfWork;
using System.Linq.Expressions;

namespace RapidRepo.EntityFrameworkCore.Internal;

/// <summary>
/// Translates the bulk write plans of <see cref="UnitOfWorkBase{TUserKey}"/> to EF Core's <c>ExecuteUpdate</c> and
/// <c>ExecuteDelete</c>. The plans already hold every rule; this only picks the filters and maps the assignments.
/// </summary>
internal static class EfBulkWrites
{
    /// <summary>
    /// The rows a plan writes: the entity set, with only the soft-delete filter lifted when the plan reaches deleted
    /// rows, so the tenant filter always stays, filtered by the plan's condition.
    /// </summary>
    public static IQueryable<TEntity> Rows<TEntity>(DbContext context, BulkWritePlan<TEntity> plan)
        where TEntity : class
    {
        // The plan already failed closed without a tenant; this also validates the context's tenancy configuration.
        IQueryableExtensions.EnsureTenantReadAllowed<TEntity>(context, ignoresAllFilters: false);

        IQueryable<TEntity> rows = context.Set<TEntity>();

        if (plan.IncludeDeleted)
            rows = rows.IgnoreSoftDeleteFilter(context.Model);

        return rows.Where(plan.Condition);
    }

    /// <summary>The plan's assignments as EF Core setters.</summary>
    public static Action<UpdateSettersBuilder<TEntity>> Setters<TEntity>(BulkUpdatePlan<TEntity> plan)
        where TEntity : class =>
        builder =>
        {
            var visitor = new SetterVisitor<TEntity>(builder);

            foreach (var assignment in plan.Assignments)
                assignment.Accept(visitor);
        };

    private sealed class SetterVisitor<TEntity>(UpdateSettersBuilder<TEntity> builder) : IPropertyAssignmentVisitor<TEntity>
        where TEntity : class
    {
        public void Visit<TProperty>(Expression<Func<TEntity, TProperty>> property, Expression<Func<TEntity, TProperty>> value) =>
            builder.SetProperty(property, value);
    }
}
