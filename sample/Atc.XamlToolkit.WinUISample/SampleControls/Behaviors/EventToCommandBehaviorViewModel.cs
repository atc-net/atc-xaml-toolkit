namespace Atc.XamlToolkit.WinUISample.SampleControls.Behaviors;

public partial class EventToCommandBehaviorViewModel : ViewModelBase
{
    [ObservableProperty]
    private int clickCount;

    [ObservableProperty]
    private string lastSelection = "None";

    [ObservableProperty]
    private int textChangeCount;

    [ObservableProperty]
    private string lastParameter = "None";

    [ObservableProperty]
    private string mouseState = "Outside";

    [ObservableProperty]
    private int pressCount;

    [ObservableProperty]
    private int pressCountWithoutHandledEventsToo;

    [ObservableProperty]
    private SolidColorBrush borderBackground = new(Colors.LightGray);

    public ObservableCollection<string> Items { get; } =
    [
        "Item 1",
        "Item 2",
        "Item 3",
        "Item 4",
        "Item 5",
    ];

    [RelayCommand]
    private void ButtonClick()
    {
        ClickCount++;
    }

    /// <summary>
    /// Gets the item the selection added: the view converts the event args (EventArgsConverter), so the view model
    /// knows nothing of the UI framework's SelectionChangedEventArgs.
    /// </summary>
    /// <param name="item">The item, or <see langword="null"/> when the selection added none.</param>
    [RelayCommand]
    private void SelectionChanged(object? item)
    {
        LastSelection = item?.ToString() ?? "None";
    }

    [RelayCommand]
    private void TextChanged(object? parameter)
    {
        TextChangeCount++;
        LastParameter = parameter?.ToString() ?? "null";
    }

    [RelayCommand]
    private void MouseEnter()
    {
        MouseState = "Inside";
        BorderBackground = new SolidColorBrush(Colors.LightBlue);
    }

    [RelayCommand]
    private void MouseLeave()
    {
        MouseState = "Outside";
        BorderBackground = new SolidColorBrush(Colors.LightGray);
    }

    [RelayCommand]
    private void ButtonPressed()
    {
        PressCount++;
    }

    [RelayCommand]
    private void ButtonPressedWithoutHandledEventsToo()
    {
        PressCountWithoutHandledEventsToo++;
    }
}