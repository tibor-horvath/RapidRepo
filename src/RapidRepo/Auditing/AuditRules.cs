namespace RapidRepo.Auditing;

/// <summary>
/// The audit columns a change sets. Each flag covers the time column and, where the entity records it, the user
/// column: <see cref="Created"/> is <c>CreatedAt</c> and <c>CreatedBy</c>, and so on.
/// </summary>
[Flags]
internal enum AuditColumns
{
    None = 0,

    /// <summary><c>CreatedAt</c> and <c>CreatedBy</c>.</summary>
    Created = 1,

    /// <summary><c>ModifiedAt</c> and <c>ModifiedBy</c>.</summary>
    Modified = 2,

    /// <summary><c>DeletedAt</c> and <c>DeletedBy</c>, set.</summary>
    Deleted = 4,

    /// <summary><c>DeletedAt</c> and <c>DeletedBy</c>, cleared.</summary>
    ClearDeleted = 8,
}

/// <summary>
/// Which audit columns each kind of change sets. Shared by <see cref="AuditStamper{TUserKey}"/>, which stamps loaded
/// entities at commit, and the bulk write planner, which turns the same columns into set-based assignments, so the
/// two can't drift apart.
/// </summary>
internal static class AuditRules
{
    public static AuditColumns For(EntityChangeKind kind) => kind switch
    {
        EntityChangeKind.Added => AuditColumns.Created,
        EntityChangeKind.Modified => AuditColumns.Modified,
        EntityChangeKind.SoftDeleted => AuditColumns.Modified | AuditColumns.Deleted,
        EntityChangeKind.Restored => AuditColumns.Modified | AuditColumns.ClearDeleted,
        _ => AuditColumns.None,
    };
}
