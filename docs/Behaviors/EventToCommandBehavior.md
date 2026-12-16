# EventToCommandBehavior

The `EventToCommandBehavior` enables you to execute commands in response to any UI event without writing code-behind. This is essential for maintaining clean MVVM architecture and keeping your ViewModels testable.

## Overview

Instead of handling events in code-behind:

```csharp
// ❌ Avoid this
private void Button_Click(object sender, RoutedEventArgs e)
{
    viewModel.HandleClick();
}
```

Use `EventToCommandBehavior` in XAML:

```xml
<!-- ✅ Do this -->
<behaviors:EventToCommandBehavior 
    EventName="Click"
    Command="{Binding HandleClickCommand}" />
```

## Properties

| Property | Type | Description |
|----------|------|-------------|
| `EventName` | `string` | Name of the event to listen to (e.g., "Click", "SelectionChanged") |
| `Command` | `ICommand` | Command to execute when the event is raised |
| `CommandParameter` | `object` | Optional parameter to pass to the command |
| `PassEventArgsToCommand` | `bool` | If `true`, passes the event arguments instead of `CommandParameter` |
| `EventArgsConverter` | `IValueConverter` | Optional converter that turns the event arguments into the command parameter (see [Converting the event args](#converting-the-event-args)) |
| `EventArgsConverterParameter` | `object` | Optional parameter passed to `EventArgsConverter` |
| `HandledEventsToo` | `bool` | If `true`, the command also runs for an event another handler marked handled; the event must be a routed event (see [Handled events](#handled-events)) |
| `MarkAsHandled` | `bool` | If `true`, the event is marked handled after the command ran, so the handlers after it do not run |

`Command` is the content property on all three platforms, so the command can also be written as the element's content, for example `<atc:EventToCommandBehavior EventName="Click"><Binding Path="SaveCommand" /></atc:EventToCommandBehavior>`.

### Which events

Any public event of the element, whatever its handler type, on all three platforms: `EventHandler`, `EventHandler<T>` (also of a `T` that is not an `EventArgs`, or a struct), a platform handler such as WPF's `DependencyPropertyChangedEventHandler`, and a delegate such as `Action<T>`. The event arguments are the handler's second parameter, or its only parameter (the `T` of an `Action<T>`); an event whose handler has no parameter has none (`null`).

### The command parameter

The command gets, in this order:

1. what `EventArgsConverter` returns, when it is set;
2. the event arguments, when `PassEventArgsToCommand` is `true`;
3. `CommandParameter`.

The command runs only when `CanExecute` of that parameter is `true`.

## Handled events

A control often marks an input event handled itself: a `Button` handles the mouse or pointer press it turns into `Click`, a `TextBox` the keys it types. A handler added to the CLR event, as the behavior's is by default, then never runs. Two properties work with that:

- `HandledEventsToo="True"` adds the behavior's handler to the routed event with `handledEventsToo`, so the command also runs for an event another handler marked handled.
- `MarkAsHandled="True"` marks the event handled after the command ran, so the handlers after it, and the elements it would bubble to, do not get it. An event the command did not run for (no command, or `CanExecute` is `false`) is left as it is.

```xml
<!-- WPF: a Button handles the press it turns into Click: without HandledEventsToo the command never runs -->
<Button Content="Press me">
    <i:Interaction.Behaviors>
        <behaviors:EventToCommandBehavior
            Command="{Binding PressedCommand}"
            EventName="MouseLeftButtonDown"
            HandledEventsToo="True" />
    </i:Interaction.Behaviors>
</Button>
```

`HandledEventsToo` needs a routed event; another event throws `InvalidOperationException` when the behavior is attached:

| Platform | Routed events | `MarkAsHandled` sets |
|----------|---------------|----------------------|
| WPF | Every routed event of the element's type or a base type, registered there or added to it as an owner, such as `Click` (`ButtonBase`) and `MouseDown` (`UIElement`) | `RoutedEventArgs.Handled` |
| WinUI | The input events of `UIElement` that have a routed event identifier: `KeyDown`, `KeyUp`, `PreviewKeyDown`, `PreviewKeyUp`, `CharacterReceived`, the `Pointer...` events, `Tapped`, `DoubleTapped`, `RightTapped`, `Holding`, the `Manipulation...` events, `DragEnter`, `DragLeave`, `DragOver`, `Drop`, `GettingFocus`, `LosingFocus`, `NoFocusCandidateFound`, `BringIntoViewRequested` and `ContextRequested`. Not `Click`, `GotFocus` or `Loaded` | `Handled` of every WinUI event args type that has one, such as `KeyRoutedEventArgs` and `PointerRoutedEventArgs` (WinUI's `RoutedEventArgs` has none) |
| Avalonia | Every routed event registered for the element's type or a base type, such as `Click` (`Button`) and `PointerPressed` (`InputElement`). The handler listens on the routes of the CLR event, direct and bubble, so an event that tunnels and bubbles runs the command once | `RoutedEventArgs.Handled` |

On WinUI and Avalonia the press is `PointerPressed`, which a `Button` handles as well. On WPF, `PreviewMouseLeftButtonDown` is the tunnelling event of the press, which reaches the behavior before the `Button` handles the press, without `HandledEventsToo`.

## Platform-Specific Usage

### WPF

#### Setup

1. Install the required packages:

```powershell
dotnet add package Atc.XamlToolkit.Wpf
dotnet add package Microsoft.Xaml.Behaviors.Wpf
```

2. Add namespace declarations to your XAML:

```xml
<Window xmlns:i="http://schemas.microsoft.com/xaml/behaviors"
        xmlns:behaviors="clr-namespace:Atc.XamlToolkit.Behaviors;assembly=Atc.XamlToolkit.Wpf">
```

#### Example 1: Simple Button Click

```xml
<Button Content="Save" Width="100">
    <i:Interaction.Behaviors>
        <behaviors:EventToCommandBehavior 
            EventName="Click"
            Command="{Binding SaveCommand}" />
    </i:Interaction.Behaviors>
</Button>
```

```csharp
public partial class MainViewModel : ViewModelBase
{
    [RelayCommand]
    private void Save()
    {
        // Save logic here
    }
}
```

#### Example 2: ListBox SelectionChanged with Event Args

```xml
<ListBox ItemsSource="{Binding Items}">
    <i:Interaction.Behaviors>
        <behaviors:EventToCommandBehavior 
            EventName="SelectionChanged"
            Command="{Binding SelectionChangedCommand}"
            PassEventArgsToCommand="True" />
    </i:Interaction.Behaviors>
</ListBox>
```

```csharp
public partial class MainViewModel : ViewModelBase
{
    [RelayCommand]
    private void SelectionChanged(SelectionChangedEventArgs args)
    {
        if (args.AddedItems.Count > 0)
        {
            var selectedItem = args.AddedItems[0];
            // Handle selection
        }
    }
}
```

To keep the event args type out of the view model, convert it with `EventArgsConverter` (see [Converting the event args](#converting-the-event-args)).

#### Example 3: TextBox TextChanged with Custom Parameter

```xml
<TextBox Width="200">
    <i:Interaction.Behaviors>
        <behaviors:EventToCommandBehavior 
            EventName="TextChanged"
            Command="{Binding TextChangedCommand}"
            CommandParameter="UserInput" />
    </i:Interaction.Behaviors>
</TextBox>
```

```csharp
public partial class MainViewModel : ViewModelBase
{
    [RelayCommand]
    private void TextChanged(object parameter)
    {
        // parameter will be "UserInput"
        Debug.WriteLine($"Text changed from: {parameter}");
    }
}
```

#### Example 4: Multiple Behaviors on One Element

```xml
<Border Background="LightGray" Width="300" Height="100">
    <i:Interaction.Behaviors>
        <behaviors:EventToCommandBehavior 
            EventName="MouseEnter"
            Command="{Binding MouseEnterCommand}" />
        <behaviors:EventToCommandBehavior 
            EventName="MouseLeave"
            Command="{Binding MouseLeaveCommand}" />
    </i:Interaction.Behaviors>
    
    <TextBlock Text="Hover over me!" 
               HorizontalAlignment="Center" 
               VerticalAlignment="Center" />
</Border>
```

```csharp
public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    private Brush borderBackground = Brushes.LightGray;

    [RelayCommand]
    private void MouseEnter()
    {
        BorderBackground = Brushes.LightBlue;
    }

    [RelayCommand]
    private void MouseLeave()
    {
        BorderBackground = Brushes.LightGray;
    }
}
```

### WinUI

#### Setup

1. Install the required package:

```powershell
dotnet add package Atc.XamlToolkit.WinUI
# Microsoft.Xaml.Behaviors.WinUI.Managed is automatically included
```

2. Add namespace declarations to your XAML:

```xml
<Page xmlns:interactivity="using:Microsoft.Xaml.Interactivity"
      xmlns:behaviors="using:Atc.XamlToolkit.Behaviors">
```

#### Example 1: Button Click with x:Bind

```xml
<Button Content="Load Data">
    <interactivity:Interaction.Behaviors>
        <behaviors:EventToCommandBehavior 
            EventName="Click"
            Command="{x:Bind ViewModel.LoadDataCommand}" />
    </interactivity:Interaction.Behaviors>
</Button>
```

```csharp
public partial class MainViewModel : ViewModelBase
{
    // The command keeps the method's Async suffix unless it is named
    [RelayCommand("LoadData")]
    private async Task LoadDataAsync()
    {
        // Load data asynchronously
        await Task.Delay(1000);
    }
}
```

#### Example 2: ListView SelectionChanged

```xml
<ListView ItemsSource="{x:Bind ViewModel.Items}" SelectionMode="Single">
    <interactivity:Interaction.Behaviors>
        <behaviors:EventToCommandBehavior 
            EventName="SelectionChanged"
            Command="{x:Bind ViewModel.ItemSelectedCommand}"
            PassEventArgsToCommand="True" />
    </interactivity:Interaction.Behaviors>
</ListView>
```

```csharp
public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    private ObservableCollection<string> items = new();

    [RelayCommand]
    private void ItemSelected(SelectionChangedEventArgs args)
    {
        if (args.AddedItems.Count > 0)
        {
            var item = args.AddedItems[0];
            // Handle selection
        }
    }
}
```

To keep the event args type out of the view model, convert it with `EventArgsConverter` (see [Converting the event args](#converting-the-event-args)).

#### Example 3: PointerEntered and PointerExited

```xml
<Border Background="{x:Bind ViewModel.Background, Mode=OneWay}" 
        Width="300" Height="100">
    <interactivity:Interaction.Behaviors>
        <behaviors:EventToCommandBehavior 
            EventName="PointerEntered"
            Command="{x:Bind ViewModel.PointerEnteredCommand}" />
        <behaviors:EventToCommandBehavior 
            EventName="PointerExited"
            Command="{x:Bind ViewModel.PointerExitedCommand}" />
    </interactivity:Interaction.Behaviors>
    
    <TextBlock Text="Hover over me!" 
               HorizontalAlignment="Center" 
               VerticalAlignment="Center" />
</Border>
```

```csharp
public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    private SolidColorBrush background = new(Colors.LightGray);

    [RelayCommand]
    private void PointerEntered()
    {
        Background = new SolidColorBrush(Colors.LightBlue);
    }

    [RelayCommand]
    private void PointerExited()
    {
        Background = new SolidColorBrush(Colors.LightGray);
    }
}
```

### Avalonia

#### Setup

1. Install the required packages:

```powershell
dotnet add package Atc.XamlToolkit.Avalonia
# Xaml.Behaviors.Interactivity is automatically included
```

2. Add namespace declarations to your XAML:

```xml
<Window xmlns:ia="using:Avalonia.Xaml.Interactivity"
        xmlns:behaviors="using:Atc.XamlToolkit.Behaviors">
```

#### Example 1: Button Click

```xml
<Button Content="Execute Action">
    <ia:Interaction.Behaviors>
        <behaviors:EventToCommandBehavior 
            EventName="Click"
            Command="{Binding ExecuteActionCommand}" />
    </ia:Interaction.Behaviors>
</Button>
```

```csharp
public partial class MainViewModel : ViewModelBase
{
    [RelayCommand]
    private void ExecuteAction()
    {
        // Action logic
    }
}
```

#### Example 2: ListBox SelectionChanged

```xml
<ListBox ItemsSource="{Binding Items}" SelectionMode="Single">
    <ia:Interaction.Behaviors>
        <behaviors:EventToCommandBehavior 
            EventName="SelectionChanged"
            Command="{Binding SelectionChangedCommand}"
            PassEventArgsToCommand="True" />
    </ia:Interaction.Behaviors>
</ListBox>
```

```csharp
public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    private ObservableCollection<string> items = new();

    [RelayCommand]
    private void SelectionChanged(SelectionChangedEventArgs args)
    {
        if (args.AddedItems.Count > 0)
        {
            var item = args.AddedItems[0];
            // Handle selection
        }
    }
}
```

To keep the event args type out of the view model, convert it with `EventArgsConverter` (see [Converting the event args](#converting-the-event-args)).

#### Example 3: TextBox with Custom Parameter

```xml
<TextBox Watermark="Enter text...">
    <ia:Interaction.Behaviors>
        <behaviors:EventToCommandBehavior 
            EventName="TextChanged"
            Command="{Binding TextChangedCommand}"
            CommandParameter="UserInput" />
    </ia:Interaction.Behaviors>
</TextBox>
```

```csharp
public partial class MainViewModel : ViewModelBase
{
    [RelayCommand]
    private void TextChanged(object parameter)
    {
        Debug.WriteLine($"Text changed from: {parameter}");
    }
}
```

#### Example 4: PointerEntered and PointerExited

```xml
<Border Background="{Binding Background}" Width="300" Height="100">
    <ia:Interaction.Behaviors>
        <behaviors:EventToCommandBehavior 
            EventName="PointerEntered"
            Command="{Binding PointerEnteredCommand}" />
        <behaviors:EventToCommandBehavior 
            EventName="PointerExited"
            Command="{Binding PointerExitedCommand}" />
    </ia:Interaction.Behaviors>
    
    <TextBlock Text="Hover over me!" 
               HorizontalAlignment="Center" 
               VerticalAlignment="Center" />
</Border>
```

```csharp
public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    private IBrush background = Brushes.LightGray;

    [RelayCommand]
    private void PointerEntered()
    {
        Background = Brushes.LightBlue;
    }

    [RelayCommand]
    private void PointerExited()
    {
        Background = Brushes.LightGray;
    }
}
```

## Converting the event args

`PassEventArgsToCommand` hands the view model a platform type, such as `SelectionChangedEventArgs`, so the view model depends on one UI framework and is hard to test. `EventArgsConverter` turns the event args into a value of the view model's own kind instead. It is an ordinary value converter, called with the event args, `object` as the target type, `EventArgsConverterParameter` and `CultureInfo.CurrentCulture`; on WinUI the last argument is the language, `CultureInfo.CurrentCulture.Name`.

A converter that gives the item a selection added (WPF; on WinUI it implements `Microsoft.UI.Xaml.Data.IValueConverter`, whose last parameter is `string language`, and on Avalonia `Avalonia.Data.Converters.IValueConverter`, with the same members as WPF's):

```csharp
public sealed class SelectedItemConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is SelectionChangedEventArgs { AddedItems.Count: > 0 } args
            ? args.AddedItems[0]
            : null;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
```

```xml
<ListBox ItemsSource="{Binding Items}">
    <i:Interaction.Behaviors>
        <behaviors:EventToCommandBehavior
            Command="{Binding ItemSelectedCommand}"
            EventArgsConverter="{StaticResource SelectedItemConverter}"
            EventName="SelectionChanged" />
    </i:Interaction.Behaviors>
</ListBox>
```

```csharp
[RelayCommand]
private void ItemSelected(string? item)
{
    // A string, not SelectionChangedEventArgs: the view model knows nothing of the UI framework
}
```

`PassEventArgsToCommand` is not needed with a converter, which comes first. There is no property path into the event args: reading a property by its name is reflection that trimming cannot see, which a converter avoids.

## Common Use Cases

### 1. Form Validation on Lost Focus

```xml
<TextBox>
    <i:Interaction.Behaviors>
        <behaviors:EventToCommandBehavior 
            EventName="LostFocus"
            Command="{Binding ValidateFieldCommand}" />
    </i:Interaction.Behaviors>
</TextBox>
```

### 2. Drag and Drop

```xml
<ListBox AllowDrop="True">
    <i:Interaction.Behaviors>
        <behaviors:EventToCommandBehavior 
            EventName="Drop"
            Command="{Binding HandleDropCommand}"
            PassEventArgsToCommand="True" />
    </i:Interaction.Behaviors>
</ListBox>
```

### 3. Window Loaded Event

```xml
<Window>
    <i:Interaction.Behaviors>
        <behaviors:EventToCommandBehavior 
            EventName="Loaded"
            Command="{Binding InitializeCommand}" />
    </i:Interaction.Behaviors>
</Window>
```

### 4. Data Grid Cell Editing

```xml
<DataGrid>
    <i:Interaction.Behaviors>
        <behaviors:EventToCommandBehavior 
            EventName="CellEditEnding"
            Command="{Binding CellEditedCommand}"
            PassEventArgsToCommand="True" />
    </i:Interaction.Behaviors>
</DataGrid>
```

## Tips and Best Practices

### ✅ Do's

- **Use for any event** - Works with any routed event or standard .NET event
- **Combine with source generators** - Use `[RelayCommand]` for clean command generation
- **Convert event args for the view model** - Set `EventArgsConverter` so the command gets a value of its own instead of a platform event args type; `PassEventArgsToCommand="True"` passes the event args as they are
- **Multiple behaviors** - Attach multiple behaviors to handle different events
- **Handled events** - Set `HandledEventsToo="True"` for an event a control handles itself, such as the press of a `Button`, and `MarkAsHandled="True"` to stop the event once the command ran

### ❌ Don'ts

- **Don't use for complex logic** - Keep command methods focused and simple
- **Don't forget async commands** - Put `[RelayCommand]` on a method that returns `Task` for async operations
- **Don't ignore CanExecute** - Implement CanExecute logic when appropriate

## Comparison with Code-Behind

| Aspect | Code-Behind | EventToCommandBehavior |
|--------|-------------|----------------------|
| Testability | ❌ Hard to test | ✅ Easy to test ViewModels |
| MVVM Compliance | ❌ Violates pattern | ✅ Pure MVVM |
| Reusability | ❌ Tied to View | ✅ Reusable commands |
| Maintainability | ❌ Scattered logic | ✅ Centralized in ViewModel |
| Design-time support | ✅ Good | ✅ Good with proper bindings |

## Troubleshooting

### Event Name Not Found

**Problem:** Runtime exception "Event 'X' not found"

**Solution:** Check the exact event name on the control. Event names are case-sensitive.

```xml
<!-- ❌ Wrong -->
<behaviors:EventToCommandBehavior EventName="click" />

<!-- ✅ Correct -->
<behaviors:EventToCommandBehavior EventName="Click" />
```

### Command Not Executing

**Problem:** Command doesn't execute when event fires

**Solution:** 
1. Verify command is not null in ViewModel
2. Check CanExecute returns true, and that the command raises `CanExecuteChanged` when a value it reads changes: WinUI and Avalonia do not re-read `CanExecute` by themselves (see [When `CanExecute` is re-read](../Command/Readme.md#when-canexecute-is-re-read))
3. Ensure binding path is correct
4. The control may mark the event handled before the behavior gets it, as a `Button` does with the press it turns into `Click`: set `HandledEventsToo="True"` (see [Handled events](#handled-events))

```csharp
[ObservableProperty]
[NotifyCanExecuteChangedFor(nameof(SaveCommand))]
private string? userName;

[RelayCommand(CanExecute = nameof(CanSave))]
private void Save()
{
    // Save logic
}

private bool CanSave() => !string.IsNullOrEmpty(UserName);
```

### Event Args Type Mismatch

**Problem:** InvalidCastException when using PassEventArgsToCommand

**Solution:** Ensure command parameter type matches event args type, or turn the event args into the type the command takes with `EventArgsConverter` (see [Converting the event args](#converting-the-event-args))

```csharp
// ❌ Wrong - parameter type doesn't match
[RelayCommand]
private void SelectionChanged(EventArgs args) { }

// ✅ Correct - parameter type matches
[RelayCommand]
private void SelectionChanged(SelectionChangedEventArgs args) { }
```

## See Also

- [Behaviors Overview](Readme.md)
- [MVVM Framework](../Mvvm/Readme.md)
- [Commands](../Command/Readme.md)
- [Source Generators](../SourceGenerators/ViewModel.md)
