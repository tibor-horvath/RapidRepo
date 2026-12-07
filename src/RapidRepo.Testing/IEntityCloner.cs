namespace RapidRepo.Testing;

/// <summary>
/// Defines what a row of an <see cref="InMemoryStore"/> is: how an entity is copied into and out of the store, and
/// when two copies hold the same values.
/// </summary>
/// <remarks>
/// The store never hands out or keeps the caller's instances. Commits and seeding store a copy, and reads return a
/// copy, so a test that changes an entity without committing never changes stored state. Change detection of tracked
/// entities compares an entity with the copy taken when it was read. The default, <see cref="EntityCloner.Default"/>,
/// copies scalar and owned members and leaves navigations out; replace it through
/// <see cref="InMemoryStoreOptions.Cloner"/> for entities it can't copy.
/// </remarks>
public interface IEntityCloner
{
    /// <summary>Copies <paramref name="entity"/> as a row: its own values, without related entities.</summary>
    /// <param name="entity">The entity.</param>
    /// <returns>A new instance of the same type.</returns>
    object Clone(object entity);

    /// <summary>
    /// Whether <paramref name="current"/> holds the same row values as <paramref name="original"/>, a copy made by
    /// <see cref="Clone"/>.
    /// </summary>
    /// <param name="original">The copy taken when the entity was read.</param>
    /// <param name="current">The entity as the application left it.</param>
    /// <returns><see langword="true"/> when nothing that <see cref="Clone"/> copies has changed.</returns>
    bool AreEqual(object original, object current);
}
