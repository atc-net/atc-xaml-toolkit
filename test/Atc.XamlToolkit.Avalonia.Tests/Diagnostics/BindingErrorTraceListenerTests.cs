using AvaloniaLogArea = global::Avalonia.Logging.LogArea;
using AvaloniaLogEventLevel = global::Avalonia.Logging.LogEventLevel;
using AvaloniaLogger = global::Avalonia.Logging.Logger;
using BindingErrorEventArgs = Atc.XamlToolkit.Diagnostics.BindingErrorEventArgs;
using BindingErrorTraceListener = Atc.XamlToolkit.Diagnostics.BindingErrorTraceListener;

namespace Atc.XamlToolkit.Avalonia.Tests.Diagnostics;

[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "xUnit test fixture.")]
public sealed class BindingErrorTraceListenerTests : IDisposable
{
    public BindingErrorTraceListenerTests()
    {
        // Make sure no prior test left a sink installed.
        BindingErrorTraceListener.CloseTrace();
    }

    public void Dispose()
    {
        BindingErrorTraceListener.CloseTrace();
    }

    [Fact]
    public void StartTrace_BindingArea_RaisesBindingErrorOccurred()
    {
        BindingErrorEventArgs? captured = null;
        EventHandler<BindingErrorEventArgs> handler = (_, args) => captured = args;

        BindingErrorTraceListener.BindingErrorOccurred += handler;

        try
        {
            BindingErrorTraceListener.StartTrace();

            AvaloniaLogger.Sink!.Log(
                AvaloniaLogEventLevel.Warning,
                AvaloniaLogArea.Binding,
                source: null,
                "Binding leak: {0}",
                "FooProperty");

            Assert.NotNull(captured);
            Assert.Contains("FooProperty", captured!.Message, StringComparison.Ordinal);
        }
        finally
        {
            BindingErrorTraceListener.BindingErrorOccurred -= handler;
        }
    }

    [Fact]
    public void StartTrace_NamedPlaceholderTemplate_RaisesFormattedMessage()
    {
        BindingErrorEventArgs? captured = null;
        EventHandler<BindingErrorEventArgs> handler = (_, args) => captured = args;

        BindingErrorTraceListener.BindingErrorOccurred += handler;

        try
        {
            BindingErrorTraceListener.StartTrace();

            // The template Avalonia's BindingExpression uses when it logs a binding error.
            AvaloniaLogger.Sink!.Log(
                AvaloniaLogEventLevel.Warning,
                AvaloniaLogArea.Binding,
                source: null,
                "An error occurred binding {Property} to {Expression} at {ExpressionErrorPoint}: {Message}",
                "Text",
                "FirstName",
                "$parent",
                "Could not find a matching property accessor.");

            Assert.NotNull(captured);
            Assert.Equal(
                "An error occurred binding Text to FirstName at $parent: Could not find a matching property accessor.",
                captured!.Message);
        }
        finally
        {
            BindingErrorTraceListener.BindingErrorOccurred -= handler;
        }
    }

    [Theory]
    [InlineData("Set {Property} to {$Value} with priority {Priority}", "Set A to B with priority C")]
    [InlineData("Positional {1} then {0}", "Positional B then A")]
    [InlineData("Escaped {{braces}} and {Property}", "Escaped {braces} and A")]
    [InlineData("More {First} {Second} {Third} {Fourth}", "More A B C {Fourth}")]
    [InlineData("Unclosed {Property", "Unclosed {Property")]
    public void StartTrace_Template_RaisesFormattedMessage(
        string template,
        string expected)
    {
        BindingErrorEventArgs? captured = null;
        EventHandler<BindingErrorEventArgs> handler = (_, args) => captured = args;

        BindingErrorTraceListener.BindingErrorOccurred += handler;

        try
        {
            BindingErrorTraceListener.StartTrace();

            AvaloniaLogger.Sink!.Log(
                AvaloniaLogEventLevel.Warning,
                AvaloniaLogArea.Binding,
                source: null,
                template,
                "A",
                "B",
                "C");

            Assert.NotNull(captured);
            Assert.Equal(expected, captured!.Message);
        }
        finally
        {
            BindingErrorTraceListener.BindingErrorOccurred -= handler;
        }
    }

    [Fact]
    public void StartTrace_NonBindingArea_DoesNotRaiseEvent()
    {
        var raisedCount = 0;
        EventHandler<BindingErrorEventArgs> handler = (_, _) => raisedCount++;

        BindingErrorTraceListener.BindingErrorOccurred += handler;

        try
        {
            BindingErrorTraceListener.StartTrace();

            AvaloniaLogger.Sink!.Log(
                AvaloniaLogEventLevel.Warning,
                AvaloniaLogArea.Layout,
                source: null,
                "Layout pass complete");

            Assert.Equal(0, raisedCount);
        }
        finally
        {
            BindingErrorTraceListener.BindingErrorOccurred -= handler;
        }
    }

