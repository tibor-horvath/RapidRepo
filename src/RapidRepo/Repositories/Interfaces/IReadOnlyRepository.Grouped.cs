using RapidRepo.Dtos;
using System.Linq.Expressions;

namespace RapidRepo.Repositories.Interfaces;

// Grouped aggregates: CountBy and SumBy.
// One overload per numeric type, as in LINQ. The members have default implementations, so adding them did not break
// implementations written before 10.2: the specification forms throw NotSupportedException, and the builder forms
// forward to them. ReadOnlyRepositoryBase declares them all; providers override the specification forms.
public partial interface IReadOnlyRepository<TEntity, in TKey>
{
    /// <summary>
    /// Counts the entities that match the specification, per key.
    /// </summary>
    /// <remarks>
    /// The result holds one <see cref="Group{TKey, TValue}"/> per key, in no particular order. Entities whose key is
    /// <see langword="null"/> form one group, and keys no entity has don't appear.
    /// </remarks>
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The groups.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="keySelector"/> is null.</exception>
    /// <exception cref="NotSupportedException">
    /// The specification is a distinct projection, or the provider does not support CountBy.
    /// </exception>
    IReadOnlyList<Group<TGroupKey, long>> CountBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(CountBy));

    /// <inheritdoc cref="CountBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Specification{TEntity}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when a selector or <paramref name="build"/> is null, or <paramref name="build"/> returns null.
    /// </exception>
    IReadOnlyList<Group<TGroupKey, long>> CountBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        CountBy(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="CountBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Specification{TEntity}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<IReadOnlyList<Group<TGroupKey, long>>> CountByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(CountBy));

    /// <inheritdoc cref="CountBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<IReadOnlyList<Group<TGroupKey, long>>> CountByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        CountByAsync(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <summary>
    /// Computes the sum of <paramref name="valueSelector"/> over the entities that match the specification, per key.
    /// </summary>
    /// <remarks>
    /// The result holds one <see cref="Group{TKey, TValue}"/> per key, in no particular order. Entities whose key is
    /// <see langword="null"/> form one group, and keys no entity has don't appear.
    /// Each sum follows the rules of
    /// <see cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)"/>.
    /// </remarks>
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The groups.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="keySelector"/> or <paramref name="valueSelector"/> is null.
    /// </exception>
    /// <exception cref="NotSupportedException">
    /// The specification is a distinct projection, or the provider does not support SumBy.
    /// </exception>
    IReadOnlyList<Group<TGroupKey, int>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, int>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when a selector or <paramref name="build"/> is null, or <paramref name="build"/> returns null.
    /// </exception>
    IReadOnlyList<Group<TGroupKey, int>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, int>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        SumBy(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<IReadOnlyList<Group<TGroupKey, int>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, int>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<IReadOnlyList<Group<TGroupKey, int>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, int>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumByAsync(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    IReadOnlyList<Group<TGroupKey, int?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, int?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when a selector or <paramref name="build"/> is null, or <paramref name="build"/> returns null.
    /// </exception>
    IReadOnlyList<Group<TGroupKey, int?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, int?>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        SumBy(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<IReadOnlyList<Group<TGroupKey, int?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, int?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<IReadOnlyList<Group<TGroupKey, int?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, int?>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumByAsync(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    IReadOnlyList<Group<TGroupKey, long>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, long>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when a selector or <paramref name="build"/> is null, or <paramref name="build"/> returns null.
    /// </exception>
    IReadOnlyList<Group<TGroupKey, long>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, long>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        SumBy(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<IReadOnlyList<Group<TGroupKey, long>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, long>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<IReadOnlyList<Group<TGroupKey, long>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, long>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumByAsync(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    IReadOnlyList<Group<TGroupKey, long?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, long?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when a selector or <paramref name="build"/> is null, or <paramref name="build"/> returns null.
    /// </exception>
    IReadOnlyList<Group<TGroupKey, long?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, long?>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        SumBy(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<IReadOnlyList<Group<TGroupKey, long?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, long?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<IReadOnlyList<Group<TGroupKey, long?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, long?>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumByAsync(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    IReadOnlyList<Group<TGroupKey, float>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, float>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when a selector or <paramref name="build"/> is null, or <paramref name="build"/> returns null.
    /// </exception>
    IReadOnlyList<Group<TGroupKey, float>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, float>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        SumBy(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<IReadOnlyList<Group<TGroupKey, float>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, float>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<IReadOnlyList<Group<TGroupKey, float>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, float>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumByAsync(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    IReadOnlyList<Group<TGroupKey, float?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, float?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when a selector or <paramref name="build"/> is null, or <paramref name="build"/> returns null.
    /// </exception>
    IReadOnlyList<Group<TGroupKey, float?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, float?>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        SumBy(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<IReadOnlyList<Group<TGroupKey, float?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, float?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<IReadOnlyList<Group<TGroupKey, float?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, float?>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumByAsync(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    IReadOnlyList<Group<TGroupKey, double>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, double>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when a selector or <paramref name="build"/> is null, or <paramref name="build"/> returns null.
    /// </exception>
    IReadOnlyList<Group<TGroupKey, double>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, double>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        SumBy(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<IReadOnlyList<Group<TGroupKey, double>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, double>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<IReadOnlyList<Group<TGroupKey, double>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, double>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumByAsync(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    IReadOnlyList<Group<TGroupKey, double?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, double?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when a selector or <paramref name="build"/> is null, or <paramref name="build"/> returns null.
    /// </exception>
    IReadOnlyList<Group<TGroupKey, double?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, double?>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        SumBy(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<IReadOnlyList<Group<TGroupKey, double?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, double?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<IReadOnlyList<Group<TGroupKey, double?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, double?>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumByAsync(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    IReadOnlyList<Group<TGroupKey, decimal>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, decimal>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when a selector or <paramref name="build"/> is null, or <paramref name="build"/> returns null.
    /// </exception>
    IReadOnlyList<Group<TGroupKey, decimal>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, decimal>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        SumBy(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<IReadOnlyList<Group<TGroupKey, decimal>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, decimal>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<IReadOnlyList<Group<TGroupKey, decimal>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, decimal>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumByAsync(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    IReadOnlyList<Group<TGroupKey, decimal?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, decimal?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when a selector or <paramref name="build"/> is null, or <paramref name="build"/> returns null.
    /// </exception>
    IReadOnlyList<Group<TGroupKey, decimal?>> SumBy<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, decimal?>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        SumBy(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<IReadOnlyList<Group<TGroupKey, decimal?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, decimal?>> valueSelector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(SumBy));

    /// <inheritdoc cref="SumBy{TGroupKey}(Expression{Func{TEntity, TGroupKey}}, Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <typeparam name="TGroupKey">The type of the group key.</typeparam>
    /// <param name="keySelector">The key to group by, such as <c>o =&gt; o.Status</c>.</param>
    /// <param name="valueSelector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<IReadOnlyList<Group<TGroupKey, decimal?>>> SumByAsync<TGroupKey>(
        Expression<Func<TEntity, TGroupKey>> keySelector,
        Expression<Func<TEntity, decimal?>> valueSelector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumByAsync(AggregateArguments.Require(keySelector, nameof(keySelector)), AggregateArguments.Require(valueSelector, nameof(valueSelector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);
}
