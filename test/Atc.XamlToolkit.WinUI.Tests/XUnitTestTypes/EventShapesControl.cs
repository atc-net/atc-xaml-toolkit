namespace Atc.XamlToolkit.WinUI.Tests.XUnitTestTypes;

/// <summary>
/// A control with an event of each handler shape <c>EventToCommandBehavior</c> takes besides <c>(object, EventArgs)</c>:
/// one parameter, none, a struct as event args, event args that are not <see cref="EventArgs"/>, and a return value; and
/// <see cref="Touched"/>, of a WinUI handler type, whose event args a test can create.
/// </summary>
[SuppressMessage("Design", "CA1003:Use generic event handler instances", Justification = "The behavior takes any handler type.")]
[SuppressMessage("Design", "MA0046:Use EventHandler<T> to declare events", Justification = "The behavior takes any handler type.")]
public sealed partial class EventShapesControl : Microsoft.UI.Xaml.Controls.Control
{
    public event Action<int>? ValueReported;

    public event Action? Pinged;

    public event EventHandler<int>? Counted;

    public event EventHandler<string>? Named;

    public event Func<string, bool>? Asked;

    public event TappedEventHandler? Touched;

    /// <summary>
    /// Raises an event with a value: the only parameter of <see cref="ValueReported"/> and <see cref="Asked"/>, the
    /// event args of <see cref="Counted"/>, <see cref="Named"/> and <see cref="Touched"/>; <see cref="Pinged"/> has none.
    /// </summary>
    /// <param name="eventName">The name of the event.</param>
    /// <param name="value">The value.</param>
    public void Signal(
        string eventName,
        object? value)
    {
        switch (eventName)
        {
            case nameof(ValueReported):
                ValueReported?.Invoke((int)value!);
                break;
            case nameof(Pinged):
                Pinged?.Invoke();
                break;
            case nameof(Counted):
                Counted?.Invoke(this, (int)value!);
                break;
            case nameof(Named):
                Named?.Invoke(this, (string)value!);
                break;
            case nameof(Asked):
                Asked?.Invoke((string)value!);
                break;
            case nameof(Touched):
                Touched?.Invoke(this, (TappedRoutedEventArgs)value!);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(eventName), eventName, "The control has no such event.");
        }
    }
}