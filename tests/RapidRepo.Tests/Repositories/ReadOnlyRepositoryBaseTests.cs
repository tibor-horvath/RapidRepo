using AwesomeAssertions;
using RapidRepo.Dtos;
using RapidRepo.Entities;
using RapidRepo.Repositories;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using EntityBuild = System.Func<
    RapidRepo.Repositories.SpecificationBuilder<RapidRepo.Tests.Repositories.ReadOnlyRepositoryBaseTests.Item>,
    RapidRepo.Repositories.Specification<RapidRepo.Tests.Repositories.ReadOnlyRepositoryBaseTests.Item>>;
using ProjectionBuild = System.Func<
    RapidRepo.Repositories.SpecificationBuilder<RapidRepo.Tests.Repositories.ReadOnlyRepositoryBaseTests.Item>,
    RapidRepo.Repositories.Specification<
        RapidRepo.Tests.Repositories.ReadOnlyRepositoryBaseTests.Item,
        RapidRepo.Tests.Repositories.ReadOnlyRepositoryBaseTests.ItemName>>;

namespace RapidRepo.Tests.Repositories;

/// <summary>
/// The routing and argument rules of <see cref="ReadOnlyRepositoryBase{TEntity, TKey}"/>, tested through a fake
/// provider that records which specification read each shorthand reaches, and with what.
/// </summary>
public class ReadOnlyRepositoryBaseTests
{
    private static readonly ReadOptions Options = new() { IncludeDeleted = true };

    private static readonly Expression<Func<Item, bool>> Condition = e => e.Id > 1;

    private static readonly Expression<Func<Item, ItemName>> Selector = e => new ItemName(e.Id);

    public sealed class Item : BaseEntity<int>
    {
        public int Rank { get; set; }
    }

    public sealed record ItemName(int Id);

    [Fact]
    public void ConditionReads_ForwardTheConditionAsCriteria()
    {
        foreach (var (method, read) in ConditionReads(Condition))
        {
            var call = SingleCall(read);

            call.Method.Should().Be(method);
            call.Specification.Should().NotBeAssignableTo<Specification<Item, ItemName>>(method);
            call.Specification!.Criteria.Should().BeSameAs(Condition, method);
            call.Specification.Order.Should().BeNull(method);
            call.Options.Should().BeSameAs(Options, method);
        }
    }

    [Fact]
    public void ANullCondition_ReadsEveryEntity_ExceptForAny()
    {
        foreach (var (method, read) in ConditionReads(null))
        {
            var repo = new RecordingRepository();

            if (method.StartsWith(nameof(RecordingRepository.Any), StringComparison.Ordinal))
            {
                ((Action)(() => Await(read(repo)))).Should().Throw<ArgumentNullException>(method);
                repo.Calls.Should().BeEmpty(method);
            }
            else
            {
                Await(read(repo));
                repo.Calls.Should().ContainSingle(method).Which.Specification!.Criteria.Should().BeNull(method);
            }
        }
    }

    [Fact]
    public void SelectorReads_ForwardAProjectionWithoutCriteria()
    {
        foreach (var (method, read) in SelectorReads(Selector))
        {
            var call = SingleCall(read);

            call.Method.Should().Be(method);
            var projection = call.Specification.Should().BeOfType<Specification<Item, ItemName>>(method).Subject;
            projection.Selector.Should().BeSameAs(Selector, method);
            projection.Criteria.Should().BeNull(method);
            projection.Order.Should().BeNull(method);
            call.Options.Should().BeSameAs(Options, method);
        }
    }

    [Fact]
    public void ANullSelector_Throws()
    {
        foreach (var (method, read) in SelectorReads(null!))
            ShouldThrowWithoutReading(read, method);
    }

    [Fact]
    public void GetAllPagedAsync_WithANullSelector_FaultsTheTask()
    {
        var read = new RecordingRepository().GetAllPagedAsync<ItemName>(selector: null!);

        read.IsFaulted.Should().BeTrue("paged reads report every failure through the task");
        read.Exception!.InnerException.Should().BeOfType<ArgumentNullException>();
    }

