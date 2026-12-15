# 🚀 Performance Optimizations

The Atc.XamlToolkit includes a few helpers that cut allocations and avoid memory leaks in XAML applications.

## BooleanBoxes - Reduce Boxing Allocations

### What is Boxing?

When you pass a value type (like `bool` or `int`) where an `object` is expected, the runtime "boxes" it: it wraps the value in a new object on the heap. XAML property systems store values as `object`, so every `SetValue(..., true)` and every `new PropertyMetadata(true)` boxes a `bool`. Each box is a small allocation that the garbage collector must clean up later.

### The Problem

```csharp
public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(
    nameof(IsOpen),
    typeof(bool),
    typeof(MyControl),
    new PropertyMetadata(true)); // Boxes the default value

public bool IsOpen
{
    get => (bool)GetValue(IsOpenProperty);
    set => SetValue(IsOpenProperty, value); // Boxes on every set
}
```

In a large UI with many boolean properties, these boxes add up.

### The Solution: BooleanBoxes

`BooleanBoxes` (namespace `Atc.XamlToolkit`) keeps one boxed `true` and one boxed `false`, and hands them out again and again:

```csharp
namespace Atc.XamlToolkit;

public static class BooleanBoxes
{
    public static readonly object TrueBox = true;

    public static readonly object FalseBox = false;

    // Returns TrueBox or FalseBox
    public static object Box(bool value);

    // Returns TrueBox, FalseBox, or null when the value is null
    public static object? Box(bool? value);
}
```

### Usage

```csharp
using Atc.XamlToolkit;

public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(
    nameof(IsOpen),
    typeof(bool),
    typeof(MyControl),
    new PropertyMetadata(BooleanBoxes.TrueBox)); // Reuses the cached box

public bool IsOpen
{
    get => (bool)GetValue(IsOpenProperty);
    set => SetValue(IsOpenProperty, BooleanBoxes.Box(value)); // No new box
}
```

### Benefits

- ✅ **No new allocation** when a `bool` is boxed: the two cached objects are reused
- ✅ **Less garbage collection work** in UIs with many boolean properties
- ✅ **Used for you** by the source generator on WPF and WinUI

### When the Source Generator Uses It

On WPF and WinUI, the code generated for `[DependencyProperty]` and `[AttachedProperty]` uses `BooleanBoxes` for a `bool` or `bool?` property: the default value becomes `BooleanBoxes.TrueBox` or `BooleanBoxes.FalseBox`, and the setter calls `BooleanBoxes.Box(value)`.

```csharp
// Your code:
public partial class MyControl : UserControl
{
    [DependencyProperty(DefaultValue = true)]
    private bool isOpen;
}

// Generated code (WPF; namespaces shortened):
public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(
    nameof(IsOpen),
    typeof(bool),
    typeof(MyControl),
    new PropertyMetadata(defaultValue: BooleanBoxes.TrueBox));

public bool IsOpen
{
    get => (bool)GetValue(IsOpenProperty);
    set => SetValue(IsOpenProperty, BooleanBoxes.Box(value));
}
```

The generator does not use `BooleanBoxes` in two cases:

- **Avalonia**: `[StyledProperty]` and `[AttachedProperty]` register a typed `StyledProperty<bool>`. Avalonia's `SetValue` for it is generic and takes the `bool` as it is, so the generated code passes the plain value.
- **`[ObservableProperty]`**: a view model property is a plain CLR property backed by a `bool` field, so nothing is boxed.

---

## WeakAction & WeakFunc - Prevent Memory Leaks

### The Memory Leak Problem

In event-driven applications, memory leaks commonly occur when:

1. An object subscribes to an event
2. The event source outlives the subscriber
3. The subscriber can't be garbage collected because the event holds a strong reference

```csharp
// Memory leak example:
public class DataService
{
    public event EventHandler DataChanged; // Strong reference
}

public class ViewModel
{
    public ViewModel(DataService service)
    {
        // This creates a strong reference that prevents GC
        service.DataChanged += OnDataChanged;
    }

    private void OnDataChanged(object sender, EventArgs e)
    {
        // Handle event
    }
}
```

If `DataService` lives longer than `ViewModel`, the ViewModel can never be collected!

### The Solution: Weak References

`WeakAction` and `WeakFunc` store a delegate without keeping the object whose method it calls alive. They are in the `Atc.XamlToolkit` namespace:

| Type | Stores | Run it with |
|------|--------|-------------|
| `WeakAction` | `Action` | `Execute()` |
| `WeakAction<T>` | `Action<T>` | `Execute(T? parameter = default)` |
| `WeakFunc<TResult>` | `Func<TResult>` | `Execute()` |
| `WeakFunc<T, TResult>` | `Func<T, TResult>` | `Execute(T? parameter = default)` |

Every type also has:

