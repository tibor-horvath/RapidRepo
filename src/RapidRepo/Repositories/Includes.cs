using System.Linq.Expressions;

namespace RapidRepo.Repositories;

/// <summary>
/// The related data a read loads with its entities, written with expression trees, so it needs no provider
/// reference. Pass it in <see cref="ReadOptions{TEntity}.Includes"/>.
/// </summary>
/// <remarks>
/// <para>
/// It reads like EF Core's <c>Include</c> / <c>ThenInclude</c>, and the EF Core provider translates it into them:
/// </para>
/// <code>
/// Includes&lt;FuelEntry&gt;.Of(f =&gt; f.Vehicle).ThenInclude(v =&gt; v.Household)
///     .Include(f =&gt; f.Lines).ThenInclude(l =&gt; l.Product)
/// </code>
/// <para>
/// Each <see cref="Include{TProperty}"/> starts a path from the entity, and each
/// <see cref="IncludesExtensions.ThenInclude{TEntity, TPrevious, TNext}(IThenIncludable{TEntity, TPrevious}, Expression{Func{TPrevious, TNext}})"/>
/// extends the last one, from a reference or from each element of a collection. A navigation may be filtered, such
/// as <c>o =&gt; o.Lines.Where(l =&gt; l.Quantity &gt; 0)</c>, where the provider supports it, as EF Core does.
/// </para>
/// <para>
/// Includes are a hint about what to load. A provider without navigation loading, such as an in-memory one that
/// already holds the whole object graph, ignores them.
/// </para>
/// <para>
/// Instances are immutable: every call returns a new one, so a shared instance can be extended safely.
/// </para>
/// </remarks>
/// <typeparam name="TEntity">The type of the entity being read.</typeparam>
public class Includes<TEntity>
    where TEntity : class
{
    private readonly IncludePath[] _paths;

    private protected Includes(IncludePath[] paths)
    {
        _paths = paths;
        Paths = Array.AsReadOnly(paths);
    }

    /// <summary>
    /// Gets the include paths, in the order they were added. Read-only: it cannot be cast back to a mutable list.
    /// </summary>
    public IReadOnlyList<IncludePath> Paths { get; }

    /// <summary>
    /// Starts the includes with a navigation of <typeparamref name="TEntity"/>.
    /// </summary>
    /// <typeparam name="TProperty">The type of the navigation.</typeparam>
    /// <param name="navigation">The navigation to load, for example <c>f =&gt; f.Vehicle</c>.</param>
    /// <returns>The includes, ready for a <c>ThenInclude</c> from <paramref name="navigation"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="navigation"/> is <see langword="null"/>.</exception>
    public static Includes<TEntity, TProperty> Of<TProperty>(Expression<Func<TEntity, TProperty>> navigation)
    {
        ArgumentNullException.ThrowIfNull(navigation);
        return new Includes<TEntity, TProperty>([new IncludePath([navigation])]);
    }

    /// <summary>
    /// Adds another path, starting from a navigation of <typeparamref name="TEntity"/>.
    /// </summary>
    /// <typeparam name="TProperty">The type of the navigation.</typeparam>
    /// <param name="navigation">The navigation to load, for example <c>f =&gt; f.Station</c>.</param>
    /// <returns>The includes, ready for a <c>ThenInclude</c> from <paramref name="navigation"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="navigation"/> is <see langword="null"/>.</exception>
    public Includes<TEntity, TProperty> Include<TProperty>(Expression<Func<TEntity, TProperty>> navigation)
    {
        ArgumentNullException.ThrowIfNull(navigation);
        return new Includes<TEntity, TProperty>([.. _paths, new IncludePath([navigation])]);
    }

    /// <summary>Extends the last path with <paramref name="navigation"/>.</summary>
    internal Includes<TEntity, TNext> Then<TNext>(LambdaExpression navigation)
    {
        var paths = (IncludePath[])_paths.Clone();
        paths[^1] = new IncludePath([.. paths[^1].Navigations, navigation]);
        return new Includes<TEntity, TNext>(paths);
    }
}