    [Fact]
    public void BuilderReads_RunTheLambdaOnce_AndForwardWhatItReturns()
    {
        var built = Specification<Item>.Where(Condition).OrderBy(e => e.Id);
        var projected = built.Select(Selector);

        foreach (var (method, read) in BuilderReads)
        {
            var runs = 0;
            var call = SingleCall(repo => read(repo, b => { runs++; return built; }, b => { runs++; return projected; }));

            runs.Should().Be(1, method);
            call.Method.Should().Be(method);
            call.Specification.Should().Match(s => s == built || s == projected, method);
            call.Options.Should().BeSameAs(Options, method);
        }
    }

    [Fact]
    public void ANullBuilder_OrABuilderReturningNull_Throws()
    {
        foreach (var (method, read) in BuilderReads)
        {
            ShouldThrowWithoutReading(repo => read(repo, null!, null!), method);
            ShouldThrowWithoutReading(repo => read(repo, _ => null!, _ => null!), method);
        }
    }

    [Fact]
    public void PagedReads_CountTheMatches_ThenReadTheWindowOfThePage()
    {
        var reads = new (string Count, string Read, Func<RecordingRepository, object> Page)[]
        {
            ("Count", "GetAll", repo => repo.GetAllPaged(Condition, 3, 7, Options)),
            ("CountAsync", "GetAllAsync", repo => repo.GetAllPagedAsync(Condition, 3, 7, Options)),
            ("Count", "GetAll", repo => repo.GetAllPaged(Selector, 3, 7, Options)),
            ("CountAsync", "GetAllAsync", repo => repo.GetAllPagedAsync(Selector, 3, 7, Options)),
            ("Count", "GetAll", repo => repo.GetAllPaged(spec => spec.Where(Condition), 3, 7, Options)),
            ("CountAsync", "GetAllAsync", repo => repo.GetAllPagedAsync(spec => spec.Where(Condition), 3, 7, Options)),
            ("Count", "GetAll", repo => repo.GetAllPaged(spec => spec.All().Select(Selector), 3, 7, Options)),
            ("CountAsync", "GetAllAsync", repo => repo.GetAllPagedAsync(spec => spec.All().Select(Selector), 3, 7, Options)),
        };

        foreach (var (count, read, page) in reads)
        {
            var repo = new RecordingRepository();
            Await(page(repo));

            repo.Calls.Select(c => c.Method).Should().Equal(count, read);
            var (counted, windowed) = (repo.Calls[0].Specification!, repo.Calls[1].Specification!);
            counted.IsWindowed.Should().BeFalse("the total counts every match");
            windowed.Offset.Should().Be(14);
            windowed.Limit.Should().Be(7);
            windowed.Criteria.Should().Be(counted.Criteria);
            repo.Calls.Should().OnlyContain(c => c.Options == Options);
        }
    }

    [Fact]
    public void SliceReads_ReadOneItemMoreThanThePage_WithoutCounting()
    {
        var reads = new (string Read, Func<RecordingRepository, object> Slice)[]
        {
            ("GetAll", repo => repo.GetSlice(Specification<Item>.Where(Condition), 3, 7, Options)),
            ("GetAllAsync", repo => repo.GetSliceAsync(Specification<Item>.Where(Condition), 3, 7, Options)),
            ("GetAll", repo => repo.GetSlice(spec => spec.All().Select(Selector), 3, 7, Options)),
            ("GetAllAsync", repo => repo.GetSliceAsync(spec => spec.All().Select(Selector), 3, 7, Options)),
        };

        foreach (var (method, slice) in reads)
        {
            var call = SingleCall(slice);

            call.Method.Should().Be(method);
            call.Specification!.Offset.Should().Be(14);
            call.Specification.Limit.Should().Be(8);
        }
    }

    [Fact]
    public void PagedReads_RejectWindowedAndDistinctSpecifications()
    {
        var windowed = Specification<Item>.Where(Condition).Take(5);
        var distinct = new Specification<Item>().Select(e => e.Id).Distinct();

        var reads = new (Type Exception, Func<RecordingRepository, object> Read)[]
        {
            (typeof(ArgumentException), repo => repo.GetAllPaged(windowed)),
            (typeof(ArgumentException), repo => repo.GetAllPagedAsync(windowed)),
            (typeof(ArgumentException), repo => repo.GetSlice(windowed)),
            (typeof(ArgumentException), repo => repo.GetSliceAfter(windowed, after: null)),
            (typeof(NotSupportedException), repo => repo.GetAllPaged(distinct)),
            (typeof(NotSupportedException), repo => repo.GetSlice(distinct)),
            (typeof(NotSupportedException), repo => repo.GetSliceAfterAsync(distinct, after: null)),
        };

        foreach (var (exception, read) in reads)
        {
            var repo = new RecordingRepository();

            ((Action)(() => Await(read(repo)))).Should().Throw<Exception>().Which.Should().BeOfType(exception);
            repo.Calls.Should().BeEmpty();
        }
    }

