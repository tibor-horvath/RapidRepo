using AwesomeAssertions;
using RapidRepo.Attributes;
using RapidRepo.Entities;
using RapidRepo.Entities.Interfaces;
using RapidRepo.Tenancy;

namespace RapidRepo.Tests.Tenancy;

/// <summary>
/// How <see cref="TenantTraits"/> finds an entity's tenant key: the one property marked with
/// <see cref="TenantKeyAttribute"/>, on the class or on an interface it implements, such as
/// <see cref="ITenantEntity{TTenantKey}"/>.
/// </summary>
public class TenantTraitsTests
{
    private sealed class Invoice : BaseEntity<int>, ITenantEntity<Guid>
    {
        public Guid TenantId { get; set; }
    }

    private sealed class Chore : BaseEntity<int>
    {
        [TenantKey]
        public Guid HouseholdId { get; set; }
    }

    private class Owned : BaseEntity<int>
    {
        [TenantKey]
        public string CompanyId { get; set; } = "";
    }

    private sealed class DerivedOwned : Owned;

    /// <summary>An application's own interface that declares the tenant key once.</summary>
    public interface IHouseholdOwned
    {
        [TenantKey]
        Guid HouseholdId { get; set; }
    }

    private sealed class Meter : BaseEntity<int>, IHouseholdOwned
    {
        public Guid HouseholdId { get; set; }
    }

    private class OwnedMeter : BaseEntity<int>, IHouseholdOwned
    {
        public Guid HouseholdId { get; set; }
    }

    private sealed class DerivedMeter : OwnedMeter;

    private sealed class MarkedTwice : BaseEntity<int>, IHouseholdOwned
    {
        [TenantKey]
        public Guid HouseholdId { get; set; }
    }

    private sealed class TenantIdMarkedToo : BaseEntity<int>, ITenantEntity<Guid>
    {
        [TenantKey]
        public Guid TenantId { get; set; }
    }

    private sealed class ExplicitKey : BaseEntity<int>, IHouseholdOwned
    {
        Guid IHouseholdOwned.HouseholdId { get; set; }
    }

    public interface IWriteOnlyKey
    {
        [TenantKey]
        Guid HouseholdId { set; }
    }

    private sealed class WriteOnlyInterfaceKey : BaseEntity<int>, IWriteOnlyKey
    {
        public Guid HouseholdId { get; set; }
    }

    public interface IDefaultKey
    {
        [TenantKey]
        Guid HouseholdId
        {
            get => Guid.Empty;
            set { }
        }
    }

    private sealed class DefaultInterfaceKey : BaseEntity<int>, IDefaultKey;

    /// <summary>Another interface that marks the same key, which the class implements with one property.</summary>
    public interface IHouseholdScoped
    {
        [TenantKey]
        Guid HouseholdId { get; set; }
    }

    private sealed class TwoInterfacesOneProperty : BaseEntity<int>, IHouseholdOwned, IHouseholdScoped
    {
        public Guid HouseholdId { get; set; }
    }

    /// <summary>A generic interface whose key doesn't depend on its type argument.</summary>
    public interface IOwned<T>
    {
        [TenantKey]
        Guid HouseholdId { get; set; }

        T? Tag { get; }
    }

    private sealed class OwnedTwice : BaseEntity<int>, IOwned<int>, IOwned<string>
    {
        public Guid HouseholdId { get; set; }

        int IOwned<int>.Tag => 0;

        string? IOwned<string>.Tag => null;
    }

    private sealed class InterfaceAndClassKeys : BaseEntity<int>, IHouseholdOwned
    {
        public Guid HouseholdId { get; set; }

        [TenantKey]
        public Guid CompanyId { get; set; }
    }

    private sealed class TwoKeys : BaseEntity<int>
    {
        [TenantKey]
        public Guid HouseholdId { get; set; }

        [TenantKey]
        public Guid CompanyId { get; set; }
    }

    private sealed class NullableKey : BaseEntity<int>
    {
        [TenantKey]
        public Guid? HouseholdId { get; set; }
    }

