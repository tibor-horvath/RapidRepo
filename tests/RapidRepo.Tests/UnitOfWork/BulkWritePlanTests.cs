using AwesomeAssertions;
using RapidRepo.Entities;
using RapidRepo.Entities.Interfaces;
using RapidRepo.Repositories.Interfaces;
using RapidRepo.Tenancy;
using RapidRepo.Tenancy.Host;
using RapidRepo.UnitOfWork;
using System.Linq.Expressions;

namespace RapidRepo.Tests.UnitOfWork;

/// <summary>
/// The provider-neutral half of bulk writes: the defaults that keep existing units of work compiling, and the plans
/// <see cref="UnitOfWorkBase{TUserKey}"/> hands to providers, with the commit rules already applied.
/// </summary>
public class BulkWritePlanTests
{
    private static readonly DateTime Now = new(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Alice = Guid.NewGuid();
    private static readonly Guid TenantA = Guid.NewGuid();
    private static readonly Guid TenantB = Guid.NewGuid();

    // ── Defaults ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task DirectInterfaceImplementation_ThrowsNotSupported()
    {
        IUnitOfWork<Guid> unitOfWork = new HandWrittenUnitOfWork();

        var calls = new Func<Task>[]
        {
            () => unitOfWork.ExecuteUpdateAsync<Plain>(p => true, s => s.Set(p => p.Name, "x")),
            () => Task.FromResult(unitOfWork.ExecuteUpdate<Plain>(p => true, s => s.Set(p => p.Name, "x"))),
            () => unitOfWork.ExecuteDeleteAsync<Plain>(p => true),
            () => Task.FromResult(unitOfWork.ExecuteDelete<Plain>(p => true)),
            () => unitOfWork.ExecuteHardDeleteAsync<Plain>(p => true),
            () => Task.FromResult(unitOfWork.ExecuteHardDelete<Plain>(p => true)),
            () => unitOfWork.ExecuteRestoreAsync<Doc>(d => true),
            () => Task.FromResult(unitOfWork.ExecuteRestore<Doc>(d => true)),
        };

        foreach (var call in calls)
            await call.Should().ThrowAsync<NotSupportedException>().WithMessage($"*{nameof(HandWrittenUnitOfWork)}*");
    }

    [Fact]
    public async Task ProviderWithoutBulkWrites_ThrowsNotSupported()
    {
        var unitOfWork = new ProviderWithoutBulkWrites();

        var update = () => unitOfWork.ExecuteUpdateAsync<Plain>(p => true, s => s.Set(p => p.Name, "x"));
        var delete = () => unitOfWork.ExecuteHardDelete<Plain>(p => true);

        await update.Should().ThrowAsync<NotSupportedException>().WithMessage($"*{nameof(ProviderWithoutBulkWrites)}*");
        delete.Should().Throw<NotSupportedException>();
    }

    // ── Update ─────────────────────────────────────────────────────────────────

    [Fact]
    public void Update_AddsTheAuditColumnsAndTheVersion_AfterTheCallersSetters()
    {
        var unitOfWork = new RecordingUnitOfWork();

        unitOfWork.ExecuteUpdate<Doc>(d => d.Title == "a", s => s.Set(d => d.Title, "b"), Alice);

        var plan = unitOfWork.Plan<BulkUpdatePlan<Doc>>();
        plan.IncludeDeleted.Should().BeFalse();
        plan.Assignments.Select(a => a.Property.Name).Should().Equal("Title", "ModifiedAt", "ModifiedBy", "Version");

        var doc = new Doc { Title = "a", Version = 4 };
        Value(plan, "Title", doc).Should().Be("b");
        Value(plan, "ModifiedAt", doc).Should().Be(Now);
        Value(plan, "ModifiedBy", doc).Should().Be(Alice);
        Value(plan, "Version", doc).Should().Be(5L);
    }

    [Fact]
    public void Update_SkipsSoftDeletedRows()
    {
        var unitOfWork = new RecordingUnitOfWork();

        unitOfWork.ExecuteUpdate<Doc>(d => d.Title == "a", s => s.Set(d => d.Title, "b"));

        var matches = unitOfWork.Plan<BulkUpdatePlan<Doc>>().Condition.Compile();
        matches(new Doc { Title = "a" }).Should().BeTrue();
        matches(new Doc { Title = "a", DeletedAt = Now }).Should().BeFalse();
        matches(new Doc { Title = "z" }).Should().BeFalse();
    }

    [Fact]
    public void Update_CapturesValues_InsteadOfInliningThem()
    {
        var unitOfWork = new RecordingUnitOfWork();

        unitOfWork.ExecuteUpdate<Plain>(p => true, s => s.Set(p => p.Name, "x"));

        unitOfWork.Plan<BulkUpdatePlan<Plain>>().Assignments.Single().ValueExpression.Body.Should().BeAssignableTo<MemberExpression>();
    }

    [Fact]
    public void Update_OfAnEntityWithoutAuditColumns_AddsNothing()
    {
        var unitOfWork = new RecordingUnitOfWork();

        unitOfWork.ExecuteUpdate<Plain>(p => true, s => s.Set(p => p.Name, "x"));

        unitOfWork.Plan<BulkUpdatePlan<Plain>>().Assignments.Select(a => a.Property.Name).Should().Equal("Name");
    }

    // ── Delete, hard delete, restore ───────────────────────────────────────────

    [Fact]
    public void Delete_OfADeletableEntity_IsAnUpdate_WithOneTimestamp()
    {
        var unitOfWork = new RecordingUnitOfWork();

        unitOfWork.ExecuteDelete<Doc>(d => true, Alice);

        var plan = unitOfWork.Plan<BulkUpdatePlan<Doc>>();
        plan.Assignments.Select(a => a.Property.Name).Should().Equal("ModifiedAt", "ModifiedBy", "DeletedAt", "DeletedBy", "Version");
        Value(plan, "DeletedAt", new Doc()).Should().Be(Value(plan, "ModifiedAt", new Doc()));
        Value(plan, "DeletedBy", new Doc()).Should().Be(Alice);
        plan.Condition.Compile()(new Doc { DeletedAt = Now }).Should().BeFalse();
    }

    [Fact]
    public void Delete_OfAnEntityWithoutSoftDelete_IsAPhysicalDelete()
    {
        var unitOfWork = new RecordingUnitOfWork();

        unitOfWork.ExecuteDelete<Plain>(p => true);

        unitOfWork.Plan<BulkDeletePlan<Plain>>().IncludeDeleted.Should().BeFalse();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void HardDelete_ReachesSoftDeletedRows_OnlyWithIncludeDeleted(bool includeDeleted)
    {
        var unitOfWork = new RecordingUnitOfWork();

        unitOfWork.ExecuteHardDelete<Doc>(d => true, includeDeleted);

        var plan = unitOfWork.Plan<BulkDeletePlan<Doc>>();
        plan.IncludeDeleted.Should().Be(includeDeleted);
        plan.Condition.Compile()(new Doc { DeletedAt = Now }).Should().Be(includeDeleted);
    }

    [Fact]
    public void HardDelete_OfAnEntityWithoutSoftDelete_NeverLiftsTheSoftDeleteFilter()
    {
        var unitOfWork = new RecordingUnitOfWork();

        unitOfWork.ExecuteHardDelete<Plain>(p => true, includeDeleted: true);

        unitOfWork.Plan<BulkDeletePlan<Plain>>().IncludeDeleted.Should().BeFalse();
    }

    [Fact]
    public void Restore_ReachesOnlyDeletedRows_AndClearsTheirMarks()
    {
        var unitOfWork = new RecordingUnitOfWork();

        unitOfWork.ExecuteRestore<Doc>(d => true);

        var plan = unitOfWork.Plan<BulkUpdatePlan<Doc>>();
        plan.IncludeDeleted.Should().BeTrue();
        plan.Condition.Compile()(new Doc()).Should().BeFalse();
        plan.Condition.Compile()(new Doc { DeletedAt = Now }).Should().BeTrue();
        plan.Assignments.Select(a => a.Property.Name).Should().Equal("ModifiedAt", "ModifiedBy", "DeletedAt", "DeletedBy", "Version");
        Value(plan, "DeletedAt", new Doc()).Should().BeNull();
        Value(plan, "DeletedBy", new Doc()).Should().BeNull();
    }

    // ── Users ──────────────────────────────────────────────────────────────────

    [Fact]
    public void StrictMode_WithoutAUser_Throws_WhenAUserColumnIsSet()
    {
        var unitOfWork = new RecordingUnitOfWork(requireCurrentUser: true);

        var withUserColumns = () => unitOfWork.ExecuteUpdate<Doc>(d => true, s => s.Set(d => d.Title, "x"));
        var timeOnly = () => unitOfWork.ExecuteUpdate<TimeOnlyAudited>(t => true, s => s.Set(t => t.Title, "x"));

        withUserColumns.Should().Throw<InvalidOperationException>();
        timeOnly.Should().NotThrow();
        unitOfWork.Plans.Should().HaveCount(1);
    }

    [Fact]
    public void WithoutAUser_StampsTheDefaultUser()
    {
        var unitOfWork = new RecordingUnitOfWork();

        unitOfWork.ExecuteUpdate<Doc>(d => true, s => s.Set(d => d.Title, "x"));

        Value(unitOfWork.Plan<BulkUpdatePlan<Doc>>(), "ModifiedBy", new Doc()).Should().Be(RecordingUnitOfWork.DefaultUser);
    }

    // ── Tenancy ────────────────────────────────────────────────────────────────

    [Fact]
    public void TenantEntity_IsLimitedToTheCurrentTenant()
    {
        var unitOfWork = new RecordingUnitOfWork();

        using (new TenantScope<Guid>().Override(TenantA))
            unitOfWork.ExecuteDelete<Tenanted>(t => true);

        var matches = unitOfWork.Plan<BulkDeletePlan<Tenanted>>().Condition.Compile();
        matches(new Tenanted { TenantId = TenantA }).Should().BeTrue();
        matches(new Tenanted { TenantId = TenantB }).Should().BeFalse();
    }

    [Fact]
    public void TenantEntity_WithoutATenant_Throws()
    {
        var unitOfWork = new RecordingUnitOfWork();

        var delete = () => unitOfWork.ExecuteDelete<Tenanted>(t => true);

        delete.Should().Throw<TenantViolationException>().WithMessage("*bulk delete*");
        unitOfWork.Plans.Should().BeEmpty();
    }

    [Fact]
    public void TenantEntity_InAHostScope_IsNotLimited()
    {
        var unitOfWork = new RecordingUnitOfWork();

        using (new TenantHostScope().BeginHostScope())
            unitOfWork.ExecuteDelete<Tenanted>(t => true);

        var matches = unitOfWork.Plan<BulkDeletePlan<Tenanted>>().Condition.Compile();
        matches(new Tenanted { TenantId = TenantB }).Should().BeTrue();
    }

    // ── Helpers ────────────────────────────────────────────────────────────────

    private static object? Value<TEntity>(BulkUpdatePlan<TEntity> plan, string property, TEntity row)
        where TEntity : class =>
        plan.Assignments.Single(a => a.Property.Name == property).ValueExpression.Compile().DynamicInvoke(row);

    public sealed class Doc : BaseAuditableDeletableEntity<int, Guid>, IVersionedEntity
    {
        public string Title { get; set; } = "";

        public long Version { get; set; }
    }

    public sealed class Plain : BaseEntity<int>
    {
        public string Name { get; set; } = "";
    }

    public sealed class TimeOnlyAudited : BaseEntity<int>, IAuditableEntity
    {
        public DateTime CreatedAt { get; set; }

        public DateTime? ModifiedAt { get; set; }

        public string Title { get; set; } = "";
    }

    public sealed class Tenanted : BaseEntity<int>, ITenantEntity<Guid>
    {
        public Guid TenantId { get; set; }
    }

    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    /// <summary>A provider that records the plans it is given instead of running them.</summary>
    private sealed class RecordingUnitOfWork(bool requireCurrentUser = false)
        : UnitOfWorkBase<Guid>(new UnitOfWorkDependencies<Guid> { DefaultUserKey = DefaultUser, TimeProvider = new Clock() })
    {
        public static readonly Guid DefaultUser = Guid.NewGuid();

        public List<object> Plans { get; } = [];

        protected override bool RequireCurrentUser => requireCurrentUser;

        public TPlan Plan<TPlan>() => Plans.Should().ContainSingle().Which.Should().BeOfType<TPlan>().Subject;

        protected override int ExecuteBulkUpdateCore<TEntity>(BulkUpdatePlan<TEntity> plan)
        {
            Plans.Add(plan);
            return 0;
        }

        protected override int ExecuteBulkDeleteCore<TEntity>(BulkDeletePlan<TEntity> plan)
        {
            Plans.Add(plan);
            return 0;
        }

        protected override IRepository<TEntity, TKey> CreateRepository<TEntity, TKey>() => throw new NotSupportedException();
    }

    private sealed class ProviderWithoutBulkWrites() : UnitOfWorkBase<Guid>(new UnitOfWorkDependencies<Guid>())
    {
        protected override IRepository<TEntity, TKey> CreateRepository<TEntity, TKey>() => throw new NotSupportedException();
    }

    private sealed class HandWrittenUnitOfWork : IUnitOfWork<Guid>
    {
        public Task CommitAsync(Guid? userId = null, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public void Commit(Guid? userId = null)
        {
        }
    }
}