    [Fact]
    public void SliceReads_RejectAPageSizeWithNoRoomForTheExtraItem()
    {
        var repo = new RecordingRepository();

        ((Action)(() => repo.GetSlice(pageSize: int.MaxValue))).Should().Throw<ArgumentOutOfRangeException>();
        ((Action)(() => repo.GetSliceAfter(specification: null, after: null, pageSize: int.MaxValue)))
            .Should().Throw<ArgumentOutOfRangeException>();
        repo.Calls.Should().BeEmpty();
    }

    [Fact]
    public void KeysetReads_OrderByTheSpecification_ThenById_AndReadOneItemMoreThanThePage()
    {
        var call = SingleCall(repo => repo.GetSliceAfter(spec => spec.Where(Condition).OrderByDescending(e => e.Rank), after: null, pageSize: 7));

        call.Method.Should().Be("GetAll");
        call.Specification!.Criteria.Should().Be(Condition, "the first slice has no cursor to seek past");
        call.Specification.Order!.Keys.Select(k => (k.Key.ToString(), k.Descending))
            .Should().Equal(("e => e.Rank", true), ("e => e.Id", false));
        call.Specification.Limit.Should().Be(8);
        call.Specification.Offset.Should().BeNull("keyset reads seek instead of skipping");
    }

    [Fact]
    public void AggregateBuilderReads_ForwardTheSelector_AndRunTheBuilderOnce()
    {
        Expression<Func<Item, int>> rank = e => e.Rank;
        var built = Specification<Item>.Where(Condition);

        var reads = new (string Method, Func<RecordingRepository, Func<SpecificationBuilder<Item>, Specification<Item>>, object> Read)[]
        {
            ("Max", (repo, build) => repo.Max(rank, build, Options)),
            ("MaxAsync", (repo, build) => repo.MaxAsync(rank, build, Options)),
            ("Min", (repo, build) => repo.Min(rank, build, Options)),
            ("MinAsync", (repo, build) => repo.MinAsync(rank, build, Options)),
        };

        foreach (var (method, read) in reads)
        {
            var runs = 0;
            var call = SingleCall(repo => read(repo, _ => { runs++; return built; }));

            runs.Should().Be(1, method);
            call.Method.Should().Be(method);
            call.Specification.Should().BeSameAs(built, method);
            call.Selector.Should().BeSameAs(rank, method);
            call.Options.Should().BeSameAs(Options, method);
        }
    }

    [Fact]
    public void AggregateBuilderReads_RejectANullSelector_BeforeRunningTheBuilder()
    {
        var runs = 0;
        Specification<Item> Build(SpecificationBuilder<Item> spec) { runs++; return spec.All(); }

        var reads = new Func<RecordingRepository, object>[]
        {
            repo => repo.Max<int>(null!, Build),
            repo => repo.MaxAsync<int>(null!, Build),
            repo => repo.Min<int>(null!, Build),
            repo => repo.MinAsync<int>(null!, Build),
        };

        foreach (var read in reads)
            ShouldThrowWithoutReading(read, "a null selector");

        runs.Should().Be(0);
    }

