using RapidRepo.Dtos;
using System.Linq.Expressions;

namespace RapidRepo.Repositories.Interfaces;

// Numeric aggregates: Sum.
// One overload per numeric type, as in LINQ. The members have default implementations, so adding them did not break
// implementations written before 10.2: the specification forms throw NotSupportedException, and the builder forms
// forward to them. ReadOnlyRepositoryBase declares them all; providers override the specification forms.
public partial interface IReadOnlyRepository<TEntity, in TKey>
{
    /// <summary>
    /// Computes the sum of <paramref name="selector"/> over the entities that match the specification.
    /// </summary>
    /// <remarks>
    /// As in LINQ, the sum has the type of the selector, <see langword="null"/> values are skipped, and an empty set
    /// sums to 0, also for a nullable selector. Like LINQ and the database, an <see langword="int"/> or
    /// <see langword="long"/> sum that overflows throws; cast to a wider type to avoid it:
    /// <c>Sum(o =&gt; (long)o.Quantity)</c>.
    /// </remarks>
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The sum.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="selector"/> is null.</exception>
    /// <exception cref="NotSupportedException">
    /// The specification is a distinct projection, or the provider does not support Sum.
    /// </exception>
    int Sum(
        Expression<Func<TEntity, int>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="selector"/> or <paramref name="build"/> is null, or <paramref name="build"/>
    /// returns null.
    /// </exception>
    int Sum(
        Expression<Func<TEntity, int>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Sum(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<int> SumAsync(
        Expression<Func<TEntity, int>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<int> SumAsync(
        Expression<Func<TEntity, int>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    int? Sum(
        Expression<Func<TEntity, int?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="selector"/> or <paramref name="build"/> is null, or <paramref name="build"/>
    /// returns null.
    /// </exception>
    int? Sum(
        Expression<Func<TEntity, int?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Sum(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<int?> SumAsync(
        Expression<Func<TEntity, int?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<int?> SumAsync(
        Expression<Func<TEntity, int?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    long Sum(
        Expression<Func<TEntity, long>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="selector"/> or <paramref name="build"/> is null, or <paramref name="build"/>
    /// returns null.
    /// </exception>
    long Sum(
        Expression<Func<TEntity, long>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Sum(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<long> SumAsync(
        Expression<Func<TEntity, long>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<long> SumAsync(
        Expression<Func<TEntity, long>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    long? Sum(
        Expression<Func<TEntity, long?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="selector"/> or <paramref name="build"/> is null, or <paramref name="build"/>
    /// returns null.
    /// </exception>
    long? Sum(
        Expression<Func<TEntity, long?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Sum(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<long?> SumAsync(
        Expression<Func<TEntity, long?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<long?> SumAsync(
        Expression<Func<TEntity, long?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    float Sum(
        Expression<Func<TEntity, float>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="selector"/> or <paramref name="build"/> is null, or <paramref name="build"/>
    /// returns null.
    /// </exception>
    float Sum(
        Expression<Func<TEntity, float>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Sum(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<float> SumAsync(
        Expression<Func<TEntity, float>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<float> SumAsync(
        Expression<Func<TEntity, float>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    float? Sum(
        Expression<Func<TEntity, float?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="selector"/> or <paramref name="build"/> is null, or <paramref name="build"/>
    /// returns null.
    /// </exception>
    float? Sum(
        Expression<Func<TEntity, float?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Sum(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<float?> SumAsync(
        Expression<Func<TEntity, float?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<float?> SumAsync(
        Expression<Func<TEntity, float?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    double Sum(
        Expression<Func<TEntity, double>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="selector"/> or <paramref name="build"/> is null, or <paramref name="build"/>
    /// returns null.
    /// </exception>
    double Sum(
        Expression<Func<TEntity, double>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Sum(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<double> SumAsync(
        Expression<Func<TEntity, double>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<double> SumAsync(
        Expression<Func<TEntity, double>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    double? Sum(
        Expression<Func<TEntity, double?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="selector"/> or <paramref name="build"/> is null, or <paramref name="build"/>
    /// returns null.
    /// </exception>
    double? Sum(
        Expression<Func<TEntity, double?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Sum(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<double?> SumAsync(
        Expression<Func<TEntity, double?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<double?> SumAsync(
        Expression<Func<TEntity, double?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    decimal Sum(
        Expression<Func<TEntity, decimal>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="selector"/> or <paramref name="build"/> is null, or <paramref name="build"/>
    /// returns null.
    /// </exception>
    decimal Sum(
        Expression<Func<TEntity, decimal>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Sum(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<decimal> SumAsync(
        Expression<Func<TEntity, decimal>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<decimal> SumAsync(
        Expression<Func<TEntity, decimal>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    decimal? Sum(
        Expression<Func<TEntity, decimal?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="selector"/> or <paramref name="build"/> is null, or <paramref name="build"/>
    /// returns null.
    /// </exception>
    decimal? Sum(
        Expression<Func<TEntity, decimal?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Sum(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<decimal?> SumAsync(
        Expression<Func<TEntity, decimal?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Sum));

    /// <inheritdoc cref="Sum(Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <param name="selector">The value to add up, such as <c>o =&gt; o.Total</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<decimal?> SumAsync(
        Expression<Func<TEntity, decimal?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SumAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);
}