- A constructor `(delegate, bool keepTargetAlive = false)` and one that takes the owner first: `(object? target, delegate, bool keepTargetAlive = false)`
- `IsAlive` - `false` once the target has been collected
- `IsStatic`, `MethodName` and `Target`
- `MarkForDeletion()` - drops all references

`Execute` does nothing when the target is gone (a `WeakFunc` then returns `default`). A method of an object is called through a delegate made once per method and shared, so a call allocates nothing; a method of a struct is called through reflection.

A lambda that captures variables has a hidden object, made by the compiler, as its target, and only the delegate refers to it. That object is kept alive: by the weak delegate itself, or, when an owner is given, for as long as the owner lives (without keeping the owner alive). `keepTargetAlive: true` holds the target strongly; it is for a method of an object that nothing else keeps alive. Versions up to 4.2.0 held a captured lambda's object weakly, so it needed `keepTargetAlive: true`.

### Usage Examples

#### WeakAction (void methods)

```csharp
public class MessengerExample
{
    public void RegisterHandler(object recipient, Action handler)
    {
        var weakAction = new WeakAction(handler);

        // Store weak action instead of strong reference
        handlers.Add(weakAction);
    }
}
```

#### WeakAction\<T\> (methods with parameter)

```csharp
public class TypedMessenger
{
    public void Register<T>(object recipient, Action<T> handler)
    {
        var weakAction = new WeakAction<T>(handler);
        handlers.Add(weakAction);
    }
}
```

#### WeakFunc\<TResult\> (methods with return value)

```csharp
public class WeakFuncExample
{
    public void RegisterGetter(Func<string> getter)
    {
        var weakFunc = new WeakFunc<string>(getter);

        // Later...
        if (weakFunc.IsAlive)
        {
            string result = weakFunc.Execute();
        }
    }
}
```

#### WeakFunc\<T, TResult\> (methods with parameter and return value)

```csharp
public class WeakFuncWithParamExample
{
    public void RegisterConverter(Func<int, string> converter)
    {
        var weakFunc = new WeakFunc<int, string>(converter);

        // Later...
        if (weakFunc.IsAlive)
        {
            string result = weakFunc.Execute(42);
        }
    }
}
```

### Built-in Usage in Messenger

The Atc.XamlToolkit's `Messenger` class stores its handlers as weak actions:

```csharp
public class MyViewModel : ViewModelBase
{
    public MyViewModel()
    {
        // Messenger internally uses WeakAction:
        // the registration does not keep this view model alive.
        Messenger.Default.Register<NotificationMessage>(this, HandleMessage);
    }

    private void HandleMessage(NotificationMessage msg)
    {
        // Handle message
    }

    // Still good practice to unregister (ViewModelBase.Cleanup() does it)
}
```

### Benefits

- ✅ **The messenger does not keep its recipients alive**
- ✅ **Objects can be garbage collected** even when registered
- ✅ **No manual unregistration required** to avoid the leak (though still recommended)

### Best Practices

1. **Still unregister when possible** - It's more explicit and performs better
2. **Check `IsAlive`** when you need to know whether the target still exists; `Execute` on a dead target does nothing
3. **Use with long-lived services** - Most beneficial when event source outlives subscribers

---

## PropertyDefaultValueConstants

### What It Is

`PropertyDefaultValueConstants` (namespace `Atc.XamlToolkit`) holds names, not values. Each constant is a `string` with the name of a static member of a number type:

```csharp
namespace Atc.XamlToolkit;

public static class PropertyDefaultValueConstants
{
    public const string MaxValue = nameof(MaxValue);
    public const string MinValue = nameof(MinValue);
    public const string MinusOne = nameof(MinusOne);
    public const string NaN = nameof(NaN);
    public const string NegativeInfinity = nameof(NegativeInfinity);
    public const string NegativeZero = nameof(NegativeZero);
    public const string E = nameof(E);
    public const string Epsilon = nameof(Epsilon);
    public const string One = nameof(One);
    public const string Pi = nameof(Pi);
    public const string PositiveInfinity = nameof(PositiveInfinity);
    public const string Tau = nameof(Tau);
    public const string Zero = nameof(Zero);
}
```

### Usage in Source Generators

Use a constant as the `DefaultValue` of `[DependencyProperty]`, `[AttachedProperty]` or `[StyledProperty]`. The source generator puts the type of the property in front of the name:

```csharp
using Atc.XamlToolkit;
using Atc.XamlToolkit.Controls.Attributes;

public partial class RangeControl : UserControl
{
    [DependencyProperty(DefaultValue = PropertyDefaultValueConstants.MaxValue)]
    private decimal maximum;

    [DependencyProperty(DefaultValue = PropertyDefaultValueConstants.NaN)]
    private double spacing;
}

// Generated code (WPF; namespaces shortened):
// new PropertyMetadata(defaultValue: decimal.MaxValue)
// new PropertyMetadata(defaultValue: double.NaN)
```