    [Fact]
    public void NumericAndGroupedBuilderReads_ForwardTheSelector_AndRunTheBuilderOnce()
    {
        Expression<Func<Item, int>> rank = e => e.Rank;
        Expression<Func<Item, decimal?>> price = e => e.Rank;
        Expression<Func<Item, long>> wide = e => e.Rank;
        var built = Specification<Item>.Where(Condition);

        var reads = new (string Method, LambdaExpression Selector, Func<RecordingRepository, EntityBuild, object> Read)[]
        {
            ("Sum", rank, (repo, build) => repo.Sum(rank, build, Options)),
            ("SumAsync", rank, (repo, build) => repo.SumAsync(rank, build, Options)),
            ("Average", price, (repo, build) => repo.Average(price, build, Options)!),
            ("AverageAsync", price, (repo, build) => repo.AverageAsync(price, build, Options)),
            ("CountBy", rank, (repo, build) => repo.CountBy(rank, build, Options)),
            ("CountByAsync", rank, (repo, build) => repo.CountByAsync(rank, build, Options)),
            ("SumBy", wide, (repo, build) => repo.SumBy(rank, wide, build, Options)),
            ("SumByAsync", wide, (repo, build) => repo.SumByAsync(rank, wide, build, Options)),
        };

        foreach (var (method, selector, read) in reads)
        {
            var runs = 0;
            var call = SingleCall(repo => read(repo, _ => { runs++; return built; }) ?? new object());

            runs.Should().Be(1, method);
            call.Method.Should().Be(method);
            call.Specification.Should().BeSameAs(built, method);
            call.Selector.Should().BeSameAs(selector, method);
            call.Options.Should().BeSameAs(Options, method);
        }
    }

    [Fact]
    public void NumericAndGroupedBuilderReads_RejectANullSelector_BeforeRunningTheBuilder()
    {
        var runs = 0;
        Specification<Item> Build(SpecificationBuilder<Item> spec) { runs++; return spec.All(); }

        var reads = new Func<RecordingRepository, object>[]
        {
            repo => repo.Sum((Expression<Func<Item, int>>)null!, Build),
            repo => repo.AverageAsync((Expression<Func<Item, double>>)null!, Build),
            repo => repo.CountBy<int>(null!, Build),
            repo => repo.SumByAsync<int>(null!, e => e.Rank, Build),
            repo => repo.SumBy(e => e.Rank, (Expression<Func<Item, float?>>)null!, Build),
        };

        foreach (var read in reads)
            ShouldThrowWithoutReading(read, "a null selector");

        runs.Should().Be(0);
    }

    [Fact]
    public void NumericAndGroupedAggregates_ThrowNotSupported_UntilTheProviderOverridesThem()
    {
        var repo = new RecordingRepository();
        RapidRepo.Repositories.Interfaces.IReadOnlyRepository<Item, int> contract = repo;

        var reads = new Func<object>[]
        {
            () => repo.Sum(e => (double)e.Rank),
            () => repo.SumAsync(e => (double)e.Rank, spec => spec.All()),
            () => contract.Average(e => (long)e.Rank)!,
            () => contract.SumBy(e => e.Rank, e => e.Rank, spec => spec.All()),
        };

        foreach (var read in reads)
            ((Action)(() => Await(read()))).Should().Throw<NotSupportedException>().WithMessage("*RecordingRepository*");

        repo.Calls.Should().BeEmpty();
    }

    [Fact]
    public void IdReads_ForwardAnIdCriterion_ToTheMatchingSpecificationRead()
    {
        var reads = new (string Method, Func<RecordingRepository, object> Read)[]
        {
            ("Any", repo => repo.ExistsById(2, Options)),
            ("AnyAsync", repo => repo.ExistsByIdAsync(2, Options)),
            ("GetFirstOrDefault", repo => repo.GetById(2, Options)!),
            ("GetFirstOrDefaultAsync", repo => repo.GetByIdAsync(2, Options)),
            ("GetFirstOrDefault", repo => repo.GetById(2, Selector, Options)!),
            ("GetFirstOrDefaultAsync", repo => repo.GetByIdAsync(2, Selector, Options)),
            ("GetAll", repo => repo.GetByIds([2], Options)),
            ("GetAllAsync", repo => repo.GetByIdsAsync([2], Options)),
            ("GetAll", repo => repo.GetByIds([2], Selector, Options)),
            ("GetAllAsync", repo => repo.GetByIdsAsync([2], Selector, Options)),
        };

        foreach (var (method, read) in reads)
        {
            var call = SingleCall(read);

            call.Method.Should().Be(method);
            var matches = call.Specification!.Criteria!.Compile();
            matches(new Item { Id = 2 }).Should().BeTrue(method);
            matches(new Item { Id = 3 }).Should().BeFalse(method);
            call.Options.Should().BeSameAs(Options, method);

            if (call.Specification is Specification<Item, ItemName> projection)
                projection.Selector.Should().BeSameAs(Selector, method);
        }
    }

