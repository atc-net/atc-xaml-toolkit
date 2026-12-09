namespace Atc.XamlToolkit.WinUI.Tests.XUnitTestTypes;

using VirtualKey = Windows.System.VirtualKey;

/// <summary>
/// A main window view model that adds a shortcut of its own (F5) and keeps F11 from the base,
/// as the documentation describes.
/// </summary>
internal sealed class ShortcutMainWindowViewModel : MainWindowViewModelBase
{
    public int RefreshCount { get; private set; }

    public List<VirtualKey> KeysUp { get; } = [];

    public override void OnKeyDown(
        object sender,
        KeyRoutedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        base.OnKeyDown(sender, e);

        if (!e.Handled && e.Key == VirtualKey.F5)
        {
            RefreshCount++;
            e.Handled = true;
        }
    }

    public override void OnKeyUp(
        object sender,
        KeyRoutedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        base.OnKeyUp(sender, e);
        KeysUp.Add(e.Key);
    }
}