using RapidRepo.Entities;
using RapidRepo.UnitOfWork;
using System.Linq.Expressions;
using System.Reflection;

namespace RapidRepo.Repositories;

/// <summary>
/// The properties a bulk update sets, and their new values. Passed to
/// <see cref="IUnitOfWork{TUserKey}.ExecuteUpdateAsync{TEntity}"/>; providers translate it.
/// </summary>
/// <remarks>
/// <para>
/// Each property is a direct property of the entity, such as <c>e =&gt; e.Status</c>, and can be set once. The
/// properties RapidRepo manages (<c>CreatedAt</c>, <c>CreatedBy</c>, <c>ModifiedAt</c>, <c>ModifiedBy</c>,
/// <c>DeletedAt</c>, <c>DeletedBy</c>, <c>Version</c> and the tenant key, where the entity has them) can't be set:
/// the update stamps them itself, and <c>ExecuteDelete</c> and <c>ExecuteRestore</c> change the deletion marks.
/// </para>
/// <para>
/// <see cref="Set{TProperty}"/> sets a value; <see cref="SetFrom{TProperty}"/> computes it from the row, such as
/// <c>e =&gt; e.Price * 1.1m</c>. They have different names so that <c>Set(e =&gt; e.Note, null)</c> compiles.
/// </para>
/// </remarks>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
public sealed class UpdateSetters<TEntity>
    where TEntity : class
{
    private readonly List<PropertyAssignment<TEntity>> _assignments = [];

    internal UpdateSetters()
    {
    }

    internal IReadOnlyList<PropertyAssignment<TEntity>> Assignments => _assignments;

    /// <summary>Sets <paramref name="property"/> to <paramref name="value"/>.</summary>
    /// <typeparam name="TProperty">The type of the property.</typeparam>
    /// <param name="property">The property, such as <c>e =&gt; e.Status</c>.</param>
    /// <param name="value">The new value.</param>
    /// <returns>This instance, for chaining.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="property"/> is not a direct, settable property of the entity; RapidRepo manages it; or it is
    /// already set.
    /// </exception>
    public UpdateSetters<TEntity> Set<TProperty>(Expression<Func<TEntity, TProperty>> property, TProperty value)
    {
        ArgumentNullException.ThrowIfNull(property);

        var captured = (Expression)CapturedValue.Of(value, typeof(TProperty));
        return Add(property, Expression.Lambda<Func<TEntity, TProperty>>(captured, property.Parameters));
    }

    /// <summary>Sets <paramref name="property"/> to a value computed from the row being updated.</summary>
    /// <typeparam name="TProperty">The type of the property.</typeparam>
    /// <param name="property">The property, such as <c>e =&gt; e.Price</c>.</param>
    /// <param name="value">The new value, such as <c>e =&gt; e.Price * 1.1m</c>.</param>
    /// <returns>This instance, for chaining.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="property"/> is not a direct, settable property of the entity; RapidRepo manages it; or it is
    /// already set.
    /// </exception>
    public UpdateSetters<TEntity> SetFrom<TProperty>(
        Expression<Func<TEntity, TProperty>> property,
        Expression<Func<TEntity, TProperty>> value)
    {
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(value);

        return Add(property, value);
    }

    private UpdateSetters<TEntity> Add<TProperty>(
        Expression<Func<TEntity, TProperty>> property,
        Expression<Func<TEntity, TProperty>> value)
    {
        var target = GetProperty(property);

        if (IsKey(target))
        {
            throw new ArgumentException(
                $"{typeof(TEntity).Name}.{target.Name} is the entity's key and can't be set by a bulk update: a row " +
                "keeps its identity. Add a new row and delete the old one instead.",
                nameof(property));
        }

        if (ManagedProperties.Contains(typeof(TEntity), target.Name))
        {
            throw new ArgumentException(
                $"{typeof(TEntity).Name}.{target.Name} is managed by RapidRepo and can't be set by a bulk update: the " +
                "update stamps the audit columns and the version itself, ExecuteDelete and ExecuteRestore change the " +
                "deletion marks, and a row can't move between tenants.",
                nameof(property));
        }

        if (_assignments.Any(a => a.Property.Name == target.Name))
            throw new ArgumentException($"{typeof(TEntity).Name}.{target.Name} is set more than once.", nameof(property));

        _assignments.Add(PropertyAssignment<TEntity>.Create(property, value));
        return this;
    }

    /// <summary>Whether <paramref name="property"/> is the <c>Id</c> of <see cref="BaseEntity{TKey}"/>.</summary>
    private static bool IsKey(PropertyInfo property)
    {
        if (property.Name != nameof(BaseEntity<int>.Id))
            return false;

        for (var type = typeof(TEntity); type is not null; type = type.BaseType)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(BaseEntity<>))
                return true;
        }

        return false;
    }

    private static PropertyInfo GetProperty(LambdaExpression property)
    {
        if (property.Body is MemberExpression { Member: PropertyInfo info } member
            && member.Expression == property.Parameters[0]
            && info.SetMethod is not null)
        {
            return info;
        }

        throw new ArgumentException(
            $"'{property}' is not a direct, settable property of {typeof(TEntity).Name}, such as e => e.Status. " +
            "A bulk update can't set related entities, nested members or computed values.",
            nameof(property));
    }
}