    [Fact]
    public async Task GetByIds_WithNoIds_ReturnsNothing_WithoutReading()
    {
        var repo = new RecordingRepository();

        repo.GetByIds([]).Should().BeEmpty();
        repo.GetByIds([], Selector).Should().BeEmpty();
        (await repo.GetByIdsAsync([])).Should().BeEmpty();
        (await repo.GetByIdsAsync([], Selector)).Should().BeEmpty();

        repo.Calls.Should().BeEmpty();
    }

    [Fact]
    public void GetByIds_EnumeratesTheIdsOnce()
    {
        var enumerations = 0;

        IEnumerable<int> Ids()
        {
            enumerations++;
            yield return 2;
        }

        var call = SingleCall(repo => repo.GetByIds(Ids()));

        enumerations.Should().Be(1);
        call.Specification!.Criteria!.Compile()(new Item { Id = 2 }).Should().BeTrue();
    }

    [Fact]
    public void IdReads_RejectNullArguments()
    {
        var reads = new (string Name, Func<RecordingRepository, object> Read)[]
        {
            ("GetByIds", repo => repo.GetByIds(null!)),
            ("GetByIdsAsync", repo => repo.GetByIdsAsync(null!)),
            ("GetByIds selector", repo => repo.GetByIds([], (Expression<Func<Item, ItemName>>)null!)),
            ("GetByIdsAsync selector", repo => repo.GetByIdsAsync([], (Expression<Func<Item, ItemName>>)null!)),
            ("GetById selector", repo => repo.GetById(2, (Expression<Func<Item, ItemName>>)null!)!),
            ("GetByIdAsync selector", repo => repo.GetByIdAsync(2, (Expression<Func<Item, ItemName>>)null!)),
        };

        foreach (var (name, read) in reads)
            ShouldThrowWithoutReading(read, name);
    }

    private static IEnumerable<(string Method, Func<RecordingRepository, object> Read)> ConditionReads(
        Expression<Func<Item, bool>>? condition) =>
    [
        ("Any", repo => repo.Any(condition!, Options)),
        ("AnyAsync", repo => repo.AnyAsync(condition!, Options)),
        ("Count", repo => repo.Count(condition, Options)),
        ("CountAsync", repo => repo.CountAsync(condition, Options)),
        ("GetFirstOrDefault", repo => repo.GetFirstOrDefault(condition, Options)!),
        ("GetFirstOrDefaultAsync", repo => repo.GetFirstOrDefaultAsync(condition, Options)),
        ("GetFirst", repo => repo.GetFirst(condition, Options)),
        ("GetFirstAsync", repo => repo.GetFirstAsync(condition, Options)),
        ("GetSingleOrDefault", repo => repo.GetSingleOrDefault(condition, Options)!),
        ("GetSingleOrDefaultAsync", repo => repo.GetSingleOrDefaultAsync(condition, Options)),
        ("GetSingle", repo => repo.GetSingle(condition, Options)),
        ("GetSingleAsync", repo => repo.GetSingleAsync(condition, Options)),
        ("GetAll", repo => repo.GetAll(condition, Options)),
        ("GetAllAsync", repo => repo.GetAllAsync(condition, Options)),
    ];

    private static IEnumerable<(string Method, Func<RecordingRepository, object> Read)> SelectorReads(
        Expression<Func<Item, ItemName>> selector) =>
    [
        ("GetFirstOrDefault", repo => repo.GetFirstOrDefault(selector, Options)!),
        ("GetFirstOrDefaultAsync", repo => repo.GetFirstOrDefaultAsync(selector, Options)),
        ("GetFirst", repo => repo.GetFirst(selector, Options)),
        ("GetFirstAsync", repo => repo.GetFirstAsync(selector, Options)),
        ("GetSingleOrDefault", repo => repo.GetSingleOrDefault(selector, Options)!),
        ("GetSingleOrDefaultAsync", repo => repo.GetSingleOrDefaultAsync(selector, Options)),
        ("GetSingle", repo => repo.GetSingle(selector, Options)),
        ("GetSingleAsync", repo => repo.GetSingleAsync(selector, Options)),
        ("GetAll", repo => repo.GetAll(selector, Options)),
        ("GetAllAsync", repo => repo.GetAllAsync(selector, Options)),
    ];

