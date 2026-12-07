using Microsoft.EntityFrameworkCore;
using RapidRepo.Repositories;
using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.ExceptionServices;

namespace RapidRepo.EntityFrameworkCore.Internal;

/// <summary>
/// Translates provider-neutral <see cref="Includes{TEntity}"/> into EF Core's <c>Include</c> / <c>ThenInclude</c>.
/// </summary>
/// <remarks>
/// It calls EF Core's own methods rather than building their expression nodes, so EF keeps its usual checks, and
/// filtered includes such as <c>o =&gt; o.Lines.Where(…)</c> reach it unchanged.
/// </remarks>
internal static class IncludeTranslator
{
    private static readonly MethodInfo IncludeDefinition = typeof(EntityFrameworkQueryableExtensions)
        .GetMethods(BindingFlags.Public | BindingFlags.Static)
        .Single(m => m.Name == nameof(EntityFrameworkQueryableExtensions.Include)
            && m.GetGenericArguments().Length == 2
            && m.GetParameters()[1].ParameterType != typeof(string));

    // ThenInclude(this IIncludableQueryable<TEntity, IEnumerable<TPrevious>>, …): continues from each element.
    private static readonly MethodInfo ThenIncludeAfterCollectionDefinition = FindThenInclude(afterCollection: true);

    // ThenInclude(this IIncludableQueryable<TEntity, TPrevious>, …): continues from a reference.
    private static readonly MethodInfo ThenIncludeAfterReferenceDefinition = FindThenInclude(afterCollection: false);

    // Closed generic methods by definition and type arguments; Include has two, so its third is typeof(void).
    private static readonly ConcurrentDictionary<(MethodInfo Definition, Type A, Type B, Type C), MethodInfo> Methods = new();

    /// <summary>Applies every path of <paramref name="includes"/> to <paramref name="query"/>.</summary>
    public static IQueryable<TEntity> Apply<TEntity>(IQueryable<TEntity> query, Includes<TEntity> includes)
        where TEntity : class
    {
        foreach (var path in includes.Paths)
        {
            var navigations = path.Navigations;
            var first = navigations[0];

            object current = Invoke(Close(IncludeDefinition, typeof(TEntity), first.ReturnType), query, first);
            var previous = first.ReturnType;

            for (var i = 1; i < navigations.Count; i++)
            {
                var navigation = navigations[i];
                var from = navigation.Parameters[0].Type;

                // After a reference, the navigation's own parameter type, not the previous return type: the covariant
                // IThenIncludable lets a navigation start from a base type of the reference, and EF's covariant
                // IIncludableQueryable accepts the source as that base type too.
                var definition = IsElementOf(previous, from)
                    ? ThenIncludeAfterCollectionDefinition
                    : ThenIncludeAfterReferenceDefinition;
                var method = Close(definition, typeof(TEntity), from, navigation.ReturnType);

                current = Invoke(method, current, navigation);
                previous = navigation.ReturnType;
            }

            query = (IQueryable<TEntity>)current;
        }

        return query;
    }

    /// <summary>
    /// Whether a navigation starting from <paramref name="from"/> continues from each element of a collection of type
    /// <paramref name="previous"/>, rather than from <paramref name="previous"/> itself.
    /// </summary>
    private static bool IsElementOf(Type previous, Type from) =>
        previous != from && typeof(IEnumerable<>).MakeGenericType(from).IsAssignableFrom(previous);

    private static MethodInfo Close(MethodInfo definition, Type a, Type b) =>
        Methods.GetOrAdd((definition, a, b, typeof(void)), static key =>
            key.Definition.MakeGenericMethod(key.A, key.B));

    private static MethodInfo Close(MethodInfo definition, Type a, Type b, Type c) =>
        Methods.GetOrAdd((definition, a, b, c), static key =>
            key.Definition.MakeGenericMethod(key.A, key.B, key.C));

    private static object Invoke(MethodInfo method, object source, LambdaExpression navigation)
    {
        try
        {
            return method.Invoke(null, [source, navigation])!;
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            throw;
        }
    }

    private static MethodInfo FindThenInclude(bool afterCollection) =>
        typeof(EntityFrameworkQueryableExtensions)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(m =>
            {
                if (m.Name != nameof(EntityFrameworkQueryableExtensions.ThenInclude))
                    return false;

                var previous = m.GetParameters()[0].ParameterType.GetGenericArguments()[1];
                var isCollection = previous.IsGenericType && previous.GetGenericTypeDefinition() == typeof(IEnumerable<>);
                return isCollection == afterCollection;
            });
}
