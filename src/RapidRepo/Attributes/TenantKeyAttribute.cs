using RapidRepo.Entities.Interfaces;

namespace RapidRepo.Attributes;

/// <summary>
/// Marks the tenant key of a tenant entity, such as <c>TenantId</c> or <c>HouseholdId</c>: the property that holds
/// the tenant the row belongs to. Reads of the entity return only the current tenant's rows, a new entity is stamped
/// with the current tenant, and a commit refuses to write a row of another tenant.
/// </summary>
/// <remarks>
/// <para>
/// Put it on the entity's property, or on a property of an interface the entity implements, to declare the key once
/// for many entities. <see cref="ITenantEntity{TTenantKey}"/> is such an interface: its <c>TenantId</c> carries this
/// attribute. An entity implements an interface key with a public property of the same name, which the provider maps.
/// </para>
/// <para>
/// The property's type is the tenant key type, such as <see cref="Guid"/> or <see cref="string"/>; it can't be a
/// nullable value type. An entity has exactly one tenant key, with a public getter and setter.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// public interface IHouseholdOwned
/// {
///     [TenantKey]
///     Guid HouseholdId { get; set; }
/// }
///
/// public class Chore : BaseEntity&lt;int&gt;, IHouseholdOwned
/// {
///     public Guid HouseholdId { get; set; }
/// }
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Property, Inherited = true, AllowMultiple = false)]
public sealed class TenantKeyAttribute : Attribute
{
}