    /// <summary>
    /// Every builder read. Each takes an entity builder and a projecting builder, and passes on the one its overload
    /// accepts.
    /// </summary>
    private static readonly (string Method, Func<RecordingRepository, EntityBuild, ProjectionBuild, object> Read)[]
        BuilderReads =
    [
        ("Any", (repo, build, _) => repo.Any(build, Options)),
        ("AnyAsync", (repo, build, _) => repo.AnyAsync(build, Options)),
        ("Count", (repo, build, _) => repo.Count(build, Options)),
        ("CountAsync", (repo, build, _) => repo.CountAsync(build, Options)),
        ("GetFirstOrDefault", (repo, build, _) => repo.GetFirstOrDefault(build, Options)!),
        ("GetFirstOrDefault", (repo, _, project) => repo.GetFirstOrDefault(project, Options)!),
        ("GetFirstOrDefaultAsync", (repo, build, _) => repo.GetFirstOrDefaultAsync(build, Options)),
        ("GetFirstOrDefaultAsync", (repo, _, project) => repo.GetFirstOrDefaultAsync(project, Options)),
        ("GetFirst", (repo, build, _) => repo.GetFirst(build, Options)),
        ("GetFirst", (repo, _, project) => repo.GetFirst(project, Options)),
        ("GetFirstAsync", (repo, build, _) => repo.GetFirstAsync(build, Options)),
        ("GetFirstAsync", (repo, _, project) => repo.GetFirstAsync(project, Options)),
        ("GetSingleOrDefault", (repo, build, _) => repo.GetSingleOrDefault(build, Options)!),
        ("GetSingleOrDefault", (repo, _, project) => repo.GetSingleOrDefault(project, Options)!),
        ("GetSingleOrDefaultAsync", (repo, build, _) => repo.GetSingleOrDefaultAsync(build, Options)),
        ("GetSingleOrDefaultAsync", (repo, _, project) => repo.GetSingleOrDefaultAsync(project, Options)),
        ("GetSingle", (repo, build, _) => repo.GetSingle(build, Options)),
        ("GetSingle", (repo, _, project) => repo.GetSingle(project, Options)),
        ("GetSingleAsync", (repo, build, _) => repo.GetSingleAsync(build, Options)),
        ("GetSingleAsync", (repo, _, project) => repo.GetSingleAsync(project, Options)),
        ("GetAll", (repo, build, _) => repo.GetAll(build, Options)),
        ("GetAll", (repo, _, project) => repo.GetAll(project, Options)),
        ("GetAllAsync", (repo, build, _) => repo.GetAllAsync(build, Options)),
        ("GetAllAsync", (repo, _, project) => repo.GetAllAsync(project, Options)),
    ];

    private static Call SingleCall(Func<RecordingRepository, object> read)
    {
        var repo = new RecordingRepository();

        Await(read(repo));

        return repo.Calls.Should().ContainSingle().Subject;
    }

    private static void ShouldThrowWithoutReading(Func<RecordingRepository, object> read, string because)
    {
        var repo = new RecordingRepository();

        ((Action)(() => Await(read(repo)))).Should().Throw<ArgumentNullException>(because);
        repo.Calls.Should().BeEmpty(because);
    }

    /// <summary>Waits for an async read, so its failure surfaces the same way as a sync one's.</summary>
    private static void Await(object result)
    {
        if (result is Task task)
            task.GetAwaiter().GetResult();
    }

    private sealed record Call(
        string Method,
        Specification<Item>? Specification,
        ReadOptions? Options,
        LambdaExpression? Selector = null);

    /// <summary>
    /// Implements only the specification reads, recording each call. Results are default values: the tests check
    /// the routing, not what a provider reads.
    /// </summary>
    private sealed class RecordingRepository : ReadOnlyRepositoryBase<Item, int>
    {
        public List<Call> Calls { get; } = [];

        public override bool Any(Specification<Item>? specification = null, ReadOptions? options = null) =>
            Record<bool>(specification, options);

        public override Task<bool> AnyAsync(
            Specification<Item>? specification = null,
            ReadOptions? options = null,
            CancellationToken cancellationToken = default) =>
            RecordAsync<bool>(specification, options);

