namespace RapidRepo.SourceGenerators;

/// <summary>
/// A repository property of an attributed unit-of-work interface that the class implements explicitly, because the
/// class's own property of that name has another type for the same entity.
/// </summary>
internal sealed class ExplicitImplementation
{
    public ExplicitImplementation(string @interface, PropertyModel property)
    {
        Interface = @interface;
        Property = property;
    }

    /// <summary>The interface that declares the property, fully qualified.</summary>
    public string Interface { get; }

    /// <summary>The property, as the interface declares it.</summary>
    public PropertyModel Property { get; }
}
