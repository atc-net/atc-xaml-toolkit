namespace Atc.XamlToolkit.Command;

/// <summary>
/// The cancellation token sources of an async command's runs that are in progress, shared by
/// <see cref="RelayCommandAsyncBase"/> and <see cref="RelayCommandAsyncBase{T}"/>.
/// </summary>
/// <remarks>
/// Every run gets its own token source, so a canceled token is never reused. <see cref="CancelAll"/> cancels every
/// run in progress, and a run disposes its own source when it ends. The command's protected
/// <c>cancellationTokenSource</c> field is passed by reference: it holds the source of the latest run in progress.
/// </remarks>
internal sealed class AsyncRunTokenSources
{
    private readonly List<CancellationTokenSource> running = [];

    /// <summary>
    /// Creates the token source of a run that starts.
    /// </summary>
    /// <param name="latest">The command's field for the latest run's source, set to the new one.</param>
    /// <returns>The run's token source; pass it to <see cref="Finish"/> when the run ends.</returns>
    public CancellationTokenSource Start(ref CancellationTokenSource? latest)
    {
        var tokenSource = new CancellationTokenSource();
        latest = tokenSource;

        lock (running)
        {
            running.Add(tokenSource);
        }

        return tokenSource;
    }

    /// <summary>
    /// Ends a run: clears <paramref name="latest"/> when it still holds the run's source, and disposes the source.
    /// </summary>
    /// <param name="tokenSource">The run's token source, from <see cref="Start"/>.</param>
    /// <param name="latest">The command's field for the latest run's source.</param>
    public void Finish(
        CancellationTokenSource tokenSource,
        ref CancellationTokenSource? latest)
    {
        Interlocked.CompareExchange(ref latest, value: null, tokenSource);

        lock (running)
        {
            running.Remove(tokenSource);
            tokenSource.Dispose();
        }
    }

    /// <summary>
    /// Cancels every run in progress.
    /// </summary>
    public void CancelAll()
    {
        // The token sources are cancelled outside the lock: cancelling runs the callbacks
        // registered on the token, and those must not block other runs from starting or
        // finishing. A run that ends meanwhile disposes its own source.
        CancellationTokenSource[] tokenSources;

        lock (running)
        {
            tokenSources = running.ToArray();
        }

        foreach (var tokenSource in tokenSources)
        {
            try
            {
                if (!tokenSource.IsCancellationRequested)
                {
                    tokenSource.Cancel();
                }
            }
            catch (ObjectDisposedException)
            {
                // The run finished in the meantime
            }
        }
    }

    /// <summary>
    /// Disposes <paramref name="latest"/> unless a run in progress owns it, and clears it.
    /// </summary>
    /// <param name="latest">The command's field for the latest run's source.</param>
    public void DisposeLatest(ref CancellationTokenSource? latest)
    {
        // A run that is in progress owns its token source and disposes it when it ends.
        // Disposing it here would make a later Cancel() throw.
        lock (running)
        {
            if (latest is { } tokenSource &&
                !running.Contains(tokenSource))
            {
                tokenSource.Dispose();
            }
        }

        latest = null;
    }
}