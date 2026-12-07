namespace RapidRepo.Testing;

/// <summary>
/// Generates the keys of one entity type in an <see cref="InMemoryStore"/>, the way a database identity column or
/// key default would.
/// </summary>
/// <remarks>
/// The store creates one generator per entity type and calls it under its lock, so an implementation need not be
/// thread-safe. Keys are never handed back: a rolled-back insert does not free its key, as with an identity column.
/// Register a generator for a key type with <see cref="InMemoryStoreOptions.UseKeyGenerator{TKey}"/>; the store
/// generates <see cref="int"/>, <see cref="long"/> and <see cref="Guid"/> keys without one.
/// </remarks>
/// <typeparam name="TKey">The key type.</typeparam>
public interface IKeyGenerator<TKey>
    where TKey : notnull
{
    /// <summary>Returns a key that this generator has neither returned nor observed before.</summary>
    /// <returns>The new key.</returns>
    TKey Next();

    /// <summary>
    /// Tells the generator about a key the caller set, on insert or when seeding, so <see cref="Next"/> never
    /// returns it.
    /// </summary>
    /// <param name="key">The key in use.</param>
    void Observe(TKey key);
}
