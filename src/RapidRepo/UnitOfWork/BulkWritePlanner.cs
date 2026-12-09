using RapidRepo.Auditing;
using RapidRepo.Entities;
using RapidRepo.Entities.Interfaces;
using RapidRepo.Repositories;
using RapidRepo.Tenancy;
using System.Linq.Expressions;
using System.Reflection;

namespace RapidRepo.UnitOfWork;

/// <summary>
/// Turns the bulk write calls of <see cref="UnitOfWorkBase{TUserKey}"/> into plans that apply the commit rules:
/// soft-deleted rows are skipped or reached as the operation needs, the audit columns come from
/// <see cref="AuditRules"/>, versioned rows get <c>Version + 1</c>, and tenant entities are limited to the current
/// tenant, failing closed without one, except in a host scope.
/// </summary>
internal sealed class BulkWritePlanner<TUserKey>(AuditStamper<TUserKey> auditor, Func<TenantCommitGuard> createTenantGuard)
    where TUserKey : struct
{
    public BulkUpdatePlan<TEntity> Update<TEntity>(
        Expression<Func<TEntity, bool>> condition,
        UpdateSetters<TEntity> setters,
        TUserKey? userId)
        where TEntity : class
    {
        if (setters.Assignments.Count == 0)
            throw new ArgumentException("A bulk update must set at least one property.", nameof(setters));

        var scope = new Scope<TEntity>(condition);
        scope.SkipDeleted();
        scope.LimitToTenant(createTenantGuard, "bulk update");

        return scope.ToUpdate(includeDeleted: false, [.. setters.Assignments, .. Stamps<TEntity>(scope.Entity, EntityChangeKind.Modified, userId)]);
    }

    public BulkWritePlan<TEntity> Delete<TEntity>(Expression<Func<TEntity, bool>> condition, TUserKey? userId)
        where TEntity : class
    {
        if (!EntityTraits<TEntity>.SupportsSoftDelete)
            return HardDelete(condition, includeDeleted: false);

        var scope = new Scope<TEntity>(condition);
        scope.SkipDeleted();
        scope.LimitToTenant(createTenantGuard, "bulk delete");

        return scope.ToUpdate(includeDeleted: false, Stamps<TEntity>(scope.Entity, EntityChangeKind.SoftDeleted, userId));
    }

    public BulkDeletePlan<TEntity> HardDelete<TEntity>(Expression<Func<TEntity, bool>> condition, bool includeDeleted)
        where TEntity : class
    {
        var scope = new Scope<TEntity>(condition);
        var reachesDeleted = includeDeleted && EntityTraits<TEntity>.SupportsSoftDelete;

        if (!reachesDeleted)
            scope.SkipDeleted();

        scope.LimitToTenant(createTenantGuard, "bulk delete");
        return new BulkDeletePlan<TEntity>(scope.Condition, reachesDeleted);
    }

    public BulkUpdatePlan<TEntity> Restore<TEntity>(Expression<Func<TEntity, bool>> condition, TUserKey? userId)
        where TEntity : class
    {
        if (!EntityTraits<TEntity>.SupportsSoftDelete)
        {
            throw new InvalidOperationException(
                $"'ExecuteRestore' requires '{typeof(TEntity).Name}' to implement '{nameof(IDeletableEntity)}'. " +
                "Entities without soft delete are removed permanently and cannot be restored.");
        }

        var scope = new Scope<TEntity>(condition);
        scope.OnlyDeleted();
        scope.LimitToTenant(createTenantGuard, "bulk restore");

        return scope.ToUpdate(includeDeleted: true, Stamps<TEntity>(scope.Entity, EntityChangeKind.Restored, userId));
    }

    /// <summary>
    /// The assignments the rules add for <paramref name="kind"/>: the audit columns of <see cref="AuditRules"/>, then
    /// the version increment. One timestamp for the whole call, and the user is resolved only when a user column is set,
    /// so strict mode applies exactly as at commit.
    /// </summary>
    private List<PropertyAssignment<TEntity>> Stamps<TEntity>(ParameterExpression entity, EntityChangeKind kind, TUserKey? userId)
        where TEntity : class
    {
        var type = typeof(TEntity);
        var columns = AuditRules.For(kind);
        var utcNow = (DateTime?)auditor.UtcNow;
        var stamps = new List<PropertyAssignment<TEntity>>();
        TUserKey? user = null;

        void Assign(string name, Expression value) =>
            stamps.Add(PropertyAssignment<TEntity>.Create(EntityProperty(type, name), entity, value));

        void AssignValue(string name, object? value) =>
            Assign(name, CapturedValue.Of(value, EntityProperty(type, name).PropertyType));

        object User() => user ??= auditor.ResolveUser(userId);

        if (columns.HasFlag(AuditColumns.Modified))
        {
            if (typeof(IAuditableEntity).IsAssignableFrom(type))
                AssignValue(nameof(IAuditableEntity.ModifiedAt), utcNow);

            if (typeof(IAuditableEntity<TUserKey>).IsAssignableFrom(type))
                AssignValue(nameof(IAuditableEntity<TUserKey>.ModifiedBy), User());
        }

        if (columns.HasFlag(AuditColumns.Deleted))
        {
            AssignValue(nameof(IDeletableEntity.DeletedAt), utcNow);

            if (typeof(IDeletableEntity<TUserKey>).IsAssignableFrom(type))
                AssignValue(nameof(IDeletableEntity<TUserKey>.DeletedBy), User());
        }

        if (columns.HasFlag(AuditColumns.ClearDeleted))
        {
            AssignValue(nameof(IDeletableEntity.DeletedAt), null);

            // Every DeletedBy, whatever its user key type, as Restore clears it.
            if (EntityTraits<TEntity>.TracksDeletedBy)
                AssignValue(nameof(IDeletableEntity<TUserKey>.DeletedBy), null);
        }

        if (typeof(IVersionedEntity).IsAssignableFrom(type))
        {
            var version = Expression.Property(entity, EntityProperty(type, nameof(IVersionedEntity.Version)));
            Assign(nameof(IVersionedEntity.Version), Expression.Add(version, Expression.Constant(1L)));
        }

        return stamps;
    }

    private static PropertyInfo EntityProperty(Type entityType, string name) =>
        entityType.GetProperty(name, BindingFlags.Public | BindingFlags.Instance)
        ?? throw new InvalidOperationException(
            $"'{entityType.Name}' has no public property '{name}'. A bulk write sets the columns RapidRepo manages " +
            "through the entity's own properties, so implement the RapidRepo entity interfaces implicitly.");

    /// <summary>The condition of one bulk write, built from the caller's and the rules' parts.</summary>
    private sealed class Scope<TEntity>
        where TEntity : class
    {
        private Expression _body;

        public Scope(Expression<Func<TEntity, bool>> condition)
        {
            Entity = condition.Parameters[0];
            _body = condition.Body;
        }

        public ParameterExpression Entity { get; }

        public Expression<Func<TEntity, bool>> Condition => Expression.Lambda<Func<TEntity, bool>>(_body, Entity);

        public void SkipDeleted()
        {
            if (EntityTraits<TEntity>.SupportsSoftDelete)
                And(Expression.Equal(DeletedAt(), Expression.Constant(null, typeof(DateTime?))));
        }

        public void OnlyDeleted() =>
            And(Expression.NotEqual(DeletedAt(), Expression.Constant(null, typeof(DateTime?))));

        /// <summary>
        /// Limits the write to the current tenant's rows, or throws without a current tenant. In a host scope every
        /// tenant's rows are written, as a commit there may.
        /// </summary>
        public void LimitToTenant(Func<TenantCommitGuard> createGuard, string operation)
        {
            if (TenantTraits.GetTenantKeyPropertyName(typeof(TEntity)) is not { } keyName)
                return;

            var guard = createGuard();
            if (guard.IsHostScope)
                return;

            var tenant = guard.RequireCurrentTenant(typeof(TEntity), operation);
            var key = EntityProperty(typeof(TEntity), keyName);

            And(Expression.Equal(Expression.Property(Entity, key), CapturedValue.Of(tenant, key.PropertyType)));
        }

        public BulkUpdatePlan<TEntity> ToUpdate(bool includeDeleted, IReadOnlyList<PropertyAssignment<TEntity>> assignments) =>
            new(Condition, includeDeleted, assignments);

        private MemberExpression DeletedAt() =>
            Expression.Property(Entity, EntityProperty(typeof(TEntity), nameof(IDeletableEntity.DeletedAt)));

        private void And(Expression predicate) => _body = Expression.AndAlso(_body, predicate);
    }
}
