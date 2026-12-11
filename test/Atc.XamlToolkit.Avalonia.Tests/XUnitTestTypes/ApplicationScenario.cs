namespace Atc.XamlToolkit.Avalonia.Tests.XUnitTestTypes;

/// <summary>
/// What happens in the application of a <c>MainWindowViewModelBase.OnClosing</c> test.
/// </summary>
public enum ApplicationScenario
{
    /// <summary>A window that is not the main window closes.</summary>
    AnotherWindowCloses,

    /// <summary>The main window closes.</summary>
    TheMainWindowCloses,

    /// <summary>The main window closes, after a Closing handler cancelled the close.</summary>
    TheMainWindowsCloseIsCancelled,

    /// <summary>A window closes while the application has no main window.</summary>
    AWindowClosesWithoutAMainWindow,

    /// <summary>The ApplicationExitCommand runs.</summary>
    TheExitCommandRuns,
}