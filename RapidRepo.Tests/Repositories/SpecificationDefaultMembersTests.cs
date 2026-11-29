using AwesomeAssertions;
using RapidRepo.Dtos;
using RapidRepo.Entities;
using RapidRepo.Repositories;
using RapidRepo.Repositories.Interfaces;
using System.Linq.Expressions;

namespace RapidRepo.Tests.Repositories;

/// <summary>
/// A repository written against 9.4, before specifications existed, implements only the condition overloads. The
/// default interface members must forward specification reads to them.
/// </summary>
public class SpecificationDefaultMembersTests
{
    public sealed class Item : BaseEntity<int>
    {
        public string Name { get; init; } = "";
        public int Rank { get; init; }
    }

    public sealed record Label(string Name);

    private static readonly Item[] Items =
    [
        new() { Id = 1, Name = "c", Rank = 3 },
        new() { Id = 2, Name = "a", Rank = 1 },
        new() { Id = 3, Name = "b", Rank = 2 },
        new() { Id = 4, Name = "d", Rank = 4 },
    ];

    private readonly IReadOnlyRepository<Item, int> _repository = new LegacyRepository(Items);

    private static readonly Specification<Item> RankAboveOne =
        Specification<Item>.Where(i => i.Rank > 1).OrderByDescending(i => i.Rank);

    [Fact]
    public async Task AnyAndCount_UseTheCriteria()
    {
        _repository.Any(RankAboveOne).Should().BeTrue();
        _repository.Any(Specification<Item>.Where(i => i.Rank > 9)).Should().BeFalse();
        _repository.Any(new Specification<Item>()).Should().BeTrue();
        (await _repository.AnyAsync(RankAboveOne)).Should().BeTrue();

        _repository.Count(RankAboveOne).Should().Be(3);
        _repository.Count(new Specification<Item>()).Should().Be(4);
        (await _repository.CountAsync(RankAboveOne)).Should().Be(3);
    }

    [Fact]
    public async Task GetFirst_UsesTheOrder()
    {
        _repository.GetFirst(RankAboveOne).Name.Should().Be("d");
        _repository.GetFirstOrDefault(RankAboveOne)!.Name.Should().Be("d");
        _repository.GetFirst(RankAboveOne.Select(i => new Label(i.Name))).Name.Should().Be("d");
        _repository.GetFirstOrDefault(RankAboveOne.Select(i => new Label(i.Name)))!.Name.Should().Be("d");

        (await _repository.GetFirstAsync(RankAboveOne)).Name.Should().Be("d");
        (await _repository.GetFirstOrDefaultAsync(RankAboveOne))!.Name.Should().Be("d");
        (await _repository.GetFirstAsync(RankAboveOne.Select(i => new Label(i.Name)))).Name.Should().Be("d");
        (await _repository.GetFirstOrDefaultAsync(RankAboveOne.Select(i => new Label(i.Name))))!.Name.Should().Be("d");
    }

    [Fact]
    public async Task GetSingle_UsesTheCriteria()
    {
        var rankTwo = Specification<Item>.Where(i => i.Rank == 2);

        _repository.GetSingle(rankTwo).Name.Should().Be("b");
        _repository.GetSingleOrDefault(rankTwo)!.Name.Should().Be("b");
        _repository.GetSingle(rankTwo.Select(i => new Label(i.Name))).Name.Should().Be("b");
        _repository.GetSingleOrDefault(rankTwo.Select(i => new Label(i.Name)))!.Name.Should().Be("b");

        (await _repository.GetSingleAsync(rankTwo)).Name.Should().Be("b");
        (await _repository.GetSingleOrDefaultAsync(rankTwo))!.Name.Should().Be("b");
        (await _repository.GetSingleAsync(rankTwo.Select(i => new Label(i.Name)))).Name.Should().Be("b");
        (await _repository.GetSingleOrDefaultAsync(rankTwo.Select(i => new Label(i.Name))))!.Name.Should().Be("b");
    }

