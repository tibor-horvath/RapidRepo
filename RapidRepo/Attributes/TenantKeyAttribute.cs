using RapidRepo.Entities.Interfaces;

namespace RapidRepo.Attributes;

/// <summary>
/// Makes an entity a tenant entity whose tenant key keeps a domain name, such as <c>HouseholdId</c>: the property
/// holds the tenant the row belongs to. The entity gets the same rules as an <see cref="ITenantEntity{TTenantKey}"/>:
/// reads return only the current tenant's rows, a new entity is stamped with the current tenant, and a commit refuses
/// to write a row of another tenant.
/// </summary>
/// <remarks>
/// <para>
/// The property's type is the tenant key type, such as <see cref="Guid"/> or <see cref="string"/>; it can't be a
/// nullable value type. An entity has exactly one tenant key, with a public getter and setter.
/// </para>
/// <para>
/// An <see cref="ITenantEntity{TTenantKey}"/> uses <c>TenantId</c> and needs no attribute.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// public class Chore : BaseEntity&lt;int&gt;
/// {
///     [TenantKey]
///     public Guid HouseholdId { get; set; }
/// }
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Property, Inherited = true, AllowMultiple = false)]
public sealed class TenantKeyAttribute : Attribute
{
}
