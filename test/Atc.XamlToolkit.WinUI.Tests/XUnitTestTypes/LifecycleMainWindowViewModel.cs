namespace Atc.XamlToolkit.WinUI.Tests.XUnitTestTypes;

/// <summary>
/// A main window view model that records the calls to <see cref="OnLoaded"/> and <see cref="OnClosing"/>.
/// </summary>
/// <remarks>
/// <see cref="OnClosing"/> does not call the base, which would end the test program with
/// <c>Application.Current.Exit()</c>.
/// </remarks>
internal sealed class LifecycleMainWindowViewModel : MainWindowViewModelBase
{
    public List<string> Calls { get; } = [];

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
        => Calls.Add(nameof(OnClosing));
}