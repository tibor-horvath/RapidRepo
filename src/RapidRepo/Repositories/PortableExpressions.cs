using System.Linq.Expressions;
using System.Reflection;

namespace RapidRepo.Repositories;

/// <summary>
/// The expressions every provider must translate: the subset of conditions, sort keys and selectors that runs in the
/// store whatever the persistence technology. A provider, or a test double that wants to behave like one, checks an
/// expression with these methods before running it.
/// </summary>
/// <remarks>
/// <para>
/// Any part of an expression that does not read the lambda's parameter is a captured value: it is evaluated once
/// before translation, whatever it contains, so it is always accepted. The rules below apply to the parts that read
/// the entity.
/// </para>
/// <para><b>Conditions</b> (<see cref="EnsureCondition"/>):</para>
/// <list type="bullet">
/// <item>Comparisons <c>==</c>, <c>!=</c>, <c>&lt;</c>, <c>&lt;=</c>, <c>&gt;</c>, <c>&gt;=</c>, with the property on either side, including <c>== null</c> and <c>!= null</c>.</item>
/// <item>An instance <c>Equals</c> with one argument, such as <c>id.Equals(e.Id)</c>, which compares for equality.</item>
/// <item><c>&amp;&amp;</c>, <c>||</c> and <c>!</c>.</item>
/// <item>Property access on the entity and on its non-entity members (such as <c>Name.Length</c>), but not navigation to another entity.</item>
/// <item><c>string.StartsWith</c>, <c>EndsWith</c> and <c>Contains</c> with a value argument.</item>
/// <item><c>Contains</c> on an in-memory collection of values, including <c>MemoryExtensions.Contains</c> over a span.</item>
/// <item><c>string.Compare(a, b)</c>, and a <c>CompareTo</c> that implements <see cref="IComparable{T}"/> or <see cref="IComparable"/>, compared against a value. Keyset reads emit them.</item>
/// <item>Conversions, such as the lifting of a value to its nullable type.</item>
/// </list>
/// <para><b>Sort keys</b> (<see cref="EnsureSortKey"/>): direct access to one of the entity's own properties holding a single value (a string or a value type, such as a number, date, enum or <see cref="Guid"/>), such as <c>e =&gt; e.Name</c>; not a related entity, an owned object or a collection.</para>
/// <para>
/// <b>Selectors</b> (<see cref="EnsureSelector"/>): everything a condition accepts, plus navigation access, the entity
/// itself, <c>new</c> expressions and object initializers (anonymous types and DTO constructors), arrays, arithmetic,
/// string concatenation, the conditional operator and <c>??</c>.
/// </para>
/// <para>
/// Anything else, notably a call to one of the application's own methods with the entity as an argument, is not
/// portable. A provider that knows it translates a particular method can pass it in <c>allowedMethods</c>; a call to an
/// allowed method may take the entity itself as an argument.
/// </para>
/// </remarks>
public static class PortableExpressions
{
    /// <summary>
    /// Checks that every provider can translate <paramref name="condition"/>.
    /// </summary>
    /// <param name="condition">The condition, such as <c>p =&gt; p.Price &gt;= 10</c>.</param>
    /// <param name="allowedMethods">
    /// Methods to accept in addition to the portable subset, such as a database function the provider translates.
    /// A generic method definition accepts every instantiation of it.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="condition"/> is <see langword="null"/>.</exception>
    /// <exception cref="NotSupportedException">The condition reads the entity in a way that is not portable.</exception>
    public static void EnsureCondition(LambdaExpression condition, IReadOnlyCollection<MethodInfo>? allowedMethods = null)
    {
        ArgumentNullException.ThrowIfNull(condition);
        PortableExpressionValidator.Validate(condition, PortableExpressionKind.Condition, allowedMethods);
    }

    /// <summary>
    /// Checks that <paramref name="key"/> is a direct property access on the entity, which every provider can sort by.
    /// </summary>
    /// <param name="key">The sort key, such as <c>e =&gt; e.Name</c>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="key"/> is <see langword="null"/>.</exception>
    /// <exception cref="NotSupportedException">The key is not a direct property access.</exception>
    public static void EnsureSortKey(LambdaExpression key)
    {
        ArgumentNullException.ThrowIfNull(key);
        PortableExpressionValidator.Validate(key, PortableExpressionKind.SortKey, allowedMethods: null);
    }

    /// <summary>
    /// Checks that every provider can run <paramref name="selector"/> in the store.
    /// </summary>
    /// <param name="selector">The selector, such as <c>e =&gt; new { e.Id, e.Name }</c>.</param>
    /// <param name="allowedMethods">
    /// Methods to accept in addition to the portable subset. A generic method definition accepts every instantiation
    /// of it.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="selector"/> is <see langword="null"/>.</exception>
    /// <exception cref="NotSupportedException">The selector reads the entity in a way that is not portable.</exception>
    public static void EnsureSelector(LambdaExpression selector, IReadOnlyCollection<MethodInfo>? allowedMethods = null)
    {
        ArgumentNullException.ThrowIfNull(selector);
        PortableExpressionValidator.Validate(selector, PortableExpressionKind.Selector, allowedMethods);
    }
}
