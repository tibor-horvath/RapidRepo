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

    public sealed class Item : BaseEntity<int>;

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
    public void PagedReads_ForwardThePage()
    {
        var reads = new Func<RecordingRepository, object>[]
        {
            repo => repo.GetAllPaged(Condition, 3, 7, Options),
            repo => repo.GetAllPagedAsync(Condition, 3, 7, Options),
            repo => repo.GetAllPaged(Selector, 3, 7, Options),
            repo => repo.GetAllPagedAsync(Selector, 3, 7, Options),
            repo => repo.GetAllPaged(spec => spec.All(), 3, 7, Options),
            repo => repo.GetAllPagedAsync(spec => spec.All(), 3, 7, Options),
            repo => repo.GetAllPaged(spec => spec.All().Select(Selector), 3, 7, Options),
            repo => repo.GetAllPagedAsync(spec => spec.All().Select(Selector), 3, 7, Options),
        };

        foreach (var read in reads)
            SingleCall(read).Page.Should().Be((3, 7));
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
        ("GetAllPaged", repo => repo.GetAllPaged(condition, options: Options)),
        ("GetAllPagedAsync", repo => repo.GetAllPagedAsync(condition, options: Options)),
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
        ("GetAllPaged", repo => repo.GetAllPaged(selector, options: Options)),
        ("GetAllPagedAsync", repo => repo.GetAllPagedAsync(selector, options: Options)),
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
        ("GetAllPaged", (repo, build, _) => repo.GetAllPaged(build, options: Options)),
        ("GetAllPaged", (repo, _, project) => repo.GetAllPaged(project, options: Options)),
        ("GetAllPagedAsync", (repo, build, _) => repo.GetAllPagedAsync(build, options: Options)),
        ("GetAllPagedAsync", (repo, _, project) => repo.GetAllPagedAsync(project, options: Options)),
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
        (int Index, int Size)? Page);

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

        public override int Count(Specification<Item>? specification = null, ReadOptions? options = null) =>
            Record<int>(specification, options);

        public override Task<int> CountAsync(
            Specification<Item>? specification = null,
            ReadOptions? options = null,
            CancellationToken cancellationToken = default) =>
            RecordAsync<int>(specification, options);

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
            Record<IEnumerable<Item>>(specification, options);

        public override IEnumerable<TResult> GetAll<TResult>(
            Specification<Item, TResult> specification,
            ReadOptions? options = null) =>
            Record<IEnumerable<TResult>>(specification, options);

        public override Task<IEnumerable<Item>> GetAllAsync(
            Specification<Item>? specification = null,
            ReadOptions? options = null,
            CancellationToken cancellationToken = default) =>
            RecordAsync<IEnumerable<Item>>(specification, options);

        public override Task<IEnumerable<TResult>> GetAllAsync<TResult>(
            Specification<Item, TResult> specification,
            ReadOptions? options = null,
            CancellationToken cancellationToken = default) =>
            RecordAsync<IEnumerable<TResult>>(specification, options);

        public override Paged<Item> GetAllPaged(
            Specification<Item>? specification = null,
            int pageIndex = 1,
            int pageSize = 10,
            ReadOptions? options = null) =>
            Record<Paged<Item>>(specification, options, (pageIndex, pageSize));

        public override Paged<TResult> GetAllPaged<TResult>(
            Specification<Item, TResult> specification,
            int pageIndex = 1,
            int pageSize = 10,
            ReadOptions? options = null) =>
            Record<Paged<TResult>>(specification, options, (pageIndex, pageSize));

        public override Task<Paged<Item>> GetAllPagedAsync(
            Specification<Item>? specification = null,
            int pageIndex = 1,
            int pageSize = 10,
            ReadOptions? options = null,
            CancellationToken cancellationToken = default) =>
            RecordAsync<Paged<Item>>(specification, options, (pageIndex, pageSize));

        public override Task<Paged<TResult>> GetAllPagedAsync<TResult>(
            Specification<Item, TResult> specification,
            int pageIndex = 1,
            int pageSize = 10,
            ReadOptions? options = null,
            CancellationToken cancellationToken = default) =>
            RecordAsync<Paged<TResult>>(specification, options, (pageIndex, pageSize));

        private T Record<T>(
            Specification<Item>? specification,
            ReadOptions? options,
            (int, int)? page = null,
            [CallerMemberName] string method = "")
        {
            Calls.Add(new Call(method, specification, options, page));
            return default!;
        }

        private Task<T> RecordAsync<T>(
            Specification<Item>? specification,
            ReadOptions? options,
            (int, int)? page = null,
            [CallerMemberName] string method = "") =>
            Task.FromResult(Record<T>(specification, options, page, method));
    }
}
