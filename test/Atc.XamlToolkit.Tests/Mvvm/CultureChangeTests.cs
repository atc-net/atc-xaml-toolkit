namespace Atc.XamlToolkit.Tests.Mvvm;

[Collection(nameof(CultureChangeGroup))]
[SuppressMessage("Major Code Smell", "S1215:\"GC.Collect\" should not be called", Justification = "Required to verify weak-reference behaviour.")]
public sealed class CultureChangeTests
{
    [Fact]
    public void NotifyChanged_RunsEveryRefreshBeforeAnyRaise()
    {
        // Arrange
        var log = new List<string>();
        var a = new RecordingListener("a", log);
        var b = new RecordingListener("b", log);
        CultureChange.Register(a);
        CultureChange.Register(b);

        // Act
        CultureChange.NotifyChanged();

        // Assert
        log.Should().Equal("a.refresh", "b.refresh", "a.raise", "b.raise");
    }

    [Fact]
    public void NotifyChanged_WhenOneListenerThrows_RunsTheOthersAndRethrowsTheException()
    {
        // Arrange
        var log = new List<string>();
        var exception = new InvalidOperationException("The refresh failed.");
        var a = new RecordingListener("a", log) { RefreshException = exception };
        var b = new RecordingListener("b", log);
        CultureChange.Register(a);
        CultureChange.Register(b);

        try
        {
            // Act
            var act = () => CultureChange.NotifyChanged();

            // Assert
            act.Should().Throw<InvalidOperationException>().Which.Should().BeSameAs(exception);
            log.Should().Equal("b.refresh", "a.raise", "b.raise");
        }
        finally
        {
            a.RefreshException = null;
        }
    }

    [Fact]
    public void NotifyChanged_WhenTwoListenersThrow_ThrowsAnAggregateException()
    {
        // Arrange
        var log = new List<string>();
        var first = new InvalidOperationException("The first refresh failed.");
        var second = new InvalidOperationException("The second refresh failed.");
        var a = new RecordingListener("a", log) { RefreshException = first };
        var b = new RecordingListener("b", log) { RefreshException = second };
        CultureChange.Register(a);
        CultureChange.Register(b);

        try
        {
            // Act
            var act = () => CultureChange.NotifyChanged();

            // Assert
            act.Should().Throw<AggregateException>().Which.InnerExceptions.Should().Equal(first, second);
        }
        finally
        {
            a.RefreshException = null;
            b.RefreshException = null;
        }
    }

    [Fact]
    public void NotifyChanged_WhenAListenerRegistersAnotherDuringTheNotification_DoesNotCallItThisRound()
    {
        // Arrange
        var log = new List<string>();
        var c = new RecordingListener("c", log);
        var a = new RecordingListener("a", log) { OnRefresh = () => CultureChange.Register(c) };
        CultureChange.Register(a);

        // Act
        CultureChange.NotifyChanged();

        // Assert
        log.Should().Equal("a.refresh", "a.raise");

        log.Clear();
        a.OnRefresh = null;
        CultureChange.NotifyChanged();
        log.Should().Equal("a.refresh", "c.refresh", "a.raise", "c.raise");
    }

    [Fact]
    public void Register_DoesNotKeepTheListenerAlive()
    {
        // Arrange
        var listener = RegisterAbandonedListener();

        // Act
        ForceFullGarbageCollection();

        // Assert
        listener.IsAlive.Should().BeFalse();
    }

    [Fact]
    public void NotifyChanged_DropsCollectedListeners()
    {
        // Arrange
        RegisterAbandonedListener();
        ForceFullGarbageCollection();

        // Act
        CultureChange.NotifyChanged();

        // Assert
        GetRegisteredListeners().Count(x => !x.TryGetTarget(out _)).Should().Be(0);
    }

    [Fact]
    public void ObservableObject_RegistersAnInstanceThatIsAListener()
    {
        // Arrange
        var log = new List<string>();
        var listening = new ListeningObject("o", log);

        // Act
        CultureChange.NotifyChanged();

        // Assert
        log.Should().Equal("o.refresh", "o.raise");
        GC.KeepAlive(listening);
    }

    [Fact]
    public void ObservableObject_DoesNotRegisterAnInstanceThatIsNotAListener()
    {
        // Arrange
        var before = GetRegisteredListeners().Count;

        // Act
        var plain = new PlainObject();

        // Assert
        GetRegisteredListeners().Count.Should().Be(before);
        GC.KeepAlive(plain);
    }

    [Fact]
    public void RegisterOnFirstSubscriber_RegistersOnce()
    {
        // Arrange
        var log = new List<string>();
        var listener = new RecordingListener("x", log);
        var registration = 0;
        var generation = CultureChange.Generation;

        // Act
        CultureChange.RegisterOnFirstSubscriber(listener, ref registration, generation);
        CultureChange.RegisterOnFirstSubscriber(listener, ref registration, generation);
        CultureChange.NotifyChanged();

        // Assert
        log.Should().Equal("x.refresh", "x.raise");
    }

    [Fact]
    public void RegisterOnFirstSubscriber_CatchesUpWhenTheCultureChangedSinceCreation()
    {
        // Arrange
        var log = new List<string>();
        var listener = new RecordingListener("x", log);
        var registration = 0;
        var generation = CultureChange.Generation;
        CultureChange.NotifyChanged();

        // Act
        CultureChange.RegisterOnFirstSubscriber(listener, ref registration, generation);

        // Assert
        log.Should().Equal("x.refresh");
    }

    [Fact]
    public void RegisterOnFirstSubscriber_WithoutACultureChangeSinceCreation_DoesNotRefresh()
    {
        // Arrange
        var log = new List<string>();
        var listener = new RecordingListener("x", log);
        var registration = 0;

        // Act
        CultureChange.RegisterOnFirstSubscriber(listener, ref registration, CultureChange.Generation);

        // Assert
        log.Should().BeEmpty();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference RegisterAbandonedListener()
    {
        var listener = new RecordingListener("gone", []);
        CultureChange.Register(listener);
        return new WeakReference(listener);
    }

    private static List<WeakReference<ICultureChangeListener>> GetRegisteredListeners()
        => (List<WeakReference<ICultureChangeListener>>)typeof(CultureChange)
            .GetField("Listeners", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .GetValue(obj: null)!;

    private static void ForceFullGarbageCollection()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    private sealed class RecordingListener(
        string name,
        List<string> log)
        : ICultureChangeListener
    {
        public Exception? RefreshException { get; set; }

        public Action? OnRefresh { get; set; }

        public void RefreshCultureDependentState()
        {
            if (RefreshException is not null)
            {
                throw RefreshException;
            }

            log.Add($"{name}.refresh");
            OnRefresh?.Invoke();
        }

        public void RaiseCultureDependentProperties()
            => log.Add($"{name}.raise");
    }

    private sealed class ListeningObject(
        string name,
        List<string> log)
        : ObservableObject, ICultureChangeListener
    {
        public void RefreshCultureDependentState()
            => log.Add($"{name}.refresh");

        public void RaiseCultureDependentProperties()
            => log.Add($"{name}.raise");
    }

    private sealed class PlainObject : ObservableObject;
}