This gives the same result as `DefaultValue = "decimal.MaxValue"`, but the compiler checks the name.

Use a constant only with a property type that has the member:

| Constants | Property types |
|-----------|----------------|
| `MaxValue`, `MinValue` | `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `nint`, `nuint`, `decimal`, `double`, `float` |
| `MinusOne`, `One`, `Zero` | `decimal` |
| `NaN`, `NegativeInfinity`, `NegativeZero`, `E`, `Epsilon`, `Pi`, `PositiveInfinity`, `Tau` | `double`, `float` |

A constant on a number type that does not have it, such as `NaN` on a `uint`, is the error `AtcXamlToolkit0028`, reported at the `DefaultValue`.

---

## Property Change Notifications

Raising `PropertyChanged` is the hottest path of a view model.

- Source-generated setters raise with a `PropertyChangedEventArgs` created once per property name (a `private static readonly` field in the generated class), through `OnPropertyChanged(PropertyChangedEventArgs)`: no name check, no dictionary lookup, no allocation.
- In a hand-written property that changes often, do the same: keep the `PropertyChangedEventArgs` in a static field and call `OnPropertyChanged(args)`.
- `RaisePropertyChanged(string)` and `OnPropertyChanged(string)` check the name against the instance's properties, but only when something listens to `PropertyChanged`.

See [Raising `PropertyChanged`](../Mvvm/Readme.md#-raising-propertychanged) for an example.

## Performance Tips

### 1. Use Source Generators

The source generators apply these optimizations for you:

- On WPF and WinUI, generated dependency and attached properties box `bool` values through `BooleanBoxes`.
- A generated command is created on first use and then reused (`command ??= new RelayCommand(...)`).

### 2. Prefer Weak Listeners for Long-Lived Sources

A plain `+=` on an event of a long-lived object keeps the subscriber alive. When you cannot unsubscribe at the right time, use a weak listener from `Atc.XamlToolkit.Mvvm`:

```csharp
using Atc.XamlToolkit.Mvvm;

listener = WeakPropertyChangedListener.Subscribe(
    longLivedService,
    this,
    static (vm, _, e) => vm.OnServicePropertyChanged(e));
```

See [Weak event listening](../Mvvm/Readme.md#-weak-event-listening) for the full API.

### 3. Use ValueConverter.Instance Pattern

Reuse converter instances instead of creating new ones. In WPF and Avalonia, refer to the static `Instance`:

```xml
<!-- Reuses singleton instance -->
<TextBlock Text="{Binding Name, Converter={x:Static converters:ToUpperValueConverter.Instance}}" />

<!-- Instead of creating new instance -->
<converters:ToUpperValueConverter x:Key="ToUpper" />
```

WinUI XAML has no `x:Static`. There, declare the converter once as a resource in `App.xaml` and use it with `{StaticResource}` everywhere.

---

## Benchmarks

`benchmark/Atc.XamlToolkit.Benchmarks` measures, with BenchmarkDotNet:

- setting an `ObservableObject` property, with and without a `PropertyChanged` handler, by hand through `Set` and as the generated setters raise, with cached event args;
- `Messenger.Send` to 10 and 1000 recipients, and registering and unregistering them without a `SynchronizationContext`;
- the `ViewModelGenerator` on 200 view models, alone and beside 1000 partial classes without a toolkit attribute (as the code-behind of views): a first run, and a run after an edit to one file;
- `XamlStylerService.StyleDocument` on a document that needs formatting and on one that is already formatted, and creating a service;
- `XamlFileFormatter.FormatText` on a document that needs formatting and on one that is already formatted;
- `PropertyMetadataDescriptor.GetDescriptors` and `GetGroupedDescriptors` on a type with ten described properties, and, for comparison, a cache per type that returns copies.

Run them in Release; the arguments select which:

```bash
dotnet run -c Release --project benchmark/Atc.XamlToolkit.Benchmarks -- --filter *
dotnet run -c Release --project benchmark/Atc.XamlToolkit.Benchmarks -- --filter *Messenger*
```

Compare a change by running the same benchmarks before and after it, on the same machine.

---

## Summary

The Atc.XamlToolkit provides these performance helpers:

1. **BooleanBoxes** - Reuses two boxed `bool` values instead of allocating new ones
2. **WeakAction/WeakFunc** - Stores delegates without keeping the objects whose methods they call alive
3. **PropertyDefaultValueConstants** - Names for number constants in source generator default values

### Key Takeaways

- ✅ The source generators use `BooleanBoxes` for dependency and attached properties on WPF and WinUI
- ✅ The messenger holds its handlers weakly
- ✅ Use `PropertyDefaultValueConstants` for number defaults such as `MaxValue` or `NaN`
