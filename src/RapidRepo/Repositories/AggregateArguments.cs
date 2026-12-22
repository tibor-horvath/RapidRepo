using System.Linq.Expressions;

namespace RapidRepo.Repositories;

/// <summary>
/// Argument checks and errors shared by the aggregate defaults of <see cref="Interfaces.IReadOnlyRepository{TEntity, TKey}"/>
/// and <see cref="ReadOnlyRepositoryBase{TEntity, TKey}"/>.
/// </summary>
internal static class AggregateArguments
{
    /// <summary>
    /// Checks the selector of an aggregate before its builder runs, so a <see langword="null"/> selector fails first.
    /// </summary>
    public static TSelector Require<TSelector>(TSelector selector, string parameterName)
        where TSelector : LambdaExpression =>
        selector ?? throw new ArgumentNullException(parameterName);

    /// <summary>
    /// Runs the lambda of a builder read once, against a fresh <see cref="SpecificationBuilder{TEntity}"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="build"/> is null, or returns null.</exception>
    public static TSpecification Build<TEntity, TSpecification>(Func<SpecificationBuilder<TEntity>, TSpecification> build)
        where TSpecification : Specification<TEntity>
    {
        ArgumentNullException.ThrowIfNull(build);

        // A null result would otherwise read as "no specification", that is every entity.
        return build(default) ?? throw new ArgumentNullException(
            nameof(build),
            "The specification builder returned null. Return spec.All() to read every entity.");
    }

    /// <summary>
    /// The error of an aggregate the repository's provider does not implement.
    /// </summary>
    public static NotSupportedException NotSupported(Type repositoryType, string aggregate) => new(
        $"'{repositoryType.Name}' does not support {aggregate}: its provider does not implement it. Derive from the " +
        "repository of a provider that supports it, such as EfRepository or InMemoryRepository.");
}
