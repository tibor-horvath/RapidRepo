using System.Linq.Expressions;
using System.Reflection;

namespace RapidRepo.UnitOfWork;

/// <summary>
/// One <c>SET</c> of a bulk update: a property of <typeparamref name="TEntity"/> and the value it gets, as a lambda
/// over the row being updated. Part of a <see cref="BulkUpdatePlan{TEntity}"/>, which a provider translates.
/// </summary>
/// <remarks>
/// Use <see cref="Accept"/> to get both lambdas typed. Constant values are captured, not inlined, so a provider that
/// translates to SQL sends them as parameters.
/// </remarks>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
public abstract class PropertyAssignment<TEntity>
    where TEntity : class
{
    private protected PropertyAssignment(PropertyInfo property)
    {
        Property = property;
    }

    /// <summary>Gets the property that is set.</summary>
    public PropertyInfo Property { get; }

    /// <summary>Gets the property as a lambda, such as <c>e =&gt; e.Name</c>.</summary>
    public abstract LambdaExpression PropertyExpression { get; }

    /// <summary>Gets the value as a lambda over the row being updated, such as <c>e =&gt; e.Version + 1</c>.</summary>
    public abstract LambdaExpression ValueExpression { get; }

    /// <summary>
    /// Gets the value when it is the same for every row, as for <c>Set(property, value)</c> and the audit columns, so
    /// a provider can check it before writing, for example a foreign key against the current tenant.
    /// </summary>
    /// <param name="value">The value, or <see langword="null"/> when it is computed from each row.</param>
    /// <returns><see langword="true"/> when the value is the same for every row.</returns>
    public bool TryGetValue(out object? value) => Repositories.CapturedValue.TryRead(ValueExpression.Body, out value);

    /// <summary>Passes the property and value lambdas, typed, to <paramref name="visitor"/>.</summary>
    /// <param name="visitor">The visitor, usually a provider's translator.</param>
    public abstract void Accept(IPropertyAssignmentVisitor<TEntity> visitor);

    /// <inheritdoc />
    public override string ToString() => $"{Property.Name} = {ValueExpression.Body}";

    /// <summary>
    /// Creates an assignment of <paramref name="value"/>, an expression over <paramref name="entity"/>, to
    /// <paramref name="property"/>, for property types known only at run time.
    /// </summary>
    internal static PropertyAssignment<TEntity> Create(PropertyInfo property, ParameterExpression entity, Expression value)
    {
        var delegateType = typeof(Func<,>).MakeGenericType(typeof(TEntity), property.PropertyType);
        var propertyLambda = Expression.Lambda(delegateType, Expression.Property(entity, property), entity);
        var valueLambda = Expression.Lambda(delegateType, value, entity);
        var assignmentType = typeof(Typed<>).MakeGenericType(typeof(TEntity), property.PropertyType);

        return (PropertyAssignment<TEntity>)Activator.CreateInstance(assignmentType, propertyLambda, valueLambda)!;
    }

    /// <summary>Creates an assignment from typed lambdas.</summary>
    internal static PropertyAssignment<TEntity> Create<TProperty>(
        Expression<Func<TEntity, TProperty>> property,
        Expression<Func<TEntity, TProperty>> value) =>
        new Typed<TProperty>(property, value);

    private sealed class Typed<TProperty> : PropertyAssignment<TEntity>
    {
        private readonly Expression<Func<TEntity, TProperty>> _property;
        private readonly Expression<Func<TEntity, TProperty>> _value;

        public Typed(Expression<Func<TEntity, TProperty>> property, Expression<Func<TEntity, TProperty>> value)
            : base((PropertyInfo)((MemberExpression)property.Body).Member)
        {
            _property = property;
            _value = value;
        }

        public override LambdaExpression PropertyExpression => _property;

        public override LambdaExpression ValueExpression => _value;

        public override void Accept(IPropertyAssignmentVisitor<TEntity> visitor)
        {
            ArgumentNullException.ThrowIfNull(visitor);
            visitor.Visit(_property, _value);
        }
    }
}

/// <summary>
/// Receives the typed lambdas of a <see cref="PropertyAssignment{TEntity}"/>, so a provider can translate it without
/// reflection, for example to EF Core's <c>SetProperty</c>.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
public interface IPropertyAssignmentVisitor<TEntity>
    where TEntity : class
{
    /// <summary>Visits one assignment.</summary>
    /// <typeparam name="TProperty">The type of the property.</typeparam>
    /// <param name="property">The property, such as <c>e =&gt; e.Name</c>.</param>
    /// <param name="value">The value, as a lambda over the row being updated.</param>
    void Visit<TProperty>(Expression<Func<TEntity, TProperty>> property, Expression<Func<TEntity, TProperty>> value);
}
