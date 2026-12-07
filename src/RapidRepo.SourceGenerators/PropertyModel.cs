using System.Collections.Generic;

namespace RapidRepo.SourceGenerators;

internal sealed class PropertyModel
{
    public PropertyModel(
        string name,
        string typeDisplay,
        string implementation,
        IReadOnlyList<string> namespaces,
        string typeKey,
        string entityKey)
    {
        Name = name;
        TypeDisplay = typeDisplay;
        Implementation = implementation;
        Namespaces = namespaces;
        TypeKey = typeKey;
        EntityKey = entityKey;
    }

    public string Name { get; }

    /// <summary>The property type as written in the generated code.</summary>
    public string TypeDisplay { get; }

    public string Implementation { get; }
    public IReadOnlyList<string> Namespaces { get; }

    /// <summary>
    /// The property type fully qualified, for telling whether two properties of the same name have the same type
    /// however each one writes it.
    /// </summary>
    public string TypeKey { get; }

    /// <summary>
    /// The entity type the repository reads and writes, fully qualified, for telling whether two properties of the
    /// same name but different types cover the same entity.
    /// </summary>
    public string EntityKey { get; }
}
