using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using RapidRepo.Tenancy;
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

    /// <summary>
    /// Refuses an update that would make rows refer to another tenant's row, as a commit does, before anything is
    /// written. A reference whose new value can't be checked first, because it is computed from each row or sets only
    /// part of a composite key, is refused too. Nothing is checked in a host scope.
    /// </summary>
    public static async Task VerifyReferencesAsync<TEntity>(
        DbContext context,
        BulkUpdatePlan<TEntity> plan,
        Func<TenantCommitGuard> createGuard,
        bool async,
        CancellationToken cancellationToken)
        where TEntity : class
    {
        if (context.Model.FindEntityType(typeof(TEntity)) is not { } entityType)
            return;

        var assigned = plan.Assignments.ToDictionary(a => a.Property.Name);
        TenantCommitGuard? guard = null;

        foreach (var foreignKey in TenantReferenceVerifier.GetForeignKeys(entityType))
        {
            var set = foreignKey.Properties.Where(p => assigned.ContainsKey(p.Name)).ToList();
            if (set.Count == 0)
                continue;

            guard ??= createGuard();
            if (guard.IsHostScope)
                return;

            var principalType = foreignKey.PrincipalEntityType.ClrType;
            var names = foreignKey.Properties.Select(p => p.Name).ToList();
            var values = new object?[foreignKey.Properties.Count];

            for (var i = 0; i < values.Length; i++)
            {
                if (!assigned.TryGetValue(foreignKey.Properties[i].Name, out var assignment) || !assignment.TryGetValue(out values[i]))
                    guard.RejectUnverifiableBulkReference(typeof(TEntity), principalType, names);
            }

            // A null reference refers to no row.
            if (values.Any(v => v is null))
                continue;

            var root = foreignKey.PrincipalKey.DeclaringEntityType.GetRootType();
            var current = guard.RequireCurrentTenant(root.ClrType);

            var foreign = await StoredTenantQuery.QueryAsync(
                context, root, foreignKey.PrincipalKey.Properties, [new KeyValues(values)], otherThanTenant: current, async, cancellationToken);

            if (foreign.Count > 0)
                guard.VerifyBulkReference(typeof(TEntity), principalType, names, foreign[0].TenantId);
        }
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
