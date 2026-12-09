using RapidRepo.Tenancy;
using RapidRepo.UnitOfWork;

namespace RapidRepo.Testing.Internal;

/// <summary>
/// Runs a commit's changes through the core's <see cref="TenantCommitGuard"/>, with the stored rows it needs: the
/// tenant of each updated or removed row, and of each row a new or changed foreign key refers to. Each tenant it checks
/// against is recorded on the session, and the write checks it again under the store's lock.
/// </summary>
internal sealed class TenantRules(InMemorySession session)
{
    /// <param name="changes">The commit's changes.</param>
    /// <param name="createGuard">Creates the commit's guard; called only when a change needs it.</param>
    /// <exception cref="TenantViolationException">A change breaks a tenant rule.</exception>
    public void Enforce(IReadOnlyList<InMemoryStagedChange> changes, Func<TenantCommitGuard> createGuard)
    {
        session.ClearTenantExpectations();

        TenantCommitGuard? guard = null;
        TenantCommitGuard Guard() => guard ??= createGuard();

        foreach (var change in changes)
        {
            if (TenantTraits.IsTenantEntity(change.Entry.Table))
                CheckTenantEntity(change, Guard);

            if (change.State is StagedChangeState.Added or StagedChangeState.Modified)
                CheckReferences(change, Guard);
        }
    }

    private void CheckTenantEntity(InMemoryStagedChange change, Func<TenantCommitGuard> guard)
    {
        if (change.State == StagedChangeState.Added)
        {
            guard().ApplyToAdded(change.Entity);
            return;
        }

        var kind = change.State == StagedChangeState.Deleted ? TenantWriteKind.Delete : TenantWriteKind.Update;

        // Checked against the tenant stored in the row: the instance may come from a request body.
        if (Stored(change.Entry.Key) is { } stored)
        {
            var tenant = TenantTraits.GetTenantId(stored);
            guard().VerifyExisting(change.Entity, kind, tenant);
            session.ExpectTenant(change.Entry.Key!.Value, tenant, change.Entity);
        }
        else
            guard().VerifyExisting(change.Entity, kind);
    }

    private void CheckReferences(InMemoryStagedChange change, Func<TenantCommitGuard> guard)
    {
        var options = session.Store.Options;
        object? stored = null;
        var storedRead = false;

        foreach (var foreignKey in options.ForeignKeysOf(change.Entry.Table))
        {
            if (!TenantTraits.IsTenantEntity(foreignKey.PrincipalType) || foreignKey.ValueOf(change.Entity) is not { } principalKey)
                continue;

            if (change.State == StagedChangeState.Modified)
            {
                if (!storedRead)
                    (stored, storedRead) = (Stored(change.Entry.Key), true);

                // A reference the update doesn't change was checked when it was written.
                if (stored is not null && Equals(foreignKey.ValueOf(stored), principalKey))
                    continue;
            }

            // A missing row can't belong to another tenant; one added in this commit gets the current tenant.
            var principalRow = new RowKey(foreignKey.PrincipalType, principalKey);

            if (Stored(principalRow) is { } principal)
            {
                var tenant = TenantTraits.GetTenantId(principal);
                guard().VerifyReference(change.Entity, foreignKey.PrincipalType, [foreignKey.PropertyName], tenant);
                session.ExpectTenant(principalRow, tenant, change.Entity);
            }
        }
    }

    /// <summary>
    /// Refuses a bulk update that would make rows refer to another tenant's row, as a commit does. A reference whose
    /// new value is computed from each row can't be checked first, so it is refused too. Nothing is checked in a host
    /// scope.
    /// </summary>
    public void CheckBulkReferences<TEntity>(BulkUpdatePlan<TEntity> plan, Func<TenantCommitGuard> createGuard)
        where TEntity : class
    {
        TenantCommitGuard? guard = null;

        foreach (var foreignKey in session.Store.Options.ForeignKeysOf(typeof(TEntity)))
        {
            if (!TenantTraits.IsTenantEntity(foreignKey.PrincipalType)
                || plan.Assignments.FirstOrDefault(a => a.Property.Name == foreignKey.PropertyName) is not { } assignment)
            {
                continue;
            }

            guard ??= createGuard();
            if (guard.IsHostScope)
                return;

            if (!assignment.TryGetValue(out var principalKey))
                guard.RejectUnverifiableBulkReference(typeof(TEntity), foreignKey.PrincipalType, [foreignKey.PropertyName]);

            // A missing row can't belong to another tenant.
            if (principalKey is not null && Stored(new RowKey(foreignKey.PrincipalType, principalKey)) is { } principal)
                guard.VerifyBulkReference(typeof(TEntity), foreignKey.PrincipalType, [foreignKey.PropertyName], TenantTraits.GetTenantId(principal));
        }
    }

    private object? Stored(RowKey? key) => key is { } existing ? session.FindStored(existing) : null;
}
