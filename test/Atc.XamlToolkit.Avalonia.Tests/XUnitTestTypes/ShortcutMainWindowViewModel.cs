namespace Atc.XamlToolkit.Avalonia.Tests.XUnitTestTypes;

/// <summary>
/// A main window view model that adds a shortcut of its own (F5) and keeps F11 from the base,
/// as the documentation describes.
/// </summary>
internal sealed class ShortcutMainWindowViewModel : MainWindowViewModelBase
{
    public int RefreshCount { get; private set; }

    public List<Key> KeysUp { get; } = [];

    public override void OnKeyDown(
        object sender,
        KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        base.OnKeyDown(sender, e);

        if (!e.Handled && e.Key == Key.F5)
        {
            RefreshCount++;
            e.Handled = true;
        }
    }

    public override void OnKeyUp(
        object sender,
        KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        base.OnKeyUp(sender, e);
        KeysUp.Add(e.Key);
    }
}