# 🔧 Utilities and Helper Classes

The Atc.XamlToolkit provides several utility classes and helpers to streamline common XAML development tasks.

## DesignModeHelper

### Overview

The `DesignModeHelper` class helps you detect whether your application is running in design-time mode (Visual Studio Designer, Blend, etc.) or runtime mode.

### Why Use It?

When building custom controls or ViewModels, you often need different behavior in the designer versus runtime:

- **Design-time**: Show sample data, skip service initialization, avoid exceptions
- **Runtime**: Use real data, initialize services, normal operation

### API

```csharp
namespace Atc.XamlToolkit.Helpers;

public static class DesignModeHelper
{
    /// <summary>
    /// Gets a value indicating whether the code is running in design mode.
    /// </summary>
    public static bool IsInDesignMode { get; }
}
```

Each platform package has its own `DesignModeHelper` with the same API:

| Package | `IsInDesignMode` reads |
|---------|------------------------|
| `Atc.XamlToolkit.Wpf` | `DesignerProperties.GetIsInDesignMode(new DependencyObject())` |
| `Atc.XamlToolkit.WinUI` | `Windows.ApplicationModel.DesignMode.DesignModeEnabled` |
| `Atc.XamlToolkit.Avalonia` | `Design.IsDesignMode` |

### Usage Examples

#### Example 1: Skip Service Initialization in Designer

```csharp
public class MyViewModel : ViewModelBase
{
    public MyViewModel()
    {
        if (DesignModeHelper.IsInDesignMode)
        {
            // Use sample data for designer
            Users = new ObservableCollection<User>
            {
                new User { Name = "Sample User 1", Age = 25 },
                new User { Name = "Sample User 2", Age = 30 }
            };
        }
        else
        {
            // Load real data at runtime
            LoadUsersFromDatabase();
        }
    }
}
```

#### Example 2: Avoid Exceptions in Designer

```csharp
public class DataService
{
    public DataService()
    {
        if (DesignModeHelper.IsInDesignMode)
        {
            // Don't initialize database connection in designer
            return;
        }

        // Runtime initialization
        InitializeDatabaseConnection();
    }
}
```

#### Example 3: Custom Control with Design-Time Support

```csharp
public class ChartControl : UserControl
{
    public ChartControl()
    {
        InitializeComponent();

        if (DesignModeHelper.IsInDesignMode)
        {
            // Show sample chart in designer
            DisplaySampleData();
        }
    }

    private void DisplaySampleData()
    {
        DataPoints = new[]
        {
            new DataPoint { X = 0, Y = 10 },
            new DataPoint { X = 1, Y = 20 },
            new DataPoint { X = 2, Y = 15 }
        };
    }
}
```

#### Example 4: Conditional Resource Loading

```csharp
public class ResourceManager
{
    public ResourceManager()
    {
        if (DesignModeHelper.IsInDesignMode)
        {
            // Use embedded resources for designer
            LoadEmbeddedResources();
        }
        else
        {
            // Load from file system or remote at runtime
            LoadExternalResources();
        }
    }
}
```

### Platform Support

Available in all three platform packages:

- ✅ **Atc.XamlToolkit.Wpf**
- ✅ **Atc.XamlToolkit.WinUI**
- ✅ **Atc.XamlToolkit.Avalonia**

### Best Practices

1. **Use for initialization logic** - Skip expensive operations in designer
2. **Provide sample data** - Make controls look good in designer
3. **Avoid exceptions** - Prevent designer crashes due to missing resources
4. **Keep it simple** - Don't over-complicate design-time logic

---

## Base Converter Classes

### Overview

Creating custom value converters is common in XAML applications. The `Atc.XamlToolkit` package has two typed base classes in the `Atc.XamlToolkit.Data.Converters` namespace:

- `ValueConverterBase<TInput, TOutput>` for a single value
- `MultiValueConverterBase<TInput, TOutput>` for several values

You write `Convert` and `ConvertBack` with your own types. The base class checks the incoming `object` values and casts them for you.