    [Fact]
    public async Task GetAll_UsesCriteriaOrderAndSelector()
    {
        _repository.GetAll(RankAboveOne).Select(i => i.Name).Should().Equal("d", "c", "b");
        _repository.GetAll(RankAboveOne.Select(i => new Label(i.Name))).Select(l => l.Name).Should().Equal("d", "c", "b");
        (await _repository.GetAllAsync(RankAboveOne)).Select(i => i.Name).Should().Equal("d", "c", "b");
        (await _repository.GetAllAsync(RankAboveOne.Select(i => new Label(i.Name))))
            .Select(l => l.Name).Should().Equal("d", "c", "b");
    }

    [Fact]
    public async Task GetAllPaged_PagesInTheSpecificationOrder()
    {
        Names(_repository.GetAllPaged(RankAboveOne, pageIndex: 2, pageSize: 2)).Should().Equal("b");
        Names(_repository.GetAllPaged(RankAboveOne.Select(i => new Label(i.Name)), 1, 2)).Should().Equal("d", "c");
        Names(await _repository.GetAllPagedAsync(RankAboveOne, 1, 2)).Should().Equal("d", "c");
        Names(await _repository.GetAllPagedAsync(RankAboveOne.Select(i => new Label(i.Name)), 2, 2)).Should().Equal("b");

        _repository.GetAllPaged(RankAboveOne, 1, 2).TotalCount.Should().Be(3);
    }

