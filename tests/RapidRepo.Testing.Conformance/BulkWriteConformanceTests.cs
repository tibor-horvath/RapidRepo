using AwesomeAssertions;
using RapidRepo.Concurrency;
using RapidRepo.Repositories;
using Xunit;

namespace RapidRepo.Testing.Conformance;

/// <summary>
/// Set-based writes (<c>ExecuteUpdate</c>, <c>ExecuteDelete</c>, <c>ExecuteHardDelete</c>, <c>ExecuteRestore</c>):
/// they run at once, without loading rows, and apply the commit rules for soft delete, auditing and versioning.
/// </summary>
/// <remarks>
/// Opt-in: a provider whose store can't run set-based statements, such as EF Core InMemory, leaves it out. Persisted
/// state is read in new sessions, after any transaction ends.
/// </remarks>
/// <typeparam name="TStore">The provider's store.</typeparam>
public abstract class BulkWriteConformanceTests<TStore> : ConformanceTests<TStore>
    where TStore : IConformanceStore, new()
{
    private static readonly ReadOptions IncludeDeleted = new() { IncludeDeleted = true };

    // ── ExecuteUpdate ──────────────────────────────────────────────────────────

    [Fact]
    public void ExecuteUpdate_SetsTheMatchingRows_AndReturnsTheirCount()
    {
        SeedWidgets(new Widget { Name = "a", Rank = 1 }, new Widget { Name = "b", Rank = 2 }, new Widget { Name = "c", Rank = 3 });

        var count = OpenSession().UnitOfWork.ExecuteUpdate<Widget>(w => w.Rank > 1, s => s.Set(w => w.Tag, "hot"));

        count.Should().Be(2);
        InNewSession(s => s.Widgets().GetAll().OrderBy(w => w.Rank).Select(w => w.Tag)).Should().Equal(null, "hot", "hot");
    }

    [Fact]
    public async Task ExecuteUpdateAsync_SetFrom_ComputesTheValueFromTheRow()
    {
        SeedWidgets(new Widget { Name = "a", Rank = 1 }, new Widget { Name = "b", Rank = 2 });

        await OpenSession().UnitOfWork.ExecuteUpdateAsync<Widget>(w => true, s => s.SetFrom(w => w.Rank, w => w.Rank + 10));

        InNewSession(s => s.Widgets().GetAll().Select(w => w.Rank)).Should().BeEquivalentTo([11, 12]);
    }

    [Fact]
    public void ExecuteUpdate_SetsNull()
    {
        SeedWidgets(new Widget { Name = "a", Tag = "old" });

        OpenSession().UnitOfWork.ExecuteUpdate<Widget>(w => true, s => s.Set(w => w.Tag, null).Set(w => w.Name, "b"));

        var widget = InNewSession(s => s.Widgets().GetAll().Single());
        widget.Tag.Should().BeNull();
        widget.Name.Should().Be("b");
    }

    [Fact]
    public void ExecuteUpdate_SkipsSoftDeletedRows()
    {
        var notes = SeedNotes(new Note { Title = "kept" }, new Note { Title = "deleted" });
        Commit(s => s.Notes().DeleteById(notes[1].Id));

        var count = OpenSession().UnitOfWork.ExecuteUpdate<Note>(n => true, s => s.Set(n => n.Rank, 7));

        count.Should().Be(1);
        InNewSession(s => s.Notes().GetById(notes[1].Id, IncludeDeleted))!.Rank.Should().Be(0);
    }

    [Fact]
    public void ExecuteUpdate_StampsModifiedAtAndBy_WithTheCurrentUser()
    {
        var note = SeedNotes(new Note { Title = "n" })[0];
        Clock.UtcNow = T2;

        OpenSession(new ConformanceCurrentUser(Alice)).UnitOfWork.ExecuteUpdate<Note>(n => true, s => s.Set(n => n.Rank, 1));

        var stored = InNewSession(s => s.Notes().GetById(note.Id))!;
        stored.ModifiedAt.Should().Be(T2);
        stored.ModifiedBy.Should().Be(Alice);
        stored.CreatedAt.Should().Be(T1);
        stored.CreatedBy.Should().Be(DefaultUser);
    }

    [Fact]
    public async Task ExecuteUpdateAsync_AnExplicitUser_WinsOverTheCurrentUser()
    {
        var note = SeedNotes(new Note { Title = "n" })[0];

        await OpenSession(new ConformanceCurrentUser(Alice)).UnitOfWork
            .ExecuteUpdateAsync<Note>(n => true, s => s.Set(n => n.Rank, 1), Bob);

        InNewSession(s => s.Notes().GetById(note.Id))!.ModifiedBy.Should().Be(Bob);
    }

    [Fact]
    public void ExecuteUpdate_WithoutAnyUser_StampsTheDefaultUser()
    {
        var note = SeedNotes(new Note { Title = "n" })[0];

        OpenSession().UnitOfWork.ExecuteUpdate<Note>(n => true, s => s.Set(n => n.Rank, 1));

        InNewSession(s => s.Notes().GetById(note.Id))!.ModifiedBy.Should().Be(DefaultUser);
    }

    [Fact]
    public void ExecuteUpdate_IncrementsTheVersion()
    {
        var ticket = SeedTickets(new Ticket { Title = "t" })[0];
        var before = InNewSession(s => s.Tickets().GetById(ticket.Id))!.Version;

        OpenSession().UnitOfWork.ExecuteUpdate<Ticket>(t => true, s => s.Set(t => t.Title, "u"));

        InNewSession(s => s.Tickets().GetById(ticket.Id))!.Version.Should().Be(before + 1);
    }

    [Fact]
    public void ExecuteUpdate_MakesAStaleTrackedCopyOfAVersionedEntityFailItsCommit()
    {
        var ticket = SeedTickets(new Ticket { Title = "t" })[0];
        var stale = OpenSession();
        var loaded = stale.Tickets().GetById(ticket.Id)!;

        OpenSession().UnitOfWork.ExecuteUpdate<Ticket>(t => true, s => s.Set(t => t.Title, "bulk"));

        loaded.Title = "stale";
        stale.Tickets().Update(loaded);
        var commit = () => stale.UnitOfWork.Commit();

        commit.Should().Throw<ConcurrencyException>();
        InNewSession(s => s.Tickets().GetById(ticket.Id))!.Title.Should().Be("bulk");
    }

    [Fact]
    public void ExecuteUpdate_DoesNotRefreshTrackedEntities()
    {
        var note = SeedNotes(new Note { Title = "before" })[0];
        var session = OpenSession();
        var tracked = session.Notes().GetById(note.Id)!;

        session.UnitOfWork.ExecuteUpdate<Note>(n => true, s => s.Set(n => n.Title, "after"));

        tracked.Title.Should().Be("before");
        InNewSession(s => s.Notes().GetById(note.Id))!.Title.Should().Be("after");
    }

    [Fact]
    public void ExecuteUpdate_ManagedProperties_AreRejected_AndNothingIsWritten()
    {
        var note = SeedNotes(new Note { Title = "n" })[0];
        SeedTickets(new Ticket { Title = "t" });
        var unitOfWork = OpenSession().UnitOfWork;

        var actions = new Action[]
        {
            () => unitOfWork.ExecuteUpdate<Note>(n => true, s => s.Set(n => n.Rank, 1).Set(n => n.ModifiedAt, T2)),
            () => unitOfWork.ExecuteUpdate<Note>(n => true, s => s.Set(n => n.CreatedBy, Bob)),
            () => unitOfWork.ExecuteUpdate<Note>(n => true, s => s.Set(n => n.DeletedAt, T2)),
            () => unitOfWork.ExecuteUpdate<Note>(n => true, s => s.Set(n => n.DeletedBy, Bob)),
            () => unitOfWork.ExecuteUpdate<Ticket>(t => true, s => s.SetFrom(t => t.Version, t => t.Version + 5)),
        };

        foreach (var action in actions)
            action.Should().Throw<ArgumentException>();

        InNewSession(s => s.Notes().GetById(note.Id))!.Rank.Should().Be(0);
    }

    [Fact]
    public void ExecuteUpdate_TheKeyOrAPropertyThatIsNotADirectSettableProperty_IsRejected()
    {
        var unitOfWork = OpenSession().UnitOfWork;

        var key = () => unitOfWork.ExecuteUpdate<Widget>(w => true, s => s.Set(w => w.Id, 42));
        var nested = () => unitOfWork.ExecuteUpdate<Widget>(w => true, s => s.Set(w => w.Name.Length, 3));
        var twice = () => unitOfWork.ExecuteUpdate<Widget>(w => true, s => s.Set(w => w.Rank, 1).Set(w => w.Rank, 2));
        var none = () => unitOfWork.ExecuteUpdate<Widget>(w => true, s => { });

        key.Should().Throw<ArgumentException>();
        nested.Should().Throw<ArgumentException>();
        twice.Should().Throw<ArgumentException>();
        none.Should().Throw<ArgumentException>();
    }

    // ── ExecuteDelete ──────────────────────────────────────────────────────────

    [Fact]
    public void ExecuteDelete_SoftDeletesDeletableRows_AndStampsThem()
    {
        var notes = SeedNotes(new Note { Title = "a", Rank = 1 }, new Note { Title = "b", Rank = 2 });
        Clock.UtcNow = T2;

        var count = OpenSession(new ConformanceCurrentUser(Alice)).UnitOfWork.ExecuteDelete<Note>(n => n.Rank == 2);

        count.Should().Be(1);
        InNewSession(s => s.Notes().GetAll().Select(n => n.Title)).Should().Equal("a");

        var deleted = InNewSession(s => s.Notes().GetById(notes[1].Id, IncludeDeleted))!;
        deleted.DeletedAt.Should().Be(T2);
        deleted.DeletedBy.Should().Be(Alice);
        deleted.ModifiedAt.Should().Be(T2);
        deleted.ModifiedBy.Should().Be(Alice);
    }

    [Fact]
    public async Task ExecuteDeleteAsync_SkipsRowsThatAreAlreadyDeleted_AndKeepsTheirMarks()
    {
        var note = SeedNotes(new Note { Title = "n" })[0];
        Commit(s => s.Notes().DeleteById(note.Id), Bob);
        Clock.UtcNow = T2;

        var count = await OpenSession().UnitOfWork.ExecuteDeleteAsync<Note>(n => true, Alice);

        count.Should().Be(0);
        var stored = InNewSession(s => s.Notes().GetById(note.Id, IncludeDeleted))!;
        stored.DeletedAt.Should().Be(T1);
        stored.DeletedBy.Should().Be(Bob);
    }

    [Fact]
    public void ExecuteDelete_RemovesRowsOfEntitiesWithoutSoftDelete()
    {
        SeedWidgets(new Widget { Name = "a", Rank = 1 }, new Widget { Name = "b", Rank = 2 });

        var count = OpenSession().UnitOfWork.ExecuteDelete<Widget>(w => w.Rank == 1);

        count.Should().Be(1);
        InNewSession(s => s.Widgets().GetAll().Select(w => w.Name)).Should().Equal("b");
    }

    [Fact]
    public void ExecuteDelete_IncrementsTheVersion()
    {
        var ticket = SeedTickets(new Ticket { Title = "t" })[0];
        var before = InNewSession(s => s.Tickets().GetById(ticket.Id))!.Version;

        OpenSession().UnitOfWork.ExecuteDelete<Ticket>(t => true);

        InNewSession(s => s.Tickets().GetById(ticket.Id, IncludeDeleted))!.Version.Should().Be(before + 1);
    }

    // ── ExecuteHardDelete ──────────────────────────────────────────────────────

    [Fact]
    public void ExecuteHardDelete_RemovesRows_ButNotSoftDeletedOnes()
    {
        var notes = SeedNotes(new Note { Title = "live" }, new Note { Title = "deleted" });
        Commit(s => s.Notes().DeleteById(notes[1].Id));

        var count = OpenSession().UnitOfWork.ExecuteHardDelete<Note>(n => true);

        count.Should().Be(1);
        InNewSession(s => s.Notes().GetAll(options: IncludeDeleted).Select(n => n.Title)).Should().Equal("deleted");
    }

    [Fact]
    public async Task ExecuteHardDeleteAsync_IncludeDeleted_RemovesSoftDeletedRowsToo()
    {
        var notes = SeedNotes(new Note { Title = "live" }, new Note { Title = "deleted" });
        Commit(s => s.Notes().DeleteById(notes[1].Id));

        var count = await OpenSession().UnitOfWork.ExecuteHardDeleteAsync<Note>(n => true, includeDeleted: true);

        count.Should().Be(2);
        InNewSession(s => s.Notes().Count(options: IncludeDeleted)).Should().Be(0);
    }

    // ── ExecuteRestore ─────────────────────────────────────────────────────────

    [Fact]
    public void ExecuteRestore_ClearsTheDeletionMarks_AndStampsModified()
    {
        var notes = SeedNotes(new Note { Title = "deleted" }, new Note { Title = "live" });
        Commit(s => s.Notes().DeleteById(notes[0].Id), Bob);
        Clock.UtcNow = T2;

        var count = OpenSession().UnitOfWork.ExecuteRestore<Note>(n => true, Alice);

        count.Should().Be(1);
        var restored = InNewSession(s => s.Notes().GetById(notes[0].Id))!;
        restored.DeletedAt.Should().BeNull();
        restored.DeletedBy.Should().BeNull();
        restored.ModifiedAt.Should().Be(T2);
        restored.ModifiedBy.Should().Be(Alice);
        InNewSession(s => s.Notes().GetById(notes[1].Id))!.ModifiedAt.Should().BeNull();
    }

    [Fact]
    public async Task ExecuteRestoreAsync_IncrementsTheVersion()
    {
        var ticket = SeedTickets(new Ticket { Title = "t" })[0];
        Commit(s => s.Tickets().DeleteById(ticket.Id));
        var before = InNewSession(s => s.Tickets().GetById(ticket.Id, IncludeDeleted))!.Version;

        await OpenSession().UnitOfWork.ExecuteRestoreAsync<Ticket>(t => true);

        InNewSession(s => s.Tickets().GetById(ticket.Id))!.Version.Should().Be(before + 1);
    }

    [Fact]
    public void ExecuteRestore_OfAnEntityWithoutSoftDelete_Throws()
    {
        var restore = () => OpenSession().UnitOfWork.ExecuteRestore<Widget>(w => true);

        restore.Should().Throw<InvalidOperationException>();
    }

    // ── Transactions ───────────────────────────────────────────────────────────

    [Fact]
    public async Task BulkWrites_JoinTheOpenTransaction_AndCommitWithIt()
    {
        SeedWidgets(new Widget { Name = "a", Rank = 1 }, new Widget { Name = "b", Rank = 2 });
        var unitOfWork = OpenSession().UnitOfWork;

        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await unitOfWork.ExecuteUpdateAsync<Widget>(w => true, s => s.Set(w => w.Tag, "x"), cancellationToken: ct);
            await unitOfWork.ExecuteDeleteAsync<Widget>(w => w.Rank == 1, cancellationToken: ct);
        });

        InNewSession(s => s.Widgets().GetAll().Select(w => (w.Name, w.Tag))).Should().Equal(("b", "x"));
    }

    [Fact]
    public async Task BulkWrites_JoinTheOpenTransaction_AndRollBackWithIt()
    {
        SeedWidgets(new Widget { Name = "a", Rank = 1 }, new Widget { Name = "b", Rank = 2 });
        var unitOfWork = OpenSession().UnitOfWork;

        var run = () => unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await unitOfWork.ExecuteUpdateAsync<Widget>(w => true, s => s.Set(w => w.Tag, "x"), cancellationToken: ct);
            await unitOfWork.ExecuteDeleteAsync<Widget>(w => w.Rank == 1, cancellationToken: ct);
            throw new InvalidOperationException("Boom");
        });

        await run.Should().ThrowAsync<InvalidOperationException>();
        InNewSession(s => s.Widgets().GetAll().Select(w => (w.Name, w.Tag))).Should().BeEquivalentTo([("a", (string?)null), ("b", null)]);
    }
}