        public override long Count(Specification<Item>? specification = null, ReadOptions? options = null) =>
            Record<long>(specification, options);

        public override Task<long> CountAsync(
            Specification<Item>? specification = null,
            ReadOptions? options = null,
            CancellationToken cancellationToken = default) =>
            RecordAsync<long>(specification, options);

        public override TValue Max<TValue>(
            Expression<Func<Item, TValue>> selector,
            Specification<Item>? specification = null,
            ReadOptions? options = null) =>
            Record<TValue>(specification, options, selector);

        public override Task<TValue> MaxAsync<TValue>(
            Expression<Func<Item, TValue>> selector,
            Specification<Item>? specification = null,
            ReadOptions? options = null,
            CancellationToken cancellationToken = default) =>
            RecordAsync<TValue>(specification, options, selector);

        public override TValue Min<TValue>(
            Expression<Func<Item, TValue>> selector,
            Specification<Item>? specification = null,
            ReadOptions? options = null) =>
            Record<TValue>(specification, options, selector);

        public override Task<TValue> MinAsync<TValue>(
            Expression<Func<Item, TValue>> selector,
            Specification<Item>? specification = null,
            ReadOptions? options = null,
            CancellationToken cancellationToken = default) =>
            RecordAsync<TValue>(specification, options, selector);

        public override int Sum(
            Expression<Func<Item, int>> selector,
            Specification<Item>? specification = null,
            ReadOptions? options = null) =>
            Record<int>(specification, options, selector);

        public override Task<int> SumAsync(
            Expression<Func<Item, int>> selector,
            Specification<Item>? specification = null,
            ReadOptions? options = null,
            CancellationToken cancellationToken = default) =>
            RecordAsync<int>(specification, options, selector);

        public override decimal? Average(
            Expression<Func<Item, decimal?>> selector,
            Specification<Item>? specification = null,
            ReadOptions? options = null) =>
            Record<decimal?>(specification, options, selector);

        public override Task<decimal?> AverageAsync(
            Expression<Func<Item, decimal?>> selector,
            Specification<Item>? specification = null,
            ReadOptions? options = null,
            CancellationToken cancellationToken = default) =>
            RecordAsync<decimal?>(specification, options, selector);

        public override IReadOnlyList<Group<TGroupKey, long>> CountBy<TGroupKey>(
            Expression<Func<Item, TGroupKey>> keySelector,
            Specification<Item>? specification = null,
            ReadOptions? options = null) =>
            Record<IReadOnlyList<Group<TGroupKey, long>>>(specification, options, keySelector);

        public override Task<IReadOnlyList<Group<TGroupKey, long>>> CountByAsync<TGroupKey>(
            Expression<Func<Item, TGroupKey>> keySelector,
            Specification<Item>? specification = null,
            ReadOptions? options = null,
            CancellationToken cancellationToken = default) =>
            RecordAsync<IReadOnlyList<Group<TGroupKey, long>>>(specification, options, keySelector);

        // Records the value selector: the key selector is checked by the CountBy rows.
        public override IReadOnlyList<Group<TGroupKey, long>> SumBy<TGroupKey>(
            Expression<Func<Item, TGroupKey>> keySelector,
            Expression<Func<Item, long>> valueSelector,
            Specification<Item>? specification = null,
            ReadOptions? options = null) =>
            Record<IReadOnlyList<Group<TGroupKey, long>>>(specification, options, valueSelector);

        public override Task<IReadOnlyList<Group<TGroupKey, long>>> SumByAsync<TGroupKey>(
            Expression<Func<Item, TGroupKey>> keySelector,
            Expression<Func<Item, long>> valueSelector,
            Specification<Item>? specification = null,
            ReadOptions? options = null,
            CancellationToken cancellationToken = default) =>
            RecordAsync<IReadOnlyList<Group<TGroupKey, long>>>(specification, options, valueSelector);

        public override Item? GetFirstOrDefault(Specification<Item>? specification = null, ReadOptions? options = null) =>
            Record<Item?>(specification, options);

        public override TResult? GetFirstOrDefault<TResult>(
            Specification<Item, TResult> specification,
            ReadOptions? options = null)
            where TResult : default =>
            Record<TResult?>(specification, options);

