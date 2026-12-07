using AwesomeAssertions;
using RapidRepo.Repositories;
using Xunit;

namespace RapidRepo.Testing.Conformance;

/// <summary>
/// Tracked reads, the default: a unit of work hands out one instance per row, and saves changes made to it at the
/// next commit, as EF Core's change tracker does. Services written against EF Core rely on this
/// (<c>read, modify, Commit()</c> without <c>Update</c>), so a provider that tracks must behave the same.
/// </summary>
/// <typeparam name="TStore">The provider's store.</typeparam>
public abstract class TrackingConformanceTests<TStore> : ConformanceTests<TStore>
    where TStore : IConformanceStore, new()
{
    private static readonly ReadOptions Untracked = new() { Track = false };

    [Fact]
    public void TrackedRead_ChangedInPlace_IsPersistedByTheCommit()
    {
        var id = SeedWidgets(new Widget { Name = "Before" })[0].Id;
        var session = OpenSession();

        session.Widgets().GetById(id)!.Name = "After";
        session.UnitOfWork.Commit();

        InNewSession(s => s.Widgets().GetById(id))!.Name.Should().Be("After");
    }

    [Fact]
    public void TrackedRead_ChangedInPlace_IsAudited()
    {
        var id = SeedNotes(new Note { Title = "Before" })[0].Id;
        var session = OpenSession();
        Clock.UtcNow = T2;

        session.Notes().GetById(id)!.Title = "After";
        session.UnitOfWork.Commit(Alice);

        var stored = InNewSession(s => s.Notes().GetById(id))!;
        stored.ModifiedAt.Should().Be(T2);
        stored.ModifiedBy.Should().Be(Alice);
    }

    [Fact]
    public void UntrackedRead_ChangedInPlace_IsNotPersisted()
    {
        var id = SeedWidgets(new Widget { Name = "Before" })[0].Id;
        var session = OpenSession();

        session.Widgets().GetById(id, Untracked)!.Name = "After";
        session.UnitOfWork.Commit();

        InNewSession(s => s.Widgets().GetById(id))!.Name.Should().Be("Before");
    }

    [Fact]
    public void TrackedReads_OfOneRow_ReturnTheSameInstance()
    {
        var id = SeedWidgets(new Widget { Name = "Only" })[0].Id;
        var session = OpenSession();

        var first = session.Widgets().GetById(id);
        var second = session.Widgets().GetFirst(w => w.Name == "Only");

        second.Should().BeSameAs(first);
    }

    [Fact]
    public void TrackedRead_OfAChangedInstance_KeepsTheChange()
    {
        var id = SeedWidgets(new Widget { Name = "Stored" })[0].Id;
        var session = OpenSession();

        session.Widgets().GetById(id)!.Name = "Changed, not committed";

        session.Widgets().GetById(id)!.Name.Should().Be("Changed, not committed");
    }

    [Fact]
    public void Commit_WithoutChangesToTrackedEntities_WritesNothing()
    {
        var id = SeedNotes(new Note { Title = "Unchanged" })[0].Id;
        var session = OpenSession();
        _ = session.Notes().GetById(id);
        Clock.UtcNow = T2;

        session.UnitOfWork.Commit(Alice);

        InNewSession(s => s.Notes().GetById(id))!.ModifiedBy.Should().BeNull();
    }
}
