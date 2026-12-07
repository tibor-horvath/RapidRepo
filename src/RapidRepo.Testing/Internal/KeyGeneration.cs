namespace RapidRepo.Testing.Internal;

/// <summary>An <see cref="IKeyGenerator{TKey}"/> without its type argument, for the store's untyped tables.</summary>
internal interface IKeySequence
{
    object Next();

    void Observe(object key);
}

/// <summary>Adapts an <see cref="IKeyGenerator{TKey}"/> to <see cref="IKeySequence"/>.</summary>
internal sealed class KeySequence<TKey>(IKeyGenerator<TKey> generator) : IKeySequence
    where TKey : notnull
{
    public object Next() => generator.Next();

    public void Observe(object key) => generator.Observe((TKey)key);
}

/// <summary>
/// Numeric keys counting up from 1, like an identity column. A key the caller sets moves the counter past it.
/// </summary>
internal sealed class SequentialKeyGenerator<TKey>(Func<TKey, TKey> increment) : IKeyGenerator<TKey>
    where TKey : struct, IComparable<TKey>
{
    private TKey _last;

    public TKey Next() => _last = increment(_last);

    public void Observe(TKey key)
    {
        if (key.CompareTo(_last) > 0)
            _last = key;
    }
}

/// <summary>
/// Version 7 <see cref="Guid"/>s. Keys created in different milliseconds sort by creation time; keys created in the same
/// millisecond have no guaranteed order.
/// </summary>
internal sealed class GuidKeyGenerator : IKeyGenerator<Guid>
{
    public Guid Next() => Guid.CreateVersion7();

    public void Observe(Guid key)
    {
        // Random keys don't collide; nothing to track.
    }
}