        public override Task<Item?> GetFirstOrDefaultAsync(
            Specification<Item>? specification = null,
            ReadOptions? options = null,
            CancellationToken cancellationToken = default) =>
            RecordAsync<Item?>(specification, options);

        public override Task<TResult?> GetFirstOrDefaultAsync<TResult>(
            Specification<Item, TResult> specification,
            ReadOptions? options = null,
            CancellationToken cancellationToken = default)
            where TResult : default =>
            RecordAsync<TResult?>(specification, options);

        public override Item GetFirst(Specification<Item>? specification = null, ReadOptions? options = null) =>
            Record<Item>(specification, options);

        public override TResult GetFirst<TResult>(Specification<Item, TResult> specification, ReadOptions? options = null) =>
            Record<TResult>(specification, options);

        public override Task<Item> GetFirstAsync(
            Specification<Item>? specification = null,
            ReadOptions? options = null,
            CancellationToken cancellationToken = default) =>
            RecordAsync<Item>(specification, options);

        public override Task<TResult> GetFirstAsync<TResult>(
            Specification<Item, TResult> specification,
            ReadOptions? options = null,
            CancellationToken cancellationToken = default) =>
            RecordAsync<TResult>(specification, options);

        public override Item? GetSingleOrDefault(Specification<Item>? specification = null, ReadOptions? options = null) =>
            Record<Item?>(specification, options);

        public override TResult? GetSingleOrDefault<TResult>(
            Specification<Item, TResult> specification,
            ReadOptions? options = null)
            where TResult : default =>
            Record<TResult?>(specification, options);

        public override Task<Item?> GetSingleOrDefaultAsync(
            Specification<Item>? specification = null,
            ReadOptions? options = null,
            CancellationToken cancellationToken = default) =>
            RecordAsync<Item?>(specification, options);

        public override Task<TResult?> GetSingleOrDefaultAsync<TResult>(
            Specification<Item, TResult> specification,
            ReadOptions? options = null,
            CancellationToken cancellationToken = default)
            where TResult : default =>
            RecordAsync<TResult?>(specification, options);

        public override Item GetSingle(Specification<Item>? specification = null, ReadOptions? options = null) =>
            Record<Item>(specification, options);

        public override TResult GetSingle<TResult>(Specification<Item, TResult> specification, ReadOptions? options = null) =>
            Record<TResult>(specification, options);

        public override Task<Item> GetSingleAsync(
            Specification<Item>? specification = null,
            ReadOptions? options = null,
            CancellationToken cancellationToken = default) =>
            RecordAsync<Item>(specification, options);

        public override Task<TResult> GetSingleAsync<TResult>(
            Specification<Item, TResult> specification,
            ReadOptions? options = null,
            CancellationToken cancellationToken = default) =>
            RecordAsync<TResult>(specification, options);

        public override IEnumerable<Item> GetAll(Specification<Item>? specification = null, ReadOptions? options = null) =>
            RecordEmpty<Item>(specification, options);

        public override IEnumerable<TResult> GetAll<TResult>(
            Specification<Item, TResult> specification,
            ReadOptions? options = null) =>
            RecordEmpty<TResult>(specification, options);

        public override Task<IEnumerable<Item>> GetAllAsync(
            Specification<Item>? specification = null,
            ReadOptions? options = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(RecordEmpty<Item>(specification, options));

        public override Task<IEnumerable<TResult>> GetAllAsync<TResult>(
            Specification<Item, TResult> specification,
            ReadOptions? options = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(RecordEmpty<TResult>(specification, options));

        private T Record<T>(
            Specification<Item>? specification,
            ReadOptions? options,
            LambdaExpression? selector = null,
            [CallerMemberName] string method = "")
        {
            Calls.Add(new Call(method, specification, options, selector));
            return default!;
        }

        private Task<T> RecordAsync<T>(
            Specification<Item>? specification,
            ReadOptions? options,
            LambdaExpression? selector = null,
            [CallerMemberName] string method = "") =>
            Task.FromResult(Record<T>(specification, options, selector, method));

        private IEnumerable<T> RecordEmpty<T>(
            Specification<Item>? specification,
            ReadOptions? options,
            [CallerMemberName] string method = "")
        {
            Record<object>(specification, options, method: method);
            return [];
        }
    }
}
