# 🚀 Getting Started with Atc.XamlToolkit

This guide will help you get started with Atc.XamlToolkit for building MVVM applications in WPF, WinUI, or Avalonia.

## Requirements

- The .NET SDK 10.0.400 or later, or Visual Studio 2026 18.9 or later. The source generators run in the C# compiler, and they need the compiler of that SDK or later.
- With an older SDK or Visual Studio, the generators do not run. The build reports warning **CS9057**: "The analyzer assembly '...Atc.XamlToolkit.SourceGenerators.dll' references version '5.9.0.0' of the compiler, which is newer than the currently running version '...'". It is easy to miss, because errors for every generated member follow it, such as CS0103 "The name 'SaveCommand' does not exist in the current context". The package also reports warning **AtcXamlToolkitCfg0001**, which names the compiler version in use and the one needed.
- `dotnet --version` shows the SDK in use. A `global.json` in the repository can pin an older one; raise its `version` or its `rollForward`.

## Installation

### For WPF Projects

```powershell
dotnet add package Atc.XamlToolkit.Wpf
```

### For WinUI Projects

```powershell
dotnet add package Atc.XamlToolkit.WinUI
```

### For Avalonia Projects

```powershell
dotnet add package Atc.XamlToolkit.Avalonia
```

## Your First ViewModel

### Step 1: Create a ViewModel

Create a new class that inherits from `ViewModelBase`:

```csharp
using Atc.XamlToolkit.Mvvm;

namespace MyApp.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    private string userName = "Guest";

    [ObservableProperty]
    private string greeting = string.Empty;

    [ObservableProperty]
    private bool isLoading;

    [RelayCommand]
    private void SayHello()
    {
        Greeting = $"Hello, {UserName}!";
    }

    [RelayCommand]
    private async Task LoadDataAsync()
    {
        IsLoading = true;

        try
        {
            await Task.Delay(2000); // Simulate loading
            UserName = "John Doe";
        }
        finally
        {
            IsLoading = false;
        }
    }
}
```

Each `[ObservableProperty]` field gives a property: `userName` gives `UserName`. You can also declare the property yourself, as a C# 14 partial property, and the generator writes its implementation; both forms can be mixed in a class (see [Partial properties](SourceGenerators/ViewModel.md#-partial-properties)). In place of the `isLoading` field:

```csharp
[ObservableProperty]
public partial bool IsLoading { get; private set; }
```

### Step 2: Create the View

**For WPF:**

```xml
<Window x:Class="MyApp.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:atcToolkitValueConverters="clr-namespace:Atc.XamlToolkit.ValueConverters;assembly=Atc.XamlToolkit.Wpf"
        xmlns:viewModels="clr-namespace:MyApp.ViewModels"
        Title="My App" Height="300" Width="400">

    <Window.DataContext>
        <viewModels:MainViewModel />
    </Window.DataContext>

    <StackPanel Margin="20">
        <TextBlock Text="User Name:" />
        <TextBox Text="{Binding UserName, UpdateSourceTrigger=PropertyChanged}"
                 Margin="0,5,0,10" />

        <Button Content="Say Hello"
                Command="{Binding SayHelloCommand}"
                Margin="0,0,0,10" />

        <TextBlock Text="{Binding Greeting}"
                   Margin="0,0,0,10" />

        <Button Content="Load Data"
                Command="{Binding LoadDataAsyncCommand}"
                Margin="0,0,0,10" />

        <ProgressBar IsIndeterminate="True"
                     Height="20"
                     Visibility="{Binding IsLoading,
                                         Converter={x:Static atcToolkitValueConverters:BoolToVisibilityVisibleValueConverter.Instance}}" />
    </StackPanel>
</Window>
```

**For WinUI:**

A WinUI 3 `Window` has no `DataContext` and no `Resources`. Expose the view model as a property of the window and bind to it with `{x:Bind}`:

```xml
<Window x:Class="MyApp.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="My App">

    <StackPanel Margin="20">
        <TextBlock Text="User Name:" />
        <TextBox Text="{x:Bind ViewModel.UserName, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}"
                 Margin="0,5,0,10" />

        <Button Content="Say Hello"
                Command="{x:Bind ViewModel.SayHelloCommand}"
                Margin="0,0,0,10" />

        <TextBlock Text="{x:Bind ViewModel.Greeting, Mode=OneWay}"
                   Margin="0,0,0,10" />

        <Button Content="Load Data"
                Command="{x:Bind ViewModel.LoadDataAsyncCommand}"
                Margin="0,0,0,10" />

        <ProgressBar IsIndeterminate="True"
                     Height="20"
                     Visibility="{x:Bind ViewModel.IsLoading, Mode=OneWay}" />
    </StackPanel>
</Window>
```

`{x:Bind}` turns a `bool` into a `Visibility` by itself. A converter in `{x:Bind}` (`Converter={StaticResource ...}`) does not compile directly in a `Window`; use converters in a `Page` or a `UserControl` (see [Using Value Converters](#using-value-converters)).

```csharp
using Microsoft.UI.Xaml;
using MyApp.ViewModels;

namespace MyApp;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    public MainViewModel ViewModel { get; } = new();
}
```

**For Avalonia:**

```xml
<Window xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:vm="using:MyApp.ViewModels"
        x:Class="MyApp.MainWindow"
        x:DataType="vm:MainViewModel"
        Title="My App"
        Width="400" Height="300">

    <Window.DataContext>
        <vm:MainViewModel />
    </Window.DataContext>

    <StackPanel Margin="20">
        <TextBlock Text="User Name:" />
        <TextBox Text="{Binding UserName}"
                 Margin="0,5,0,10" />

        <Button Content="Say Hello"
                Command="{Binding SayHelloCommand}"
                Margin="0,0,0,10" />

        <TextBlock Text="{Binding Greeting}"
                   Margin="0,0,0,10" />

        <Button Content="Load Data"
                Command="{Binding LoadDataAsyncCommand}"
                Margin="0,0,0,10" />

        <ProgressBar IsIndeterminate="True"
                     Height="20"
                     IsVisible="{Binding IsLoading}" />
    </StackPanel>
</Window>
```

`<Design.DataContext>` sets the view model for the designer only. Set the runtime `DataContext` as above, or in code.

### What Just Happened?

The source generators automatically created:

1. **UserName Property** - Full property with INotifyPropertyChanged
2. **Greeting Property** - Full property with INotifyPropertyChanged
3. **IsLoading Property** - Full property with INotifyPropertyChanged
4. **SayHelloCommand** - RelayCommand that calls SayHello()
5. **LoadDataAsyncCommand** - RelayCommandAsync that calls LoadDataAsync(). The command name keeps `Async`: it is the method name plus `Command`.

No boilerplate code required! 🎉

## Working with Commands

### Basic Commands

```csharp
public partial class MyViewModel : ViewModelBase
{
    [RelayCommand]
    private void Save()
    {
        // Synchronous save logic
    }
}
```

### Commands with Parameters

```csharp
public partial class MyViewModel : ViewModelBase
{
    [RelayCommand]
    private void DeleteItem(int itemId)
    {
        // Delete logic
    }
}
```

XAML:

```xml
<Button Content="Delete"
        Command="{Binding DeleteItemCommand}"
        CommandParameter="123" />
```

### Async Commands

```csharp
public partial class MyViewModel : ViewModelBase
{
    [RelayCommand]
    private async Task SaveAsync()
    {
        await repository.SaveAsync();
    }
}
```

The generated command keeps `Async` in its name: `SaveAsync()` gives `SaveAsyncCommand`.

```xml
<Button Content="Save"
        Command="{Binding SaveAsyncCommand}" />
```

### Commands with CanExecute

```csharp
public partial class MyViewModel : ViewModelBase
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string userName = string.Empty;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save()
    {
        // Save logic
    }

    private bool CanSave()
    {
        return !string.IsNullOrWhiteSpace(UserName);
    }
}
```

`[NotifyCanExecuteChangedFor]` calls `SaveCommand.RaiseCanExecuteChanged()` each time `UserName` changes, so the button follows the text on WPF, WinUI and Avalonia. `DependentCommandNames` on `[ObservableProperty]` does the same (see [Notify Commands](#notify-commands)).

Without it, the command is not re-read when `UserName` changes:

- **WPF**: the commands listen to `CommandManager.RequerySuggested`, which WPF raises on keyboard and mouse input and focus changes. A value set from code, for example after an `await`, may leave the button in the wrong state until the next input.
- **WinUI and Avalonia**: `CanExecute` is read again only when the command raises `CanExecuteChanged`, that is through `DependentCommandNames`, `[NotifyCanExecuteChangedFor]` or a call to `RaiseCanExecuteChanged()`.

To refresh a command by hand, call `SaveCommand.RaiseCanExecuteChanged()`.

## Property Dependencies

### Notify Other Properties

```csharp
public partial class PersonViewModel : ViewModelBase
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FullName))]
    private string firstName;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FullName))]
    private string lastName;

    public string FullName => $"{FirstName} {LastName}";
}
```

### Notify Commands

```csharp
public partial class PersonViewModel : ViewModelBase
{
    [ObservableProperty(DependentCommandNames = [nameof(SaveCommand)])]
    private bool hasChanges;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save()
    {
        // Save logic
    }

    private bool CanSave() => HasChanges;
}
```

## Using the Messenger

### Sending Messages

```csharp
public class OrderViewModel : ViewModelBase
{
    private void CompleteOrder()
    {
        // Complete the order...

        // Notify other ViewModels
        Messenger.Default.Send(
            new GenericMessage<Order>(currentOrder));
    }
}
```

### Receiving Messages

```csharp
public class InventoryViewModel : ViewModelBase
{
    public InventoryViewModel()
    {
        // Register for messages
        Messenger.Default.Register<GenericMessage<Order>>(
            this,
            OnOrderCompleted);
    }

    private void OnOrderCompleted(GenericMessage<Order> message)
    {
        var order = message.Content;
        // Update inventory
    }

    public override void Cleanup()
    {
        Messenger.Default.UnRegister(this);
        base.Cleanup();
    }
}
```

`ViewModelBase.Cleanup()` already calls `MessengerInstance.UnRegister(this)`. `MessengerInstance` is `Messenger.Default`, read when the view model first uses it, unless you pass another messenger to the constructor. Call `Cleanup()` when the view model is no longer used.

## Using Value Converters

### In WPF

```xml
xmlns:converters="clr-namespace:Atc.XamlToolkit.ValueConverters;assembly=Atc.XamlToolkit.Wpf"

<TextBlock Text="Data loaded!"
           Visibility="{Binding IsDataLoaded,
                               Converter={x:Static converters:BoolToVisibilityVisibleValueConverter.Instance}}" />
```

### In WinUI

WinUI XAML has no `x:Static`. Declare the converter as a resource:

```xml
xmlns:converters="using:Atc.XamlToolkit.ValueConverters"

<Page.Resources>
    <converters:BoolToVisibilityVisibleValueConverter x:Key="BoolToVisibilityVisibleValueConverter" />
</Page.Resources>

<TextBlock Text="Data loaded!"
           Visibility="{x:Bind ViewModel.IsDataLoaded, Mode=OneWay,
                               Converter={StaticResource BoolToVisibilityVisibleValueConverter}}" />
```

### In Avalonia

Avalonia controls have a `bool` `IsVisible` property instead of `Visibility`, so on Avalonia the `...ToVisibility...` converters return `bool`:

```xml
xmlns:converters="clr-namespace:Atc.XamlToolkit.ValueConverters;assembly=Atc.XamlToolkit.Avalonia"

<TextBlock Text="Data loaded!"
           IsVisible="{Binding IsDataLoaded,
                              Converter={x:Static converters:BoolToVisibilityVisibleValueConverter.Instance}}" />
```

## Platform-Specific Features

### Dependency Properties (WPF & WinUI 3)

```csharp
[DependencyProperty<string>("Title", DefaultValue = "Untitled")]
[DependencyProperty<bool>("IsExpanded", DefaultValue = true)]
public partial class CustomControl : UserControl
{
    public CustomControl()
    {
        InitializeComponent();
    }
}
```

The generic attributes go on the class. You can also put `[DependencyProperty]` on a private field, such as `private string title;`.

**Note:** WinUI 3 uses simpler `PropertyMetadata` and doesn't support advanced WPF features like `CoerceValueCallback` or `ValidateValueCallback`.

### Styled Properties (Avalonia)

For Avalonia, use the `[StyledProperty]` attribute for instance properties:

```csharp
public partial class ColorPickerControl : UserControl
{
    public ColorPickerControl()
    {
        InitializeComponent();
    }

    [StyledProperty(DefaultValue = "Colors.Blue", PropertyChangedCallback = nameof(OnColorChanged))]
    private Color selectedColor;

    private static void OnColorChanged(AvaloniaObject d, AvaloniaPropertyChangedEventArgs e)
    {
        // Handle property change
    }
}
```

For state the control owns and changes itself, such as a selected index, use `[DirectProperty]`: the value is kept in the field, and the generated setter raises the change with `SetAndRaise`. Styles and animations do not set a direct property. See [DirectProperty.md](SourceGenerators/DirectProperty.md).

```csharp
public partial class Picker : Control
{
    [DirectProperty(UnsetValue = -1)]
    private int selectedIndex = -1;

    [DirectProperty(IsReadOnly = true)]
    public partial bool IsOpen { get; private set; }
}
```

### Attached Properties (WPF, WinUI 3 & Avalonia)

```csharp
[AttachedProperty<bool>("IsEnabled")]
public static partial class MyBehavior
{
}
```

XAML:

```xml
<Grid local:MyBehavior.IsEnabled="True">
    <!-- Content -->
</Grid>
```

**Note:** For Avalonia attached properties, the owner class must be non-static and inherit from `AvaloniaObject`.

### Routed Events (WPF Only)

```csharp
public partial class CustomButton : Button
{
    [RoutedEvent(RoutingStrategy.Bubble)]
    private static readonly RoutedEvent itemClicked;
}
```

## Design-Time Support

### Show Sample Data in Designer

```csharp
public partial class ProductListViewModel : ViewModelBase
{
    public ProductListViewModel()
    {
        if (DesignModeHelper.IsInDesignMode)
        {
            // Sample data for designer
            Products = new ObservableCollection<Product>
            {
                new Product { Name = "Sample Product 1", Price = 19.99m },
                new Product { Name = "Sample Product 2", Price = 29.99m }
            };
        }
        else
        {
            // Load real data
            LoadProducts();
        }
    }
}
```

## Best Practices

### 1. Use Partial Classes

Always mark ViewModels as `partial` when using source generators:

```csharp
public partial class MyViewModel : ViewModelBase
{
    // Source generators need partial classes
}
```

### 2. Follow Naming Conventions

- Private fields should be camelCase: `userName`
- Generated properties will be PascalCase: `UserName`
- Commands get "Command" suffix: `Save()` gives `SaveCommand`, and `SaveAsync()` gives `SaveAsyncCommand` (the `Async` stays)

### 3. Always Unregister Messages

```csharp
public override void Cleanup()
{
    Messenger.Default.UnRegister(this);
    base.Cleanup();
}
```

### 4. Use CanExecute for Commands

```csharp
[RelayCommand(CanExecute = nameof(CanSave))]
private void Save() { }

private bool CanSave() => /* condition */;
```

Add `[NotifyCanExecuteChangedFor(nameof(SaveCommand))]` or `DependentCommandNames` to the fields that `CanSave` reads, so the command is re-read when they change.

### 5. Notify Dependencies

```csharp
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(FullName))]
private string firstName;
```

## Common Patterns

### Loading Data Pattern

```csharp
public partial class DataViewModel : ViewModelBase
{
    private readonly IItemService itemService;

    public DataViewModel(IItemService itemService)
    {
        this.itemService = itemService;
    }

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private ObservableCollection<Item> items = new();

    [RelayCommand]
    private async Task LoadDataAsync()
    {
        IsLoading = true;

        try
        {
            var data = await itemService.GetAllAsync();
            Items.Clear();
            foreach (var item in data)
            {
                Items.Add(item);
            }
        }
        finally
        {
            IsLoading = false;
        }
    }
}
```

### Form Validation Pattern

```csharp
public partial class FormViewModel : ViewModelBase
{
    [ObservableProperty(DependentCommandNames = [nameof(SubmitAsyncCommand)])]
    private string email;

    [ObservableProperty(DependentCommandNames = [nameof(SubmitAsyncCommand)])]
    private string password;

    [RelayCommand(CanExecute = nameof(CanSubmit))]
    private async Task SubmitAsync()
    {
        await _authService.LoginAsync(Email, Password);
    }

    private bool CanSubmit()
    {
        return !string.IsNullOrWhiteSpace(Email)
            && !string.IsNullOrWhiteSpace(Password)
            && Password.Length >= 8;
    }
}
```

### Master-Detail Pattern

```csharp
public partial class MasterDetailViewModel : ViewModelBase
{
    [ObservableProperty]
    private ObservableCollection<Customer> customers = new();

    [ObservableProperty(DependentPropertyNames = [nameof(HasSelectedCustomer)], DependentCommandNames = [nameof(EditCommand), nameof(DeleteCommand)])]
    private Customer? selectedCustomer;

    public bool HasSelectedCustomer => SelectedCustomer != null;

    [RelayCommand(CanExecute = nameof(HasSelectedCustomer))]
    private void Edit()
    {
        // Edit selected customer
    }

    [RelayCommand(CanExecute = nameof(HasSelectedCustomer))]
    private void Delete()
    {
        if (SelectedCustomer != null)
        {
            Customers.Remove(SelectedCustomer);
        }
    }
}
```

## Next Steps

Now that you've got the basics, explore these topics:

1. **[MVVM Framework](Mvvm/Readme.md)** - Deep dive into MVVM components
2. **[Messaging System](Messaging/Readme.md)** - Advanced messaging patterns
3. **[Source Generators](SourceGenerators/ViewModel.md)** - All generator options
4. **[Value Converters](ValueConverters/Readme.md)** - Complete converter reference
5. **[Performance](Performance/Readme.md)** - Optimization techniques
6. **[Utilities](Utilities/Readme.md)** - Helper classes and utilities

## Sample Projects

Check out the sample projects in the repository:

- **Atc.XamlToolkit.WpfSample** - WPF sample application
- **Atc.XamlToolkit.WinUISample** - WinUI 3 sample application
- **Atc.XamlToolkit.AvaloniaSample** - Avalonia sample application

These samples demonstrate real-world usage of all features.

## Need Help?

- 📖 [Documentation](../README.md)
- 🐛 [Report Issues](https://github.com/atc-net/atc-xaml-toolkit/issues)
- 💬 [Discussions](https://github.com/atc-net/atc-xaml-toolkit/discussions)
- 🌟 [ATC-NET Organization](https://atc-net.github.io/)

Happy coding! 🚀