The base classes implement the toolkit's own `IValueConverter` and `IMultiValueConverter` interfaces (namespace `Atc.XamlToolkit.Data.Converters`), not the platform's. A converter you use in XAML must also implement the platform's interface and pass each call on to the base class, as the built-in converters do. The samples below show how, for each platform.

### ValueConverterBase

#### API

```csharp
namespace Atc.XamlToolkit.Data.Converters;

public abstract class ValueConverterBase<TInput, TOutput> : IValueConverter
{
    public abstract TOutput Convert(
        TInput value,
        object? parameter,
        CultureInfo culture);

    public abstract TInput ConvertBack(
        TOutput value,
        object? parameter,
        CultureInfo culture);
}
```

- Both methods are abstract. A one-way converter throws `NotSupportedException` from `ConvertBack`.
- `targetType` is not passed on.
- A `null` value is passed on as `default` when the type can hold `null` (a reference type or a `Nullable<T>`).
- Through `IValueConverter`, a value of another type, or a `null` the type cannot hold, throws `UnexpectedTypeException`.
- The protected `TryConvert(value, parameter, culture, out result)` and `TryConvertBack(...)` return `false` for such a value instead. The built-in converters use them to return the platform's unset value, so the binding shows its `FallbackValue`: `TryConvert(value, parameter, culture, out var result) ? result : DependencyProperty.UnsetValue`. On Avalonia, return `BindingOperations.DoNothing` from `ConvertBack`, which leaves the source as it is.

#### Usage Example (WPF)

```csharp
using System.Globalization;
using Atc.XamlToolkit.Data.Converters;

namespace MyApp.Converters;

public sealed class CelsiusToFahrenheitValueConverter :
    ValueConverterBase<double, string>,
    System.Windows.Data.IValueConverter
{
    public static readonly CelsiusToFahrenheitValueConverter Instance = new();

    public override string Convert(
        double value,
        object? parameter,
        CultureInfo culture)
        => string.Format(culture, "{0:0.0} °F", (value * 9.0 / 5.0) + 32.0);

    public override double ConvertBack(
        string value,
        object? parameter,
        CultureInfo culture)
        => throw new NotSupportedException("This is a OneWay converter.");

    // Pass the WPF calls on to the typed methods above.
    object? System.Windows.Data.IValueConverter.Convert(
        object? value,
        Type targetType,
        object? parameter,
        CultureInfo culture)
        => ((IValueConverter)this).Convert(value, targetType, parameter, culture);

    object? System.Windows.Data.IValueConverter.ConvertBack(
        object? value,
        Type targetType,
        object? parameter,
        CultureInfo culture)
        => ((IValueConverter)this).ConvertBack(value, targetType, parameter, culture);
}
```

#### Usage Example (WinUI)

WinUI's `IValueConverter` takes a `string language` instead of a `CultureInfo`. The built-in converters pass `CultureInfo.CurrentCulture` on:

```csharp
using System.Globalization;
using Atc.XamlToolkit.Data.Converters;

namespace MyApp.Converters;

public sealed class CelsiusToFahrenheitValueConverter :
    ValueConverterBase<double, string>,
    Microsoft.UI.Xaml.Data.IValueConverter
{
    public static readonly CelsiusToFahrenheitValueConverter Instance = new();

    public override string Convert(
        double value,
        object? parameter,
        CultureInfo culture)
        => string.Format(culture, "{0:0.0} °F", (value * 9.0 / 5.0) + 32.0);

    public override double ConvertBack(
        string value,
        object? parameter,
        CultureInfo culture)
        => throw new NotSupportedException("This is a OneWay converter.");

    // Pass the WinUI calls on to the typed methods above.
    object? Microsoft.UI.Xaml.Data.IValueConverter.Convert(
        object? value,
        Type targetType,
        object? parameter,
        string language)
        => ((IValueConverter)this).Convert(value, targetType, parameter, CultureInfo.CurrentCulture);

    object? Microsoft.UI.Xaml.Data.IValueConverter.ConvertBack(
        object? value,
        Type targetType,
        object? parameter,
        string language)
        => ((IValueConverter)this).ConvertBack(value, targetType, parameter, CultureInfo.CurrentCulture);
}
```

#### Usage Example (Avalonia)

