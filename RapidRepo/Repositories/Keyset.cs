using System.Linq.Expressions;
using System.Reflection;

namespace RapidRepo.Repositories;

/// <summary>
/// The keyset of a keyset read: the specification's order with a unique tie-breaker key appended, the filter that
/// continues after a <see cref="KeysetCursor"/>, and the cursor of the last item read.
/// </summary>
/// <remarks>
/// The filter is <c>(k1 &gt; v1) OR (k1 = v1 AND k2 &gt; v2) OR ...</c>, with <c>&lt;</c> for descending keys, built
/// from the order's <see cref="SortKey"/>s so every provider can translate it. <c>NULL</c> sorts differently across
/// databases, so only non-nullable properties can be keys.
/// </remarks>
/// <typeparam name="TEntity">The type of the items read.</typeparam>
internal sealed class Keyset<TEntity>
{
    private static readonly MethodInfo StringCompare =
        typeof(string).GetMethod(nameof(string.Compare), [typeof(string), typeof(string)])!;

    private readonly Func<TEntity, object?>[] _readers;

    private Keyset(SortOrder<TEntity> order, MemberInfo tieBreaker)
    {
        Order = order;
        Keys = order.Keys.Select(key => Validate(key, tieBreaker)).ToArray();
        Description = $"{typeof(TEntity).Name}: " +
            string.Join(", ", Keys.Select(k => k.Member.Member.Name + (k.Descending ? " desc" : "")));
        _readers = Keys.Select(Reader).ToArray();
    }

    /// <summary>Gets the order of the read, ending with the tie-breaker unless it sorts by it earlier.</summary>
    public SortOrder<TEntity> Order { get; }

    /// <summary>Gets the description of the order that cursors carry, such as <c>Order: CreatedAt desc, Id</c>.</summary>
    public string Description { get; }

    private (MemberExpression Member, LambdaExpression Key, bool Descending)[] Keys { get; }

    /// <summary>
    /// Gets the keyset of <paramref name="order"/>: the order itself, with <paramref name="tieBreaker"/> appended
    /// ascending unless the order already sorts by it.
    /// </summary>
    /// <typeparam name="TKey">The type of the tie-breaker.</typeparam>
    /// <param name="order">The order of the read, or <see langword="null"/> for the tie-breaker alone.</param>
    /// <param name="tieBreaker">A unique key, such as <c>e =&gt; e.Id</c>, so equal sort keys still have one order.</param>
    /// <exception cref="NotSupportedException">A key is not a non-nullable property or field of the entity.</exception>
    public static Keyset<TEntity> For<TKey>(SortOrder<TEntity>? order, Expression<Func<TEntity, TKey>> tieBreaker)
    {
        var tieBreakerMember = ((MemberExpression)tieBreaker.Body).Member;

        return order switch
        {
            null => new(SortOrder<TEntity>.By(tieBreaker), tieBreakerMember),
            _ when order.Keys.Any(k => Is(k.Key, tieBreakerMember)) => new(order, tieBreakerMember),
            _ => new(order.ThenBy(tieBreaker), tieBreakerMember),
        };
    }

    /// <summary>
    /// Gets the filter for the items after <paramref name="cursor"/> in <see cref="Order"/>.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="cursor"/> belongs to another order, or holds a value of another type.</exception>
    public Expression<Func<TEntity, bool>> After(KeysetCursor cursor)
    {
        if (cursor.Order != Description || cursor.Values.Count != Keys.Length)
        {
            throw new ArgumentException(
                $"The cursor belongs to the order '{cursor.Order}', not '{Description}'. Read the next slice with the " +
                "specification order the cursor came from.",
                nameof(cursor));
        }

        var entity = Expression.Parameter(typeof(TEntity), "e");
        var members = Keys.Select(k => ParameterRebinder.Rebind(k.Key, entity)).ToArray();
        var values = Keys.Select((k, i) => CapturedValue.Of(Typed(cursor.Values[i], k.Member.Type, i), k.Member.Type)).ToArray();

        Expression? filter = null;
        for (var i = 0; i < Keys.Length; i++)
        {
            Expression term = Beyond(members[i], values[i], Keys[i].Descending);
            for (var j = i - 1; j >= 0; j--)
                term = Expression.AndAlso(Same(members[j], values[j]), term);

            filter = filter is null ? term : Expression.OrElse(filter, term);
        }

        return Expression.Lambda<Func<TEntity, bool>>(filter!, entity);
    }

    /// <summary>Gets the cursor that continues after <paramref name="entity"/>.</summary>
    public KeysetCursor CursorOf(TEntity entity) => new(_readers.Select(read => read(entity)).ToArray(), Description);

    /// <summary>Gets the cursor that continues after an item whose sort-key values are <paramref name="values"/>.</summary>
    public KeysetCursor CursorOf(object?[] values) => new(values, Description);

    /// <summary>
    /// Gets a projection that reads the sort-key values alongside <paramref name="selector"/>'s, so a projected read
    /// still knows where the next slice starts.
    /// </summary>
    public Expression<Func<TEntity, KeysetRow<TResult>>> WithKeys<TResult>(Expression<Func<TEntity, TResult>> selector)
    {
        var entity = selector.Parameters[0];
        var keys = Expression.NewArrayInit(
            typeof(object),
            Keys.Select(k => Expression.Convert(ParameterRebinder.Rebind(k.Key, entity), typeof(object))));

        return Expression.Lambda<Func<TEntity, KeysetRow<TResult>>>(
            Expression.New(KeysetRow<TResult>.Constructor, selector.Body, keys),
            entity);
    }

