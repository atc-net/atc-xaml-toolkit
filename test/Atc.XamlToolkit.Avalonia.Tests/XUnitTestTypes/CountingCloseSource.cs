namespace Atc.XamlToolkit.Avalonia.Tests.XUnitTestTypes;

/// <summary>
/// An <see cref="IRequestClose"/> that counts its handlers, to see whether a window still listens.
/// </summary>
public sealed class CountingCloseSource : IRequestClose
{
    private EventHandler<CloseRequestedEventArgs>? closeRequested;

    public event EventHandler<CloseRequestedEventArgs>? CloseRequested
    {
        add
        {
            closeRequested += value;
            HandlerCount++;
        }

        remove
        {
            closeRequested -= value;
            HandlerCount--;
        }
    }

    public int HandlerCount { get; private set; }

    public void Close(bool? dialogResult)
        => closeRequested?.Invoke(this, new CloseRequestedEventArgs(dialogResult));
}