```csharp
using System.Globalization;
using Atc.XamlToolkit.Data.Converters;

namespace MyApp.Converters;

public sealed class CelsiusToFahrenheitValueConverter :
    ValueConverterBase<double, string>,
    Avalonia.Data.Converters.IValueConverter
{
    public static readonly CelsiusToFahrenheitValueConverter Instance = new();

    public override string Convert(
        double value,
        object? parameter,
        CultureInfo culture)
        => string.Format(culture, "{0:0.0} °F", (value * 9.0 / 5.0) + 32.0);

    public override double ConvertBack(
        string value,
        object? parameter,
        CultureInfo culture)
        => throw new NotSupportedException("This is a OneWay converter.");

    // Pass the Avalonia calls on to the typed methods above.
    object? Avalonia.Data.Converters.IValueConverter.Convert(
        object? value,
        Type targetType,
        object? parameter,
        CultureInfo culture)
        => ((IValueConverter)this).Convert(value, targetType, parameter, culture);

    object? Avalonia.Data.Converters.IValueConverter.ConvertBack(
        object? value,
        Type targetType,
        object? parameter,
        CultureInfo culture)
        => ((IValueConverter)this).ConvertBack(value, targetType, parameter, culture);
}
```

### MultiValueConverterBase

#### API

```csharp
namespace Atc.XamlToolkit.Data.Converters;

public abstract class MultiValueConverterBase<TInput, TOutput> : IMultiValueConverter
{
    public abstract TOutput Convert(
        TInput[] values,
        object? parameter,
        CultureInfo culture);

    public abstract object?[]? ConvertBack(
        TOutput value,
        object? parameter,
        CultureInfo culture);
}
```

Each value must be a `TInput`; a `null` is passed on when `TInput` can hold `null`. Any other value throws `UnexpectedTypeException`.

WPF and Avalonia have multi-value bindings. WinUI has no `MultiBinding` and no `IMultiValueConverter`, so on WinUI a multi-value converter can only be called from code. For `x:Bind`, `MultiBoolToBoolValueConverter` and `MultiBoolToVisibilityVisibleValueConverter` also have static `And` and `Or` functions (see [ValueConverters](../ValueConverters/Readme.md)); a converter of your own can offer the same.

#### Usage Example (WPF)

WPF passes `DependencyProperty.UnsetValue` for a child binding that has no value yet. Return `UnsetValue` in that case, as the built-in converters do; the base class would throw on it.

```csharp
using System.Globalization;
using System.Windows;
using Atc.XamlToolkit.Data.Converters;

namespace MyApp.Converters;

public sealed class FullNameMultiValueConverter :
    MultiValueConverterBase<string?, string>,
    System.Windows.Data.IMultiValueConverter
{
    public static readonly FullNameMultiValueConverter Instance = new();

    public override string Convert(
        string?[] values,
        object? parameter,
        CultureInfo culture)
        => string.Join(' ', values.Where(x => !string.IsNullOrEmpty(x)));

    public override object?[]? ConvertBack(
        string value,
        object? parameter,
        CultureInfo culture)
        => throw new NotSupportedException("This is a OneWay converter.");

    object? System.Windows.Data.IMultiValueConverter.Convert(
        object?[] values,
        Type targetType,
        object? parameter,
        CultureInfo culture)
    {
        if (Array.Exists(values, x => x == DependencyProperty.UnsetValue))
        {
            return DependencyProperty.UnsetValue;
        }

        return ((IMultiValueConverter)this).Convert(values, targetType, parameter, culture);
    }

    object?[] System.Windows.Data.IMultiValueConverter.ConvertBack(
        object? value,
        Type[] targetTypes,
        object? parameter,
        CultureInfo culture)
        => throw new NotSupportedException("This is a OneWay converter.");
}
```

#### Usage Example (Avalonia)

Avalonia's `IMultiValueConverter` has only `Convert`, and it gets the values as an `IList<object?>`:

```csharp
using System.Globalization;
using Atc.XamlToolkit.Data.Converters;
using Avalonia;

namespace MyApp.Converters;

public sealed class FullNameMultiValueConverter :
    MultiValueConverterBase<string?, string>,
    Avalonia.Data.Converters.IMultiValueConverter
{
    public static readonly FullNameMultiValueConverter Instance = new();

    public override string Convert(
        string?[] values,
        object? parameter,
        CultureInfo culture)
        => string.Join(' ', values.Where(x => !string.IsNullOrEmpty(x)));

    public override object?[]? ConvertBack(
        string value,
        object? parameter,
        CultureInfo culture)
        => throw new NotSupportedException("This is a OneWay converter.");

    object? Avalonia.Data.Converters.IMultiValueConverter.Convert(
        IList<object?> values,
        Type targetType,
        object? parameter,
        CultureInfo culture)
    {
        if (values.Contains(AvaloniaProperty.UnsetValue))
        {
            return AvaloniaProperty.UnsetValue;
        }

        return ((IMultiValueConverter)this).Convert(values.ToArray(), targetType, parameter, culture);
    }
}
```

### XAML Usage

WPF and Avalonia (with `xmlns:converters="clr-namespace:MyApp.Converters"`):

```xml
<!-- Single value converter -->
<TextBlock Text="{Binding Temperature,
    Converter={x:Static converters:CelsiusToFahrenheitValueConverter.Instance}}" />

<!-- Multi-value converter -->
<TextBlock>
    <TextBlock.Text>
        <MultiBinding Converter="{x:Static converters:FullNameMultiValueConverter.Instance}">
            <Binding Path="FirstName" />
            <Binding Path="LastName" />
        </MultiBinding>
    </TextBlock.Text>
</TextBlock>
```

WinUI has no `x:Static`. Declare the converter as a resource (with `xmlns:converters="using:MyApp.Converters"`):

```xml
<Page.Resources>
    <converters:CelsiusToFahrenheitValueConverter x:Key="CelsiusToFahrenheitValueConverter" />
</Page.Resources>

<TextBlock Text="{x:Bind ViewModel.Temperature, Mode=OneWay,
    Converter={StaticResource CelsiusToFahrenheitValueConverter}}" />
```

### Benefits

- ✅ **Typed methods** - You work with your own types, not `object`
- ✅ **Type checks** - A value of the wrong type throws `UnexpectedTypeException` with both type names, or, through `TryConvert`, gives the platform's unset value
- ✅ **Easy testing** - Call the typed `Convert` directly in a unit test
- ✅ **One implementation** - The conversion logic is the same on every platform; only the small platform part differs

---

## Error Handling - IErrorHandler

### Overview

The `IErrorHandler` interface (namespace `Atc.XamlToolkit`) is a central place to handle the exceptions no caller can catch: those of async commands, and those of work given to `Post` of a UI dispatcher. `RelayCommandAsync`, `RelayCommandAsync<T>` and the UI dispatchers take one in their constructor.

### API

```csharp
namespace Atc.XamlToolkit;

public interface IErrorHandler
{
    void HandleError(Exception ex);
}
```

### When the Handler Runs

The async command catches exceptions in `Execute(object?)`, the method a button or a key binding calls:

- An exception from your method is passed to `HandleError`.
- An `OperationCanceledException` is ignored; it is not passed to the handler.
- `await command.ExecuteAsync(...)` does **not** call the handler. The exception goes to the code that awaits.
- Without a handler, the exception leaves `Execute`, an `async void` method, and reaches the application's unhandled-exception handler.

`RelayCommand` (sync) takes no error handler.

### Usage Example

#### Step 1: Implement Error Handler

```csharp
using Atc.XamlToolkit;
using Microsoft.Extensions.Logging;

public class GlobalErrorHandler : IErrorHandler
{
    private readonly ILogger<GlobalErrorHandler> logger;

    public GlobalErrorHandler(ILogger<GlobalErrorHandler> logger)
    {
        this.logger = logger;
    }

    public void HandleError(Exception ex)
    {
        // Log the error
        logger.LogError(ex, "Command execution failed");

        // Show a user-friendly message here (WPF: MessageBox.Show,
        // WinUI: ContentDialog, Avalonia: a dialog of your choice)
    }
}
```

#### Step 2: Pass It to the Command Constructor