    [Fact]
    public void NullSpecification_Throws()
    {
        var act = () => _repository.GetAll((Specification<Item>)null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public async Task BuilderReads_InferTheEntityType_AndForward()
    {
        _repository.Any(spec => spec.Where(i => i.Rank > 3)).Should().BeTrue();
        _repository.Count(spec => spec.All()).Should().Be(4);
        _repository.GetFirst(spec => spec.OrderByDescending(i => i.Rank)).Name.Should().Be("d");
        _repository.GetFirstOrDefault(spec => spec.Where(i => i.Rank > 9)).Should().BeNull();
        _repository.GetSingle(spec => spec.Where(i => i.Rank == 2)).Name.Should().Be("b");
        _repository.GetSingleOrDefault(spec => spec.Where(i => i.Rank == 2).Select(i => new Label(i.Name)))!
            .Name.Should().Be("b");
        _repository.GetAll(spec => spec.Where(i => i.Rank > 1).OrderBy(i => i.Rank)).Select(i => i.Name)
            .Should().Equal("b", "c", "d");
        _repository.GetAll(spec => spec.OrderBy(i => i.Rank).Select(i => new Label(i.Name))).Select(l => l.Name)
            .Should().Equal("a", "b", "c", "d");
        Names(_repository.GetAllPaged(spec => spec.OrderBy(i => i.Rank), pageIndex: 2, pageSize: 3)).Should().Equal("d");
        Names(_repository.GetAllPaged(spec => spec.OrderBy(i => i.Rank).Select(i => new Label(i.Name)), 1, 2))
            .Should().Equal("a", "b");

        (await _repository.AnyAsync(spec => spec.All())).Should().BeTrue();
        (await _repository.CountAsync(spec => spec.Where(i => i.Rank > 1))).Should().Be(3);
        (await _repository.GetFirstAsync(spec => spec.OrderBy(i => i.Rank))).Name.Should().Be("a");
        (await _repository.GetFirstOrDefaultAsync(spec => spec.OrderBy(i => i.Rank).Select(i => new Label(i.Name))))!
            .Name.Should().Be("a");
        (await _repository.GetSingleAsync(spec => spec.Where(i => i.Rank == 4))).Name.Should().Be("d");
        (await _repository.GetSingleOrDefaultAsync(spec => spec.Where(i => i.Rank == 9))).Should().BeNull();
        (await _repository.GetAllAsync(spec => spec.OrderByDescending(i => i.Rank))).Select(i => i.Name)
            .Should().Equal("d", "c", "b", "a");
        (await _repository.GetAllAsync(spec => spec.All().Select(i => new Label(i.Name)))).Should().HaveCount(4);
        Names(await _repository.GetAllPagedAsync(spec => spec.OrderBy(i => i.Rank), 1, 1)).Should().Equal("a");
        (await _repository.GetAllPagedAsync(spec => spec.All().Select(i => new Label(i.Name)), 1, 1))
            .TotalCount.Should().Be(4);
    }

    [Fact]
    public void BuilderReads_RunTheLambdaOnce()
    {
        var calls = 0;

        _repository.GetAllPaged(spec =>
        {
            calls++;
            return spec.All();
        });

        calls.Should().Be(1);
    }

    [Fact]
    public void ANullBuilder_Throws()
    {
        var entities = () => _repository.GetAll((Func<SpecificationBuilder<Item>, Specification<Item>>)null!);
        var projection = () => _repository.GetAll((Func<SpecificationBuilder<Item>, Specification<Item, Label>>)null!);

        entities.Should().Throw<ArgumentNullException>().WithParameterName("build");
        projection.Should().Throw<ArgumentNullException>().WithParameterName("build");
    }

    [Fact]
    public void ASingleLambda_BindsToTheOverloadItsBodyFits()
    {
        // The condition overload, the selector overload and the builder overload all take one lambda; the compiler
        // keeps the one whose body binds. These calls compile only if each picks exactly one.
        _repository.GetAll(i => i.Rank > 2).Select(i => i.Name).Should().BeEquivalentTo("c", "d");
        _repository.GetAll(i => new Label(i.Name)).Should().HaveCount(4);
        _repository.GetAll(spec => spec.Where(i => i.Rank > 2)).Select(i => i.Name).Should().BeEquivalentTo("c", "d");
    }

    private static IEnumerable<string> Names(Paged<Item> page) => page.Results.Select(i => i.Name);

    private static IEnumerable<string> Names(Paged<Label> page) => page.Results.Select(l => l.Name);

    /// <summary>
    /// Implements the 9.4 contract over an in-memory list, and none of the specification members.
    /// </summary>
    private sealed class LegacyRepository(IEnumerable<Item> items) : IReadOnlyRepository<Item, int>
    {
        private IQueryable<Item> Query(Expression<Func<Item, bool>>? condition, SortOrder<Item>? orderBy)
        {
            var query = items.AsQueryable();
            if (condition is not null)
                query = query.Where(condition);

            if (orderBy is not null)
            {
                IOrderedQueryable<Item>? ordered = null;
                foreach (var (key, descending) in orderBy.Keys)
                {
                    var typed = (Expression<Func<Item, int>>)key;
                    ordered = (ordered, descending) switch
                    {
                        (null, false) => query.OrderBy(typed),
                        (null, true) => query.OrderByDescending(typed),
                        (_, false) => ordered.ThenBy(typed),
                        (_, true) => ordered.ThenByDescending(typed),
                    };
                }

                query = ordered!;
            }

            return query;
        }

        private Paged<T> Paged<T>(IQueryable<T> query, int total, int pageIndex, int pageSize)
            where T : class =>
            Paging.ToPage(total, query.Skip(Paging.Offset(pageIndex, pageSize)).Take(pageSize).ToList(), pageIndex, pageSize);

        public bool ExistsById(int id, ReadOptions? options = null) => items.Any(i => i.Id == id);
        public Task<bool> ExistsByIdAsync(int id, ReadOptions? options = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(ExistsById(id));
        public bool Any(Expression<Func<Item, bool>> condition, ReadOptions? options = null) =>
            Query(condition ?? throw new ArgumentNullException(nameof(condition)), null).Any();
        public Task<bool> AnyAsync(Expression<Func<Item, bool>> condition, ReadOptions? options = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(Any(condition));
        public int Count(Expression<Func<Item, bool>>? condition = null, ReadOptions? options = null) => Query(condition, null).Count();
        public Task<int> CountAsync(Expression<Func<Item, bool>>? condition = null, ReadOptions? options = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(Count(condition));
        public Item? GetById(int id, ReadOptions? options = null) => items.FirstOrDefault(i => i.Id == id);
        public TResult? GetById<TResult>(int id, Expression<Func<Item, TResult>> selector, ReadOptions? options = null) =>
            Query(i => i.Id == id, null).Select(selector).FirstOrDefault();
        public Task<Item?> GetByIdAsync(int id, ReadOptions? options = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(GetById(id));
        public Task<TResult?> GetByIdAsync<TResult>(int id, Expression<Func<Item, TResult>> selector, ReadOptions? options = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(GetById(id, selector));
        public IEnumerable<Item> GetByIds(IEnumerable<int> ids, ReadOptions? options = null) => items.Where(i => ids.Contains(i.Id)).ToList();
        public IEnumerable<TResult> GetByIds<TResult>(IEnumerable<int> ids, Expression<Func<Item, TResult>> selector, ReadOptions? options = null) =>
            Query(i => ids.Contains(i.Id), null).Select(selector).ToList();
        public Task<IEnumerable<Item>> GetByIdsAsync(IEnumerable<int> ids, ReadOptions? options = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(GetByIds(ids));
        public Task<IEnumerable<TResult>> GetByIdsAsync<TResult>(IEnumerable<int> ids, Expression<Func<Item, TResult>> selector, ReadOptions? options = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(GetByIds(ids, selector));
        public Item? GetFirstOrDefault(Expression<Func<Item, bool>>? condition = null, SortOrder<Item>? orderBy = null, ReadOptions? options = null) =>
            Query(condition, orderBy).FirstOrDefault();
        public TResult? GetFirstOrDefault<TResult>(Expression<Func<Item, TResult>> selector, Expression<Func<Item, bool>>? condition = null, SortOrder<Item>? orderBy = null, ReadOptions? options = null)
            where TResult : class => Query(condition, orderBy).Select(selector).FirstOrDefault();
        public Task<Item?> GetFirstOrDefaultAsync(Expression<Func<Item, bool>>? condition = null, SortOrder<Item>? orderBy = null, ReadOptions? options = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(GetFirstOrDefault(condition, orderBy));
        public Task<TResult?> GetFirstOrDefaultAsync<TResult>(Expression<Func<Item, TResult>> selector, Expression<Func<Item, bool>>? condition = null, SortOrder<Item>? orderBy = null, ReadOptions? options = null, CancellationToken cancellationToken = default)
            where TResult : class => Task.FromResult(GetFirstOrDefault(selector, condition, orderBy));
        public Item GetFirst(Expression<Func<Item, bool>>? condition = null, SortOrder<Item>? orderBy = null, ReadOptions? options = null) =>
            Query(condition, orderBy).First();
        public TResult GetFirst<TResult>(Expression<Func<Item, TResult>> selector, Expression<Func<Item, bool>>? condition = null, SortOrder<Item>? orderBy = null, ReadOptions? options = null)
            where TResult : class => Query(condition, orderBy).Select(selector).First();
        public Task<Item> GetFirstAsync(Expression<Func<Item, bool>>? condition = null, SortOrder<Item>? orderBy = null, ReadOptions? options = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(GetFirst(condition, orderBy));
        public Task<TResult> GetFirstAsync<TResult>(Expression<Func<Item, TResult>> selector, Expression<Func<Item, bool>>? condition = null, SortOrder<Item>? orderBy = null, ReadOptions? options = null, CancellationToken cancellationToken = default)
            where TResult : class => Task.FromResult(GetFirst(selector, condition, orderBy));
        public Item? GetSingleOrDefault(Expression<Func<Item, bool>>? condition = null, ReadOptions? options = null) =>
            Query(condition, null).SingleOrDefault();
        public TResult? GetSingleOrDefault<TResult>(Expression<Func<Item, TResult>> selector, Expression<Func<Item, bool>>? condition = null, ReadOptions? options = null)
            where TResult : class => Query(condition, null).Select(selector).SingleOrDefault();
        public Task<Item?> GetSingleOrDefaultAsync(Expression<Func<Item, bool>>? condition = null, ReadOptions? options = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(GetSingleOrDefault(condition));
        public Task<TResult?> GetSingleOrDefaultAsync<TResult>(Expression<Func<Item, TResult>> selector, Expression<Func<Item, bool>>? condition = null, ReadOptions? options = null, CancellationToken cancellationToken = default)
            where TResult : class => Task.FromResult(GetSingleOrDefault(selector, condition));
        public Item GetSingle(Expression<Func<Item, bool>>? condition = null, ReadOptions? options = null) =>
            Query(condition, null).Single();
        public TResult GetSingle<TResult>(Expression<Func<Item, TResult>> selector, Expression<Func<Item, bool>>? condition = null, ReadOptions? options = null)
            where TResult : class => Query(condition, null).Select(selector).Single();
        public Task<Item> GetSingleAsync(Expression<Func<Item, bool>>? condition = null, ReadOptions? options = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(GetSingle(condition));
        public Task<TResult> GetSingleAsync<TResult>(Expression<Func<Item, TResult>> selector, Expression<Func<Item, bool>>? condition = null, ReadOptions? options = null, CancellationToken cancellationToken = default)
            where TResult : class => Task.FromResult(GetSingle(selector, condition));
        public IEnumerable<Item> GetAll(Expression<Func<Item, bool>>? condition = null, SortOrder<Item>? orderBy = null, ReadOptions? options = null) =>
            Query(condition, orderBy).ToList();
        public IEnumerable<TResult> GetAll<TResult>(Expression<Func<Item, TResult>> selector, Expression<Func<Item, bool>>? condition = null, SortOrder<Item>? orderBy = null, ReadOptions? options = null)
            where TResult : class => Query(condition, orderBy).Select(selector).ToList();
        public Task<IEnumerable<Item>> GetAllAsync(Expression<Func<Item, bool>>? condition = null, SortOrder<Item>? orderBy = null, ReadOptions? options = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(GetAll(condition, orderBy));
        public Task<IEnumerable<TResult>> GetAllAsync<TResult>(Expression<Func<Item, TResult>> selector, Expression<Func<Item, bool>>? condition = null, SortOrder<Item>? orderBy = null, ReadOptions? options = null, CancellationToken cancellationToken = default)
            where TResult : class => Task.FromResult(GetAll(selector, condition, orderBy));
        public Paged<Item> GetAllPaged(Expression<Func<Item, bool>>? condition = null, SortOrder<Item>? orderBy = null, int pageIndex = 1, int pageSize = 10, ReadOptions? options = null) =>
            Paged(Query(condition, orderBy), Count(condition), pageIndex, pageSize);
        public Paged<TResult> GetAllPaged<TResult>(Expression<Func<Item, TResult>> selector, Expression<Func<Item, bool>>? condition = null, SortOrder<Item>? orderBy = null, int pageIndex = 1, int pageSize = 10, ReadOptions? options = null)
            where TResult : class => Paged(Query(condition, orderBy).Select(selector), Count(condition), pageIndex, pageSize);
        public Task<Paged<Item>> GetAllPagedAsync(Expression<Func<Item, bool>>? condition = null, SortOrder<Item>? orderBy = null, int pageIndex = 1, int pageSize = 10, ReadOptions? options = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(GetAllPaged(condition, orderBy, pageIndex, pageSize));
        public Task<Paged<TResult>> GetAllPagedAsync<TResult>(Expression<Func<Item, TResult>> selector, Expression<Func<Item, bool>>? condition = null, SortOrder<Item>? orderBy = null, int pageIndex = 1, int pageSize = 10, ReadOptions? options = null, CancellationToken cancellationToken = default)
            where TResult : class => Task.FromResult(GetAllPaged(selector, condition, orderBy, pageIndex, pageSize));
    }
}
