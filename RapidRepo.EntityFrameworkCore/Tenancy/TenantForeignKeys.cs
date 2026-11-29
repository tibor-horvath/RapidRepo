using Microsoft.EntityFrameworkCore.Metadata;
using RapidRepo.Tenancy;

namespace RapidRepo.EntityFrameworkCore.Internal;

/// <summary>
/// Which foreign keys can point across tenants, shared by the validation (which reports them) and the commit (which
/// checks them), so the two always agree.
/// </summary>
internal static class TenantForeignKeys
{
    /// <summary>
    /// Gets a value indicating whether <paramref name="foreignKey"/> refers to a tenant entity without being kept
    /// within the current tenant by the database. That holds only for a <em>tenant-entity</em> dependent that maps its
    /// tenant key to the principal's tenant key: the commit stamps and checks the dependent's tenant key, so the
    /// database then keeps the reference within the current tenant. The mapping is positional: at the position of the
    /// dependent's tenant key, the principal key must have the principal's tenant key. The two keys may have different
    /// names, such as a <c>HouseholdId</c> that refers to a <c>TenantId</c>. A dependent that is not a
    /// tenant entity is never exempt, even with a composite key that includes <c>TenantId</c>: nothing stamps or checks
    /// its <c>TenantId</c>, so the caller chooses it, and the database keeps the reference within <em>that</em> tenant,
    /// not the current one. Ownerships are left out: an owned entity always shares its owner's row or tenant.
    /// </summary>
    public static bool IsUnscoped(IReadOnlyForeignKey foreignKey) =>
        !foreignKey.IsOwnership
        && TenantTraits.IsTenantEntity(foreignKey.PrincipalEntityType.ClrType)
        && !(TenantTraits.IsTenantEntity(foreignKey.DeclaringEntityType.ClrType) && MapsTenantIdToTenantId(foreignKey));

    private static bool MapsTenantIdToTenantId(IReadOnlyForeignKey foreignKey)
    {
        var dependentKey = TenantTraits.GetTenantKeyPropertyName(foreignKey.DeclaringEntityType.ClrType);
        var principalKey = TenantTraits.GetTenantKeyPropertyName(foreignKey.PrincipalEntityType.ClrType);
        var principalProperties = foreignKey.PrincipalKey.Properties;

        for (var i = 0; i < foreignKey.Properties.Count; i++)
        {
            if (foreignKey.Properties[i].Name == dependentKey && principalProperties[i].Name == principalKey)
                return true;
        }

        return false;
    }
}
