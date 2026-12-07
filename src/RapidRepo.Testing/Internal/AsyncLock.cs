namespace RapidRepo.Testing.Internal;

/// <summary>
/// A lock that can be held across <c>await</c>, for the store's commits. Not reentrant: application code that runs
/// while it is held (a cloner, a key generator) runs through <see cref="Callback{T}"/>, and using the store from there
/// throws instead of waiting forever for the lock it is already inside.
/// </summary>
internal sealed class AsyncLock
{
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private readonly AsyncLocal<bool> _inCallback = new();

    public Releaser Enter()
    {
        EnsureNotInCallback();
        _semaphore.Wait();
        return new Releaser(_semaphore);
    }

    public async ValueTask<Releaser> EnterAsync(CancellationToken cancellationToken)
    {
        EnsureNotInCallback();
        await _semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        return new Releaser(_semaphore);
    }

    /// <summary>Runs application code while the lock is held.</summary>
    public T Callback<T>(Func<T> callback)
    {
        var outer = _inCallback.Value;
        _inCallback.Value = true;

        try
        {
            return callback();
        }
        finally
        {
            _inCallback.Value = outer;
        }
    }

    /// <inheritdoc cref="Callback{T}" />
    public void Callback(Action callback) => Callback(() =>
    {
        callback();
        return true;
    });

    private void EnsureNotInCallback()
    {
        if (_inCallback.Value)
        {
            throw new InvalidOperationException(
                "An IEntityCloner or IKeyGenerator used the InMemoryStore it belongs to. They run while the store is " +
                "writing, so they must not read or write the store.");
        }
    }

    public readonly struct Releaser(SemaphoreSlim semaphore) : IDisposable
    {
        public void Dispose() => semaphore.Release();
    }
}
