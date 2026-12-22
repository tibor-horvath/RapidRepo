using RapidRepo.Entities;
using RapidRepo.Internal;
using RapidRepo.Testing.Internal;
using System.Linq.Expressions;
using System.Reflection;

namespace RapidRepo.Testing;

/// <summary>
/// The settings of an <see cref="InMemoryStore"/>, shared by every unit of work on it. Set them in the store's
/// constructor; they can't change afterwards.
/// </summary>
/// <example>
/// <code>
/// var store = new InMemoryStore(options =&gt; options
///     .AllowMethod(typeof(SqlFunctions).GetMethod(nameof(SqlFunctions.Soundex))!)
///     .ForeignKey&lt;Payment, Invoice&gt;(p =&gt; p.InvoiceId));
/// </code>
/// </example>
public sealed class InMemoryStoreOptions
{
    private readonly HashSet<MethodInfo> _allowedMethods = [];
    private readonly Dictionary<Type, Func<IKeySequence>> _keyGenerators = [];
    private readonly List<ForeignKey> _foreignKeys = [];
    private bool _frozen;

    internal InMemoryStoreOptions()
    {
        UseKeyGenerator(() => new SequentialKeyGenerator<int>(last => checked(last + 1)));
        UseKeyGenerator(() => new SequentialKeyGenerator<long>(last => checked(last + 1)));
        UseKeyGenerator<Guid>(() => new GuidKeyGenerator());
    }

    /// <summary>
    /// Gets or sets a value indicating whether conditions and sort keys are checked against the subset every
    /// provider translates (see <c>RapidRepo.Repositories.PortableExpressions</c>). Anything outside it throws
    /// <see cref="NotSupportedException"/>, as a real provider would. Defaults to <see langword="true"/>.
    /// </summary>
    public bool StrictConditions
    {
        get;
        set => field = Settable(value);
    } = true;

    /// <summary>
    /// Gets or sets a value indicating whether selectors are checked against the subset every provider runs in the
    /// store, and reads that would need related entities (<c>Includes</c>, or a selector that navigates to another
    /// entity) throw <see cref="NotSupportedException"/>, since the store keeps rows only. Defaults to
    /// <see langword="true"/>.
    /// </summary>
    /// <remarks>
    /// Separate from <see cref="StrictConditions"/> because a provider may legitimately run a selector in memory, so
    /// a test suite may want to relax only this one.
    /// </remarks>
    public bool StrictSelectors
    {
        get;
        set => field = Settable(value);
    } = true;

    /// <summary>
    /// Gets or sets how entities are copied into and out of the store. Defaults to <see cref="EntityCloner.Default"/>.
    /// </summary>
    public IEntityCloner Cloner
    {
        get;
        set => field = Settable(value ?? throw new ArgumentNullException(nameof(value)));
    } = EntityCloner.Default;

    internal IReadOnlyCollection<MethodInfo> AllowedMethods => _allowedMethods;

    internal IReadOnlyList<ForeignKey> ForeignKeys => _foreignKeys;

    /// <summary>
    /// Accepts calls to <paramref name="method"/> in strict mode, for a method the application's real provider is
    /// known to translate, such as a database function.
    /// </summary>
    /// <param name="method">The method. A generic method definition accepts every instantiation of it.</param>
    /// <returns>These options, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="method"/> is <see langword="null"/>.</exception>
    public InMemoryStoreOptions AllowMethod(MethodInfo method)
    {
        ArgumentNullException.ThrowIfNull(method);
        EnsureNotFrozen();
        _allowedMethods.Add(method);
        return this;
    }