```csharp
using Atc.XamlToolkit;
using Atc.XamlToolkit.Command;
using Atc.XamlToolkit.Mvvm;

public class MyViewModel : ViewModelBase
{
    public MyViewModel(IErrorHandler errorHandler)
    {
        // Pass error handler to command
        SaveCommand = new RelayCommandAsync(
            SaveAsync,
            CanSave,
            errorHandler); // Error handler parameter
    }

    public IRelayCommandAsync SaveCommand { get; }

    private Task SaveAsync()
        => Task.CompletedTask; // This might throw

    private bool CanSave() => true;
}
```

#### Step 3: Or Catch in a Generated Command

Commands made by `[RelayCommand]` take no error handler of their own. They use `CommandErrorHandler.Default`, so set it once at startup:

```csharp
CommandErrorHandler.Default = new GlobalErrorHandler(logger);
```

To handle the exceptions of one command differently, catch them in the method:

```csharp
using Atc.XamlToolkit;
using Atc.XamlToolkit.Mvvm;

public partial class MyViewModel : ViewModelBase
{
    private readonly IDataService dataService;
    private readonly IErrorHandler errorHandler;

    public MyViewModel(
        IDataService dataService,
        IErrorHandler errorHandler)
    {
        this.dataService = dataService;
        this.errorHandler = errorHandler;
    }

    [RelayCommand]
    private async Task LoadDataAsync()
    {
        try
        {
            // This might throw
            await dataService.LoadAsync();
        }
        catch (Exception ex)
        {
            errorHandler.HandleError(ex);
        }
    }
}
```

See [Error handling](../Command/ErrorHandling.md) for more.

### Benefits

- ✅ **Centralized error handling** - One place for all error logic
- ✅ **Consistent UX** - All errors handled the same way
- ✅ **Easy to test** - Mock error handler in tests (start the command with `Execute`, not `ExecuteAsync`)
- ✅ **Separation of concerns** - ViewModels don't handle UI errors

---

## IExecuteWithObject Interfaces

### Overview

Low-level interfaces in the `Atc.XamlToolkit` namespace. They let you run a `WeakAction<T>` or a `WeakFunc<T, TResult>` without knowing `T`, for example when you keep many of them in one list.

### API

```csharp
namespace System;

// Implemented by WeakAction<T>
public interface IExecuteWithObject
{
    // The target of the WeakAction
    object? Target { get; }

    // Casts the parameter to T and runs the action.
    // WeakAction<T> throws ArgumentNullException for a null parameter.
    void ExecuteWithObject(object? parameter);

    // Drops all references, so a cleanup can remove the entry
    void MarkForDeletion();
}

// Implemented by WeakFunc<T, TResult>
public interface IExecuteWithObjectAndResult
{
    // Casts the parameter to T, runs the func, and returns its result
    object ExecuteWithObject(object parameter);
}
```

### Usage

These interfaces are primarily used internally by the `Messenger`, but can be useful for advanced scenarios:

```csharp
public class WeakActionList
{
    private readonly List<IExecuteWithObject> actions = [];

    public void Add<T>(Action<T> action)
        => actions.Add(new WeakAction<T>(action));

    public void ExecuteAll(object? parameter)
    {
        foreach (var action in actions)
        {
            action.ExecuteWithObject(parameter);
        }
    }
}
```

---

## Summary

The Atc.XamlToolkit utilities provide:

### DesignModeHelper

- ✅ Detect design-time vs runtime
- ✅ Provide better designer experience
- ✅ Prevent designer crashes

### Base Converter Classes

- ✅ Typed `Convert` and `ConvertBack` methods
- ✅ Type checks with clear exceptions
- ✅ The same conversion logic on every platform

### IErrorHandler

- ✅ Centralized error handling
- ✅ Consistent user experience
- ✅ Better testability

### Best Practices

1. **Use DesignModeHelper** for design-time initialization
2. **Inherit from base converter classes** when creating custom converters, and implement the platform interface
3. **Implement IErrorHandler** for centralized error management
4. **Keep utilities simple** and focused on single responsibility

These utilities work together to make XAML development more productive and maintainable.
