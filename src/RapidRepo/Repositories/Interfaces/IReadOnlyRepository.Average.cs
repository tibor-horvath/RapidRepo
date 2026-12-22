using RapidRepo.Dtos;
using System.Linq.Expressions;

namespace RapidRepo.Repositories.Interfaces;

// Numeric aggregates: Average.
// One overload per numeric type, as in LINQ. The members have default implementations, so adding them did not break
// implementations written before 10.2: the specification forms throw NotSupportedException, and the builder forms
// forward to them. ReadOnlyRepositoryBase declares them all; providers override the specification forms.
public partial interface IReadOnlyRepository<TEntity, in TKey>
{
    /// <summary>
    /// Computes the average of <paramref name="selector"/> over the entities that match the specification.
    /// </summary>
    /// <remarks>
    /// As in LINQ, the average of <see langword="int"/> and <see langword="long"/> values is a <see langword="double"/>,
    /// and <see langword="null"/> values are skipped. An empty set throws for a non-nullable selector and returns
    /// <see langword="null"/> for a nullable one: <c>Average(r =&gt; (double?)r.Rating)</c>.
    /// </remarks>
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <returns>The average.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="selector"/> is null.</exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when no entity matches and the selector is not nullable.
    /// </exception>
    /// <exception cref="NotSupportedException">
    /// The specification is a distinct projection, or the provider does not support Average.
    /// </exception>
    double Average(
        Expression<Func<TEntity, int>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="selector"/> or <paramref name="build"/> is null, or <paramref name="build"/>
    /// returns null.
    /// </exception>
    double Average(
        Expression<Func<TEntity, int>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Average(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<double> AverageAsync(
        Expression<Func<TEntity, int>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<double> AverageAsync(
        Expression<Func<TEntity, int>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        AverageAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    double? Average(
        Expression<Func<TEntity, int?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="selector"/> or <paramref name="build"/> is null, or <paramref name="build"/>
    /// returns null.
    /// </exception>
    double? Average(
        Expression<Func<TEntity, int?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Average(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<double?> AverageAsync(
        Expression<Func<TEntity, int?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<double?> AverageAsync(
        Expression<Func<TEntity, int?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        AverageAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    double Average(
        Expression<Func<TEntity, long>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="selector"/> or <paramref name="build"/> is null, or <paramref name="build"/>
    /// returns null.
    /// </exception>
    double Average(
        Expression<Func<TEntity, long>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Average(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<double> AverageAsync(
        Expression<Func<TEntity, long>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<double> AverageAsync(
        Expression<Func<TEntity, long>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        AverageAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    double? Average(
        Expression<Func<TEntity, long?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="selector"/> or <paramref name="build"/> is null, or <paramref name="build"/>
    /// returns null.
    /// </exception>
    double? Average(
        Expression<Func<TEntity, long?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Average(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<double?> AverageAsync(
        Expression<Func<TEntity, long?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<double?> AverageAsync(
        Expression<Func<TEntity, long?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        AverageAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    float Average(
        Expression<Func<TEntity, float>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="selector"/> or <paramref name="build"/> is null, or <paramref name="build"/>
    /// returns null.
    /// </exception>
    float Average(
        Expression<Func<TEntity, float>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Average(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<float> AverageAsync(
        Expression<Func<TEntity, float>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<float> AverageAsync(
        Expression<Func<TEntity, float>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        AverageAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    float? Average(
        Expression<Func<TEntity, float?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="selector"/> or <paramref name="build"/> is null, or <paramref name="build"/>
    /// returns null.
    /// </exception>
    float? Average(
        Expression<Func<TEntity, float?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Average(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<float?> AverageAsync(
        Expression<Func<TEntity, float?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<float?> AverageAsync(
        Expression<Func<TEntity, float?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        AverageAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    double Average(
        Expression<Func<TEntity, double>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="selector"/> or <paramref name="build"/> is null, or <paramref name="build"/>
    /// returns null.
    /// </exception>
    double Average(
        Expression<Func<TEntity, double>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Average(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<double> AverageAsync(
        Expression<Func<TEntity, double>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<double> AverageAsync(
        Expression<Func<TEntity, double>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        AverageAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    double? Average(
        Expression<Func<TEntity, double?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="selector"/> or <paramref name="build"/> is null, or <paramref name="build"/>
    /// returns null.
    /// </exception>
    double? Average(
        Expression<Func<TEntity, double?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Average(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<double?> AverageAsync(
        Expression<Func<TEntity, double?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<double?> AverageAsync(
        Expression<Func<TEntity, double?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        AverageAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    decimal Average(
        Expression<Func<TEntity, decimal>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="selector"/> or <paramref name="build"/> is null, or <paramref name="build"/>
    /// returns null.
    /// </exception>
    decimal Average(
        Expression<Func<TEntity, decimal>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Average(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<decimal> AverageAsync(
        Expression<Func<TEntity, decimal>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<decimal> AverageAsync(
        Expression<Func<TEntity, decimal>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        AverageAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    decimal? Average(
        Expression<Func<TEntity, decimal?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="selector"/> or <paramref name="build"/> is null, or <paramref name="build"/>
    /// returns null.
    /// </exception>
    decimal? Average(
        Expression<Func<TEntity, decimal?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null) =>
        Average(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options);

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Specification{TEntity}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="specification">
    /// The specification, or <see langword="null"/> for all entities. Its window applies; its order is used only to
    /// place the window, and its projection is not used.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<decimal?> AverageAsync(
        Expression<Func<TEntity, decimal?>> selector,
        Specification<TEntity>? specification = null,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw AggregateArguments.NotSupported(GetType(), nameof(Average));

    /// <inheritdoc cref="Average(Expression{Func{TEntity, int}}, Func{SpecificationBuilder{TEntity}, Specification{TEntity}}, ReadOptions)" />
    /// <param name="selector">The value to average, such as <c>r =&gt; r.Rating</c>.</param>
    /// <param name="build">
    /// Builds the specification from a <see cref="SpecificationBuilder{TEntity}"/>, for example
    /// <c>spec =&gt; spec.Where(e =&gt; e.IsActive)</c>.
    /// </param>
    /// <param name="options">The read options, or <see langword="null"/> for <see cref="ReadOptions.Default"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    Task<decimal?> AverageAsync(
        Expression<Func<TEntity, decimal?>> selector,
        Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build,
        ReadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        AverageAsync(AggregateArguments.Require(selector, nameof(selector)), AggregateArguments.Build<TEntity, Specification<TEntity>>(build), options, cancellationToken);
}
