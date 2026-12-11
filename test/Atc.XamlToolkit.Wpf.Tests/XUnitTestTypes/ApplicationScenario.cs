namespace Atc.XamlToolkit.Wpf.Tests.XUnitTestTypes;

/// <summary>
/// What happens in the WPF application of <c>MainWindowViewModelBaseApplicationTests</c>.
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