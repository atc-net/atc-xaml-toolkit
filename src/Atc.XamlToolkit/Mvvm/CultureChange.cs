namespace Atc.XamlToolkit.Mvvm;

/// <summary>
/// Tells the objects that follow the culture that the language or the formats of the user interface changed.
/// </summary>
/// <remarks>
/// Call <see cref="NotifyChanged"/> once per switch, after the new culture is set. A view model follows the culture
/// when the class or its members carry <see cref="NotifyOnCultureChangeAttribute"/>: the source generator runs its
/// <c>partial void OnCultureChanged()</c> and raises the marked members, and the view model registers itself.
/// The listeners are held weakly, so a view model that is no longer used can be collected without unregistering.
/// </remarks>
public static class CultureChange
{
    private const int MinimumPruneThreshold = 64;

    private static readonly Lock SyncRoot = new();
    private static readonly List<WeakReference<ICultureChangeListener>> Listeners = [];
    private static int pruneThreshold = MinimumPruneThreshold;
    private static int generation;

    /// <summary>
    /// Gets the number of times <see cref="NotifyChanged"/> has been called. Used by generated code.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static int Generation => Volatile.Read(ref generation);

    /// <summary>
    /// Tells every registered listener that the culture changed: a change of the language, of the formats, or both.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Call it on the UI thread, after the new culture is set: the listeners run on the calling thread and raise
    /// <see cref="INotifyPropertyChanged.PropertyChanged"/>, which bindings expect on the UI thread.
    /// </para>
    /// <para>
    /// It runs in two phases: first <see cref="ICultureChangeListener.RefreshCultureDependentState"/> on every listener,
    /// then <see cref="ICultureChangeListener.RaiseCultureDependentProperties"/> on every listener. A listener that
    /// registers during the call is called from the next switch on.
    /// </para>
    /// <para>
    /// An exception from one listener does not stop the others. When all have run, a single exception is rethrown
    /// as it was; several are thrown together in an <see cref="AggregateException"/>.
    /// </para>
    /// </remarks>
    public static void NotifyChanged()
    {
        Interlocked.Increment(ref generation);

        var listeners = TakeLiveListeners();
        List<Exception>? exceptions = null;

        foreach (var listener in listeners)
        {
            Run(listener.RefreshCultureDependentState, ref exceptions);
        }

        foreach (var listener in listeners)
        {
            Run(listener.RaiseCultureDependentProperties, ref exceptions);
        }

        if (exceptions is null)
        {
            return;
        }

        if (exceptions.Count == 1)
        {
            ExceptionDispatchInfo.Capture(exceptions[0]).Throw();
        }

        throw new AggregateException(exceptions);
    }

    /// <summary>
    /// Registers a listener, held weakly, so <see cref="NotifyChanged"/> calls it.
    /// </summary>
    /// <param name="listener">The listener.</param>
    /// <remarks>
    /// A class derived from <see cref="ObservableObject"/> that implements <see cref="ICultureChangeListener"/>
    /// registers itself; do not register it again. Registering the same listener twice makes it run twice per switch.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="listener"/> is <see langword="null"/>.</exception>
    public static void Register(ICultureChangeListener listener)
    {
        ArgumentNullException.ThrowIfNull(listener);

        lock (SyncRoot)
        {
            Listeners.Add(new WeakReference<ICultureChangeListener>(listener));

            if (Listeners.Count < pruneThreshold)
            {
                return;
            }

            RemoveDeadListeners();
            pruneThreshold = System.Math.Max(MinimumPruneThreshold, Listeners.Count * 2);
        }
    }

    /// <summary>
    /// Registers a listener the first time this is called with the same <paramref name="registration"/> field, and
    /// refreshes it when the culture changed after it was created. Used by generated code, which registers an
    /// object that does not derive from <see cref="ObservableObject"/> when its <c>PropertyChanged</c> event gets
    /// its first subscriber.
    /// </summary>
    /// <param name="listener">The listener.</param>
    /// <param name="registration">A field of the listener, 0 until it is registered.</param>
    /// <param name="generationAtCreation">The <see cref="Generation"/> when the listener was created.</param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void RegisterOnFirstSubscriber(
        ICultureChangeListener listener,
        ref int registration,
        int generationAtCreation)
    {
        ArgumentNullException.ThrowIfNull(listener);

        if (Interlocked.CompareExchange(ref registration, 1, 0) != 0)
        {
            return;
        }

        // Register first: a switch that runs while this method runs then reaches the listener, at worst twice.
        Register(listener);

        if (generationAtCreation != Generation)
        {
            listener.RefreshCultureDependentState();
        }
    }

    private static List<ICultureChangeListener> TakeLiveListeners()
    {
        lock (SyncRoot)
        {
            var live = new List<ICultureChangeListener>(Listeners.Count);
            Listeners.RemoveAll(reference =>
            {
                if (!reference.TryGetTarget(out var listener))
                {
                    return true;
                }

                live.Add(listener);
                return false;
            });

            return live;
        }
    }

    private static void RemoveDeadListeners()
        => Listeners.RemoveAll(reference => !reference.TryGetTarget(out _));

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Collected and rethrown after the other listeners have run.")]
    private static void Run(
        Action action,
        ref List<Exception>? exceptions)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            exceptions ??= [];
            exceptions.Add(ex);
        }
    }
}