    private static (MemberExpression Member, LambdaExpression Key, bool Descending) Validate(
        SortKey key,
        MemberInfo tieBreaker)
    {
        if (key.Key.Body is not MemberExpression { Expression: ParameterExpression } member
            || member.Member is not (PropertyInfo or FieldInfo))
        {
            throw Unsupported(key, "is not a property or field of the entity");
        }

        if (!Is(key.Key, tieBreaker) && !IsNonNullable(member.Member, member.Type))
            throw Unsupported(key, "can be null, and databases sort NULL differently");

        return (member, key.Key, key.Descending);
    }

    /// <summary>Gets a value indicating whether <paramref name="key"/> sorts by <paramref name="member"/>.</summary>
    private static bool Is(LambdaExpression key, MemberInfo member) =>
        key.Body is MemberExpression { Expression: ParameterExpression } keyMember
        && keyMember.Member.MetadataToken == member.MetadataToken
        && keyMember.Member.Module == member.Module;

    private static bool IsNonNullable(MemberInfo member, Type type)
    {
        if (type.IsValueType)
            return Nullable.GetUnderlyingType(type) is null;

        // NullabilityInfoContext isn't thread-safe, so each check gets its own.
        var nullability = new NullabilityInfoContext();
        var info = member is PropertyInfo property ? nullability.Create(property) : nullability.Create((FieldInfo)member);

        return info.ReadState == NullabilityState.NotNull;
    }

    private static NotSupportedException Unsupported(SortKey key, string reason) =>
        new($"Keyset reads can't sort by '{key.Key}': it {reason}. Sort keyset reads by non-nullable properties.");

    /// <summary>The comparison that puts a row after the cursor value: greater, or less for a descending key.</summary>
    private static BinaryExpression Beyond(Expression member, Expression value, bool descending)
    {
        var (left, right) = Comparable(member, value);

        return descending ? Expression.LessThan(left, right) : Expression.GreaterThan(left, right);
    }

    /// <summary>
    /// The comparison that ties a row with the cursor value on one key. It uses the same comparison as
    /// <see cref="Beyond"/>, so a value the ordering ties, such as a string equal under the culture's rules but not
    /// ordinally, ties here too and the later keys decide.
    /// </summary>
    private static BinaryExpression Same(Expression member, Expression value)
    {
        var (left, right) = Comparable(member, value);

        return Expression.Equal(left, right);
    }

    /// <summary>
    /// Gets two operands that compare like <paramref name="member"/> and <paramref name="value"/> with <c>&gt;</c>:
    /// the values themselves when the type has comparison operators, otherwise their <c>Compare</c> or
    /// <c>CompareTo</c> result against 0.
    /// </summary>
    private static (Expression Left, Expression Right) Comparable(Expression member, Expression value)
    {
        var type = member.Type;
        var zero = Expression.Constant(0);

        if (type == typeof(string))
            return (Expression.Call(StringCompare, member, value), zero);

        if (type.IsEnum)
        {
            var underlying = Enum.GetUnderlyingType(type);
            return (Expression.Convert(member, underlying), Expression.Convert(value, underlying));
        }

        if (HasComparisonOperator(type))
            return (member, value);

        var compareTo = type.GetMethod(nameof(IComparable<object>.CompareTo), [type])
            ?? throw new NotSupportedException($"Keyset reads can't compare values of type '{type.Name}'.");

        return (Expression.Call(member, compareTo, value), zero);
    }

    private static bool HasComparisonOperator(Type type)
    {
        try
        {
            var operand = Expression.Default(type);
            Expression.GreaterThan(operand, operand);
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    private object? Typed(object? value, Type type, int index) =>
        type.IsInstanceOfType(value)
            ? value
            : throw new ArgumentException(
                $"Value {index} of the cursor is {(value is null ? "null" : $"a {value.GetType().Name}")}, but the " +
                $"key '{Keys[index].Member.Member.Name}' of '{Description}' is a {type.Name}.",
                "cursor");

    private static Func<TEntity, object?> Reader((MemberExpression Member, LambdaExpression Key, bool Descending) key)
    {
        var entity = key.Key.Parameters[0];

        return Expression.Lambda<Func<TEntity, object?>>(Expression.Convert(key.Key.Body, typeof(object)), entity)
            .Compile(preferInterpretation: true);
    }
}

/// <summary>A projected item of a keyset read, with the sort-key values that place it.</summary>
/// <typeparam name="TResult">The type of the projection.</typeparam>
/// <param name="Value">The projected item.</param>
/// <param name="Keys">The sort-key values of the entity it was projected from.</param>
internal sealed record KeysetRow<TResult>(TResult Value, object?[] Keys)
{
    /// <summary>Gets the constructor a projection calls.</summary>
    public static ConstructorInfo Constructor { get; } = typeof(KeysetRow<TResult>).GetConstructors()[0];
}
