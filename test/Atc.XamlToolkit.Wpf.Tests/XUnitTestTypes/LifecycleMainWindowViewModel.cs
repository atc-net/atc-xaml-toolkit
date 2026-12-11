namespace Atc.XamlToolkit.Wpf.Tests.XUnitTestTypes;

/// <summary>
/// A main window view model that shuts the app down with an exit code of its own, and records
/// the calls to <see cref="OnLoaded"/> and <see cref="OnClosing"/> before it hands them to the base.
/// </summary>
internal sealed class LifecycleMainWindowViewModel : MainWindowViewModelBase
{
    public const int ExitCode = 7;

    public List<string> Calls { get; } = [];

    protected override int ApplicationExitCode => ExitCode;

    public override void OnLoaded(
        object sender,
        RoutedEventArgs e)
    {
        Calls.Add(nameof(OnLoaded));
        base.OnLoaded(sender, e);
    }

    public override void OnClosing(
        object sender,
        CancelEventArgs e)
    {
        Calls.Add(nameof(OnClosing));
        base.OnClosing(sender, e);
    }
}