    private sealed class ReadOnlyKey : BaseEntity<int>
    {
        [TenantKey]
        public Guid HouseholdId { get; private set; }
    }

    private sealed class BothKeys : BaseEntity<int>, ITenantEntity<Guid>
    {
        public Guid TenantId { get; set; }

        [TenantKey]
        public Guid HouseholdId { get; set; }
    }

    private sealed class Plain : BaseEntity<int>;

    [Theory]
    [InlineData(typeof(Invoice), "TenantId", typeof(Guid))]
    [InlineData(typeof(Chore), "HouseholdId", typeof(Guid))]
    [InlineData(typeof(Owned), "CompanyId", typeof(string))]
    [InlineData(typeof(DerivedOwned), "CompanyId", typeof(string))]
    [InlineData(typeof(Meter), "HouseholdId", typeof(Guid))]
    [InlineData(typeof(DerivedMeter), "HouseholdId", typeof(Guid))]
    [InlineData(typeof(MarkedTwice), "HouseholdId", typeof(Guid))]
    [InlineData(typeof(TenantIdMarkedToo), "TenantId", typeof(Guid))]
    [InlineData(typeof(TwoInterfacesOneProperty), "HouseholdId", typeof(Guid))]
    [InlineData(typeof(OwnedTwice), "HouseholdId", typeof(Guid))]
    public void TheTenantKey_IsTheMarkedProperty_OnTheClassOrAnInterface(Type entityType, string name, Type keyType)
    {
        TenantTraits.IsTenantEntity(entityType).Should().BeTrue();
        TenantTraits.GetTenantKeyPropertyName(entityType).Should().Be(name);
        TenantTraits.GetTenantKeyType(entityType).Should().Be(keyType);
    }

    [Fact]
    public void AMarkedKey_IsReadAndWritten()
    {
        var chore = new Chore();
        var household = Guid.NewGuid();

        TenantTraits.SetTenantId(chore, household);

        chore.HouseholdId.Should().Be(household);
        TenantTraits.GetTenantId(chore).Should().Be(household);
    }

    [Fact]
    public void AKeyDeclaredOnAnInterface_IsReadAndWrittenThroughTheClassProperty()
    {
        var meter = new Meter();
        var household = Guid.NewGuid();

        TenantTraits.SetTenantId(meter, household);

        meter.HouseholdId.Should().Be(household);
        TenantTraits.GetTenantId(meter).Should().Be(household);
    }

    [Fact]
    public void ANonTenantEntity_HasNoTenantKey()
    {
        TenantTraits.IsTenantEntity(typeof(Plain)).Should().BeFalse();
        TenantTraits.GetTenantKeyPropertyName(typeof(Plain)).Should().BeNull();
    }

    [Theory]
    [InlineData(typeof(TwoKeys), "*more than one tenant key (HouseholdId, CompanyId)*")]
    [InlineData(typeof(NullableKey), "*HouseholdId' is a nullable Guid*")]
    [InlineData(typeof(ReadOnlyKey), "*public getter and setter*")]
    [InlineData(typeof(BothKeys), "*more than one tenant key (HouseholdId, TenantId)*")]
    [InlineData(typeof(InterfaceAndClassKeys), "*more than one tenant key*")]
    [InlineData(typeof(ExplicitKey), "*implements the tenant key 'IHouseholdOwned.HouseholdId' explicitly*")]
    [InlineData(typeof(WriteOnlyInterfaceKey), "*'IWriteOnlyKey.HouseholdId' has no getter*")]
    [InlineData(typeof(DefaultInterfaceKey), "*doesn't declare the tenant key 'IDefaultKey.HouseholdId'*default implementation*")]
    public void AnInvalidTenantKey_Throws_WithTheReason(Type entityType, string message)
    {
        var read = () => TenantTraits.GetTenantKeyType(entityType);

        read.Should().Throw<InvalidOperationException>().WithMessage(message);
    }
}