/// <summary>
/// <see cref="Includes{TEntity}"/> whose last path ends in a navigation of type <typeparamref name="TProperty"/>, so
/// that it can be extended with <c>ThenInclude</c>.
/// </summary>
/// <typeparam name="TEntity">The type of the entity being read.</typeparam>
/// <typeparam name="TProperty">The type of the last navigation.</typeparam>
public sealed class Includes<TEntity, TProperty> : Includes<TEntity>, IThenIncludable<TEntity, TProperty>
    where TEntity : class
{
    internal Includes(IncludePath[] paths)
        : base(paths)
    {
    }
}

/// <summary>
/// Includes whose last path ends in a navigation of type <typeparamref name="TProperty"/>. Covariant, so that
/// <c>ThenInclude</c> can continue from each element of a collection navigation, whatever its collection type.
/// </summary>
/// <remarks>Implemented by <see cref="Includes{TEntity, TProperty}"/> only.</remarks>
/// <typeparam name="TEntity">The type of the entity being read.</typeparam>
/// <typeparam name="TProperty">The type of the last navigation.</typeparam>
public interface IThenIncludable<TEntity, out TProperty>
    where TEntity : class
{
}

/// <summary>
/// The <c>ThenInclude</c> methods of <see cref="Includes{TEntity}"/>.
/// </summary>
public static class IncludesExtensions
{
    /// <summary>
    /// Extends the last path with a navigation of the reference it ends in.
    /// </summary>
    /// <typeparam name="TEntity">The type of the entity being read.</typeparam>
    /// <typeparam name="TPrevious">The type of the last navigation.</typeparam>
    /// <typeparam name="TNext">The type of the navigation to add.</typeparam>
    /// <param name="source">The includes to extend.</param>
    /// <param name="navigation">The navigation to load, for example <c>v =&gt; v.Household</c>.</param>
    /// <returns>The extended includes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="navigation"/> is <see langword="null"/>.</exception>
    public static Includes<TEntity, TNext> ThenInclude<TEntity, TPrevious, TNext>(
        this IThenIncludable<TEntity, TPrevious> source,
        Expression<Func<TPrevious, TNext>> navigation)
        where TEntity : class =>
        Then<TEntity, TNext>(source, navigation);

    /// <summary>
    /// Extends the last path, which ends in a collection, with a navigation of each of its elements.
    /// </summary>
    /// <typeparam name="TEntity">The type of the entity being read.</typeparam>
    /// <typeparam name="TPrevious">The element type of the last navigation.</typeparam>
    /// <typeparam name="TNext">The type of the navigation to add.</typeparam>
    /// <param name="source">The includes to extend.</param>
    /// <param name="navigation">The navigation to load, for example <c>l =&gt; l.Product</c>.</param>
    /// <returns>The extended includes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="navigation"/> is <see langword="null"/>.</exception>
    public static Includes<TEntity, TNext> ThenInclude<TEntity, TPrevious, TNext>(
        this IThenIncludable<TEntity, IEnumerable<TPrevious>> source,
        Expression<Func<TPrevious, TNext>> navigation)
        where TEntity : class =>
        Then<TEntity, TNext>(source, navigation);

    private static Includes<TEntity, TNext> Then<TEntity, TNext>(object source, LambdaExpression navigation)
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(navigation);

        if (source is not Includes<TEntity> includes)
        {
            throw new ArgumentException(
                $"Only {nameof(Includes<TEntity>)} instances can be extended with ThenInclude.", nameof(source));
        }

        return includes.Then<TNext>(navigation);
    }
}

/// <summary>
/// One include path: a navigation from the entity, then a navigation from each one before it.
/// </summary>
/// <remarks>
/// A navigation after a collection starts from its element type, so a provider tells the two apart by comparing a
/// navigation's parameter type with the return type of the one before it.
/// </remarks>
public sealed class IncludePath
{
    internal IncludePath(LambdaExpression[] navigations) => Navigations = Array.AsReadOnly(navigations);

    /// <summary>
    /// Gets the navigations, from the entity outwards. There is always at least one. Read-only: it cannot be cast
    /// back to a mutable list.
    /// </summary>
    public IReadOnlyList<LambdaExpression> Navigations { get; }
}
