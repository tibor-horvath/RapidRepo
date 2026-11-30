using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using RapidRepo.Dtos;
using RapidRepo.Entities;
using RapidRepo.EntityFrameworkCore.Tests.Tenancy;
using RapidRepo.Repositories;

namespace RapidRepo.EntityFrameworkCore.Tests.Repositories.ReadOnlyRepository;

/// <summary>
/// Keyset reads over key types the conformance entities don't have: a <see cref="Guid"/> id, compared with
/// <c>CompareTo</c>, and a <see cref="string"/> id with a case-insensitive collation, compared with
/// <c>string.Compare</c>. Each keyset walk must read what one ordered read does, in the database's own order.
/// </summary>
public sealed class KeysetSqliteTests : IDisposable
{
    private readonly SqliteDatabase _database = new();

    public KeysetSqliteTests()
    {
        using var context = NewContext();
        context.Database.EnsureCreated();
        context.AddRange(Enumerable.Range(0, 7).Select(i => new Part { Id = Guid.NewGuid(), Rank = i % 3 }));
        context.AddRange(new[] { "b", "A", "c", "a2", "B3" }.Select(code => new Code { Id = code }));
        context.SaveChanges();
    }

    public void Dispose() => _database.Dispose();

    [Fact]
    public void AGuidTieBreaker_WalksTheDatabaseOrder()
    {
        using var context = NewContext();
        var parts = new EfRepository<Part, Guid>(context);
        var byRank = SortOrder<Part>.ByDescending(p => p.Rank).ThenBy(p => p.Id);

        var walked = Walk(after => parts.GetSliceAfter(spec => spec.OrderByDescending(p => p.Rank), after, pageSize: 2));

        walked.Select(p => p.Id).Should().Equal(parts.GetAll(spec => spec.OrderBy(byRank)).Select(p => p.Id));
    }

    [Fact]
    public void ACaseInsensitiveStringKey_WalksTheDatabaseOrder()
    {
        using var context = NewContext();
        var codes = new EfRepository<Code, string>(context);

        var walked = Walk(after => codes.GetSliceAfter(specification: null, after, pageSize: 2));

        walked.Select(c => c.Id).Should().Equal(codes.GetAll(spec => spec.OrderBy(c => c.Id)).Select(c => c.Id));
    }

    private static List<T> Walk<T>(Func<KeysetCursor?, Slice<T>> read)
    {
        var items = new List<T>();
        KeysetCursor? after = null;

        do
        {
            var slice = read(after);
            items.AddRange(slice.Results);
            after = slice.Next;
        }
        while (after is not null);

        return items;
    }

    private KeysetContext NewContext() => new(new DbContextOptionsBuilder().UseSqlite(_database.Connection).Options);

    public sealed class Part : BaseEntity<Guid>
    {
        public int Rank { get; set; }
    }

    public sealed class Code : BaseEntity<string>;

    private sealed class KeysetContext(DbContextOptions options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Part>();
            modelBuilder.Entity<Code>().Property(c => c.Id).UseCollation("NOCASE");
        }
    }
}