    [Fact]
    public void StartTrace_BelowMinimumLevel_DoesNotRaiseEvent()
    {
        var raisedCount = 0;
        EventHandler<BindingErrorEventArgs> handler = (_, _) => raisedCount++;

        BindingErrorTraceListener.BindingErrorOccurred += handler;

        try
        {
            BindingErrorTraceListener.StartTrace(AvaloniaLogEventLevel.Error);

            AvaloniaLogger.Sink!.Log(
                AvaloniaLogEventLevel.Warning,
                AvaloniaLogArea.Binding,
                source: null,
                "Below threshold");

            Assert.Equal(0, raisedCount);
        }
        finally
        {
            BindingErrorTraceListener.BindingErrorOccurred -= handler;
        }
    }

    [Fact]
    public void StartTrace_Twice_TheSecondMinimumLevelApplies()
    {
        var raisedCount = 0;
        EventHandler<BindingErrorEventArgs> handler = (_, _) => raisedCount++;

        BindingErrorTraceListener.BindingErrorOccurred += handler;

        try
        {
            BindingErrorTraceListener.StartTrace(AvaloniaLogEventLevel.Error);
            BindingErrorTraceListener.StartTrace(AvaloniaLogEventLevel.Warning);

            AvaloniaLogger.Sink!.Log(
                AvaloniaLogEventLevel.Warning,
                AvaloniaLogArea.Binding,
                source: null,
                "At the second threshold");

            Assert.Equal(1, raisedCount);
        }
        finally
        {
            BindingErrorTraceListener.BindingErrorOccurred -= handler;
        }
    }

    [Fact]
    public void StartTrace_Twice_RaisesEachErrorOnce()
    {
        var raisedCount = 0;
        EventHandler<BindingErrorEventArgs> handler = (_, _) => raisedCount++;

        BindingErrorTraceListener.BindingErrorOccurred += handler;

        try
        {
            BindingErrorTraceListener.StartTrace();
            BindingErrorTraceListener.StartTrace();

            AvaloniaLogger.Sink!.Log(
                AvaloniaLogEventLevel.Error,
                AvaloniaLogArea.Binding,
                source: null,
                "One error");

            Assert.Equal(1, raisedCount);
        }
        finally
        {
            BindingErrorTraceListener.BindingErrorOccurred -= handler;
        }
    }

    [Fact]
    public void CloseTrace_AfterTwoStarts_RestoresTheSinkFromBeforeTheFirst()
    {
        var previous = AvaloniaLogger.Sink;

        BindingErrorTraceListener.StartTrace(AvaloniaLogEventLevel.Error);
        BindingErrorTraceListener.StartTrace(AvaloniaLogEventLevel.Warning);
        BindingErrorTraceListener.CloseTrace();

        Assert.Same(previous, AvaloniaLogger.Sink);
    }

    [Fact]
    public void CloseTrace_RestoresPreviousSink()
    {
        var previous = AvaloniaLogger.Sink;

        BindingErrorTraceListener.StartTrace();
        Assert.NotSame(previous, AvaloniaLogger.Sink);

        BindingErrorTraceListener.CloseTrace();
        Assert.Same(previous, AvaloniaLogger.Sink);
    }

    /// <summary>
    /// A sink set after StartTrace wraps the listener's sink. Putting back the sink from before StartTrace would
    /// drop it: the listener's sink stays in the chain and stops forwarding.
    /// </summary>
    [Fact]
    public void CloseTrace_AfterAnotherSinkWrappedIt_KeepsThatSinkAndStopsForwarding()
    {
        var previous = AvaloniaLogger.Sink;
        var raised = 0;
        EventHandler<BindingErrorEventArgs> handler = (_, _) => raised++;

        BindingErrorTraceListener.BindingErrorOccurred += handler;

        try
        {
            BindingErrorTraceListener.StartTrace();
            var wrapper = new WrappingSink(AvaloniaLogger.Sink!);
            AvaloniaLogger.Sink = wrapper;

            BindingErrorTraceListener.CloseTrace();

            Assert.Same(wrapper, AvaloniaLogger.Sink);

            wrapper.Log(
                AvaloniaLogEventLevel.Warning,
                AvaloniaLogArea.Binding,
                source: null,
                "Binding error");

            Assert.Equal(0, raised);
        }
        finally
        {
            BindingErrorTraceListener.BindingErrorOccurred -= handler;
            AvaloniaLogger.Sink = previous;
        }
    }

    [Fact]
    public void CloseTrace_WithoutStart_IsSafe()
    {
        // Should not throw or modify the sink.
        var previous = AvaloniaLogger.Sink;
        BindingErrorTraceListener.CloseTrace();
        Assert.Same(previous, AvaloniaLogger.Sink);
    }

    /// <summary>
    /// A sink that passes everything on, as a logging integration set after StartTrace does.
    /// </summary>
    private sealed class WrappingSink(global::Avalonia.Logging.ILogSink inner) : global::Avalonia.Logging.ILogSink
    {
        public bool IsEnabled(
            AvaloniaLogEventLevel level,
            string area)
            => inner.IsEnabled(level, area);

        public void Log(
            AvaloniaLogEventLevel level,
            string area,
            object? source,
            string messageTemplate)
            => inner.Log(level, area, source, messageTemplate);

        public void Log(
            AvaloniaLogEventLevel level,
            string area,
            object? source,
            string messageTemplate,
            params object?[] propertyValues)
            => inner.Log(level, area, source, messageTemplate, propertyValues);
    }
}