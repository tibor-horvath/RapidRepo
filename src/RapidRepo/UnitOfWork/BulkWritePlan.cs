using System.Linq.Expressions;

namespace RapidRepo.UnitOfWork;

/// <summary>
/// A set-based write that <see cref="UnitOfWorkBase{TUserKey}"/> has already run through the commit rules (soft
/// delete, auditing, versioning, tenancy), for a provider to translate and run in one statement.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Condition"/> is complete: it holds the caller's condition and the rules' own, such as
/// <c>DeletedAt == null</c> or the current tenant. A provider must not add soft-delete conditions of its own, and
/// must keep its tenant filter, if it has one.
/// </para>
/// <para>
/// A provider whose reads hide soft-deleted rows by default must lift that, and only that, when
/// <see cref="IncludeDeleted"/> is set.
/// </para>
/// </remarks>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
public abstract class BulkWritePlan<TEntity>
    where TEntity : class
{
    private protected BulkWritePlan(Expression<Func<TEntity, bool>> condition, bool includeDeleted)
    {
        Condition = condition;
        IncludeDeleted = includeDeleted;
    }

    /// <summary>Gets the rows to write: the caller's condition and the rules' conditions together.</summary>
    public Expression<Func<TEntity, bool>> Condition { get; }

    /// <summary>
    /// Gets a value indicating whether soft-deleted rows must be reachable, so a provider must lift its soft-delete
    /// filter. <see cref="Condition"/> still decides which of them are written.
    /// </summary>
    public bool IncludeDeleted { get; }
}

/// <summary>
/// A set-based update: <c>UPDATE … SET <see cref="Assignments"/> WHERE <see cref="BulkWritePlan{TEntity}.Condition"/></c>.
/// Used for <c>ExecuteUpdate</c>, and for the soft delete and restore of <c>ExecuteDelete</c> and <c>ExecuteRestore</c>.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
public sealed class BulkUpdatePlan<TEntity> : BulkWritePlan<TEntity>
    where TEntity : class
{
    internal BulkUpdatePlan(
        Expression<Func<TEntity, bool>> condition,
        bool includeDeleted,
        IReadOnlyList<PropertyAssignment<TEntity>> assignments)
        : base(condition, includeDeleted)
    {
        Assignments = assignments;
    }

    /// <summary>
    /// Gets the assignments: the caller's, then the audit columns and the version increment the rules add. Each
    /// property appears once.
    /// </summary>
    public IReadOnlyList<PropertyAssignment<TEntity>> Assignments { get; }
}

/// <summary>
/// A set-based physical delete: <c>DELETE … WHERE <see cref="BulkWritePlan{TEntity}.Condition"/></c>. Used for
/// <c>ExecuteHardDelete</c>, and for <c>ExecuteDelete</c> on entities without soft delete.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
public sealed class BulkDeletePlan<TEntity> : BulkWritePlan<TEntity>
    where TEntity : class
{
    internal BulkDeletePlan(Expression<Func<TEntity, bool>> condition, bool includeDeleted)
        : base(condition, includeDeleted)
    {
    }
}