    /// <summary>
    /// Generates keys of type <typeparamref name="TKey"/> with generators from <paramref name="factory"/>, one per
    /// entity type, in place of the built-in one, if any.
    /// </summary>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <param name="factory">Creates the generator of one entity type.</param>
    /// <returns>These options, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="factory"/> is <see langword="null"/>.</exception>
    public InMemoryStoreOptions UseKeyGenerator<TKey>(Func<IKeyGenerator<TKey>> factory)
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(factory);
        EnsureNotFrozen();
        _keyGenerators[typeof(TKey)] = () => new KeySequence<TKey>(factory());
        return this;
    }

    /// <summary>
    /// Declares that <typeparamref name="TDependent"/> refers to a <typeparamref name="TPrincipal"/> through
    /// <paramref name="foreignKey"/>. When <typeparamref name="TPrincipal"/> is a tenant entity, a commit then refuses
    /// a reference to another tenant's row, as the EF Core provider does for a mapped foreign key.
    /// </summary>
    /// <typeparam name="TDependent">The entity that holds the reference.</typeparam>
    /// <typeparam name="TPrincipal">The entity it refers to.</typeparam>
    /// <param name="foreignKey">The property that holds the principal's key, such as <c>p =&gt; p.InvoiceId</c>.</param>
    /// <returns>These options, for chaining.</returns>
    /// <exception cref="ArgumentException"><paramref name="foreignKey"/> is not a property access.</exception>
    public InMemoryStoreOptions ForeignKey<TDependent, TPrincipal>(Expression<Func<TDependent, object?>> foreignKey)
        where TDependent : class
        where TPrincipal : class
    {
        ArgumentNullException.ThrowIfNull(foreignKey);
        EnsureNotFrozen();

        var body = foreignKey.Body is UnaryExpression { NodeType: ExpressionType.Convert } conversion ? conversion.Operand : foreignKey.Body;

        if (body is not MemberExpression { Member: PropertyInfo property } || ((MemberExpression)body).Expression != foreignKey.Parameters[0])
            throw new ArgumentException($"'{foreignKey}' is not a property of {typeof(TDependent).Name}.", nameof(foreignKey));

        if (!EntityTypes.IsEntity(typeof(TPrincipal)))
            throw new ArgumentException($"'{typeof(TPrincipal).Name}' is not an entity.", nameof(foreignKey));

        var read = foreignKey.Compile();
        _foreignKeys.Add(new ForeignKey(typeof(TDependent), typeof(TPrincipal), property.Name, dependent => read((TDependent)dependent)));
        return this;
    }

    /// <summary>
    /// Ends configuration: the store reads these options for its whole life, so a later change through a kept
    /// reference would change open units of work mid-test.
    /// </summary>
    internal void Freeze() => _frozen = true;

    private T Settable<T>(T value)
    {
        EnsureNotFrozen();
        return value;
    }

    private void EnsureNotFrozen()
    {
        if (_frozen)
            throw new InvalidOperationException("The options of an InMemoryStore can't change once the store is created. Set them in its constructor.");
    }

    /// <summary>Creates the key sequence of one entity type, or <see langword="null"/> when its keys aren't generated.</summary>
    internal IKeySequence? CreateKeySequence(Type keyType) =>
        _keyGenerators.TryGetValue(keyType, out var factory) ? factory() : null;

    /// <summary>The foreign keys declared on <paramref name="dependentType"/> or a base of it.</summary>
    internal IEnumerable<ForeignKey> ForeignKeysOf(Type dependentType) =>
        _foreignKeys.Where(k => k.DependentType.IsAssignableFrom(dependentType));
}

/// <summary>A reference from one entity to another, declared with <see cref="InMemoryStoreOptions.ForeignKey{TDependent, TPrincipal}"/>.</summary>
/// <param name="DependentType">The entity that holds the reference.</param>
/// <param name="PrincipalType">The entity it refers to.</param>
/// <param name="PropertyName">The property that holds the reference, for messages.</param>
/// <param name="ValueOf">Reads the referenced key from a dependent, or <see langword="null"/> when there is none.</param>
internal sealed record ForeignKey(Type DependentType, Type PrincipalType, string PropertyName, Func<object, object?> ValueOf);
