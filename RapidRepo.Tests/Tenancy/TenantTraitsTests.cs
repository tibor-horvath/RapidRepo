using AwesomeAssertions;
using RapidRepo.Attributes;
using RapidRepo.Entities;
using RapidRepo.Entities.Interfaces;
using RapidRepo.Tenancy;

namespace RapidRepo.Tests.Tenancy;

/// <summary>
/// How <see cref="TenantTraits"/> finds an entity's tenant key: <c>TenantId</c> through
/// <see cref="ITenantEntity{TTenantKey}"/>, or the one property marked with <see cref="TenantKeyAttribute"/>.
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
    public void TheTenantKey_IsTenantId_OrTheMarkedProperty(Type entityType, string name, Type keyType)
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
    public void ANonTenantEntity_HasNoTenantKey()
    {
        TenantTraits.IsTenantEntity(typeof(Plain)).Should().BeFalse();
        TenantTraits.GetTenantKeyPropertyName(typeof(Plain)).Should().BeNull();
    }

    [Theory]
    [InlineData(typeof(TwoKeys), "*more than one property*HouseholdId, CompanyId*")]
    [InlineData(typeof(NullableKey), "*HouseholdId' is a nullable Guid*")]
    [InlineData(typeof(ReadOnlyKey), "*public getter and setter*")]
    [InlineData(typeof(BothKeys), "*also marks 'HouseholdId'*one tenant key*")]
    public void AnInvalidTenantKey_Throws_WithTheReason(Type entityType, string message)
    {
        var read = () => TenantTraits.GetTenantKeyType(entityType);

        read.Should().Throw<InvalidOperationException>().WithMessage(message);
    }
}
