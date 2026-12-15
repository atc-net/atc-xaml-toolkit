# 🧱 MVVM in WPF, WinUI, and Avalonia

## 🖼️ For WPF

Windows Presentation Foundation (WPF) fully supports the **Model-View-ViewModel (MVVM)** pattern, which promotes a clear separation of concerns between the UI and business logic.

The **Atc.XamlToolkit.Wpf** library provides a robust foundation for implementing MVVM effectively, reducing boilerplate code and simplifying development.

## 🪟 For WinUI

Windows UI Library 3 (WinUI 3) fully supports the **Model-View-ViewModel (MVVM)** pattern, which promotes a clear separation of concerns between the UI and business logic.

The **Atc.XamlToolkit.WinUI** library provides a robust foundation for implementing MVVM effectively, reducing boilerplate code and simplifying development.

## 🌐 For Avalonia

Avalonia fully supports the **Model-View-ViewModel (MVVM)** pattern, which promotes a clear separation of concerns between the UI and business logic.

The **Atc.XamlToolkit.Avalonia** library provides a robust foundation for implementing MVVM effectively, reducing boilerplate code and simplifying development.

## ⚙️ Features

The `Atc.XamlToolkit.Wpf`, `Atc.XamlToolkit.WinUI`, or `Atc.XamlToolkit.Avalonia` library offers a variety of base classes and utilities to streamline MVVM implementation:

| 🧩 Component                   | 📋 Description                                                                |
|--------------------------------|--------------------------------------------------------------------------------|
| `ViewModelBase`                | A base class for ViewModels.                                                   |
| `MainWindowViewModelBase`      | A base class for the main window ViewModel.                                    |
| `ViewModelDialogBase`          | A base class for dialog ViewModels; `RequestClose` asks the window to close (`IRequestClose`). |
| `WindowCloser`                 | Closes a window when its view model calls `RequestClose`: an attached property in WPF and Avalonia, `Attach` in WinUI code-behind. |
| `Interaction<TInput, TOutput>` | A question a view model asks its view and awaits the answer to: confirm, pick a file, show a dialog. |
| `ObservableValidator`          | A base class with `INotifyPropertyChanged` + `INotifyDataErrorInfo` (no UI-state members or messenger). |
| `ObservableObject`             | A base class for observable objects implementing `INotifyPropertyChanged`.     |
| `[INotifyPropertyChanged]`     | An attribute that adds INPC scaffolding to a class you can't make inherit from `ObservableObject`. |
| `RelayCommand`                 | A command supporting `CanExecute`.                                             |
| `RelayCommand<T>`              | A command with a generic parameter and `CanExecute`.                           |
| `RelayCommandAsync`            | An asynchronous command supporting `CanExecute`.                               |
| `RelayCommandAsync<T>`         | An asynchronous command with a generic parameter and `CanExecute`.             |

📖 For detailed information about commands, refer to the [RelayCommand documentation](../SourceGenerators/ViewModel.md).

📖 For cancellation token support in async commands, see the [Async Command Cancellation](../Command/AsyncCommandCancellation.md) guide.

📖 For wrapping DTOs with ViewModels, see the [ObservableDtoViewModel documentation](../SourceGenerators/ViewModel.md#-wrapping-dtos-with-observabledtoviewmodel).

💡 **Tip:** The `ObservableDtoViewModel` generator automatically adds `IsDirty` tracking to your ViewModels when inheriting from `ViewModelBase`, helping you track changes in your forms and data. See the [Change Tracking with IsDirty](../SourceGenerators/ViewModel.md#-change-tracking-with-isdirty) section for more details.

---

## 🚦 Built-in state: `IsEnabled`, `IsVisible`, `IsBusy`, `IsDirty`, `IsSelected`

`ViewModelBase` has five `bool` properties a view can bind to. Each raises `PropertyChanged` when it changes, and none is serialized (`[JsonIgnore]`).

| Property | Starts as | Typical use |
|----------|-----------|-------------|
| `IsEnabled` | `true` | Bind a panel's `IsEnabled` to it. |
| `IsVisible` | `true` | Bind a panel's visibility to it (through `BoolToVisibilityVisibleValueConverter` on WPF and WinUI). |
| `IsBusy` | `false` | A busy indicator; see below. |
| `IsDirty` | `false` | Unsaved changes; set by `UseIsDirty` and `[ObservableDtoViewModel]`. |
| `IsSelected` | `false` | The selected item of a list of view models. |

`IsEnabled` and `IsVisible` start as `true`: a view bound to a new view model is enabled and shown until the view model says otherwise. Up to version 4.2.0 they started as `false`.

## ⏳ Busy state: `SetIsBusy` and `WaitUntilNotBusy`

`ViewModelBase` has an `IsBusy` property and two helpers for it:

| Method | What it does |
|--------|--------------|
| `Task SetIsBusy(bool value, ushort delayInMs = 1)` | Sets `IsBusy`, then waits `delayInMs` milliseconds, so the UI can show a busy indicator before the work starts. |
| `Task<bool> WaitUntilNotBusy()` | Waits until `IsBusy` is `false`. Returns `false` when that takes more than 30 seconds. |
| `Task<bool> WaitUntilNotBusy(TimeSpan timeout, ushort pollInMs = 100)` | The same with your own timeout. It reads `IsBusy` every `pollInMs` milliseconds. |

```csharp
public async Task LoadAsync()
{
    await SetIsBusy(true);
    try
    {
        Customers = await customerService.GetAllAsync();
    }
    finally
    {
        await SetIsBusy(false);
    }
}

public async Task CloseAsync()
{
    if (!await WaitUntilNotBusy(TimeSpan.FromSeconds(5)))
    {
        // Still busy after 5 seconds
        return;
    }

    // Close...
}
```

`SetIsBusy` sets `IsBusy` on the calling thread, so call it from the UI thread. A command made with `[RelayCommand(AutoSetIsBusy = true)]` sets `IsBusy` for you; see [Commands with auto set on IsBusy](../SourceGenerators/ViewModel.md#-commands-with-auto-set-on-isbusy).

---

## 🔔 Raising `PropertyChanged`

A source-generated setter raises `PropertyChanged` with a `PropertyChangedEventArgs` that is created once per property name and kept in a `private static readonly` field of the generated class (`NameChangedArgs`), through `OnPropertyChanged(PropertyChangedEventArgs)`. A raise looks nothing up and allocates nothing. The names come from `nameof`, so the compiler checks them. A class that declares a `RaisePropertyChanged(string)` or `OnPropertyChanged(string)` of its own, or has a base class that does, keeps the by-name call in its generated setters, so its method still runs.

In a hand-written property that changes often, do the same:

```csharp
public sealed class Counter : ObservableObject
{
    private static readonly PropertyChangedEventArgs CountChangedArgs = new(nameof(Count));

    private int count;

    public int Count
    {
        get => count;
        set
        {
            if (count == value)
            {
                return;
            }

            count = value;
            OnPropertyChanged(CountChangedArgs);
        }
    }
}
```

`RaisePropertyChanged(string)` and `OnPropertyChanged(string)` check that the instance has a property of that name, and throw `ArgumentException` when it has not. The check runs only when something listens to `PropertyChanged`, and accepts the names an `ICustomTypeDescriptor` lists as well as the CLR properties.

⚠️ Source compatibility: in a class that derives from `ObservableObject`, `OnPropertyChanged(null)` is now ambiguous between the two overloads; write `OnPropertyChanged(string.Empty)` to raise for all properties. A derived class that declares its own `OnPropertyChanged(PropertyChangedEventArgs)` gets warning CS0108 until it adds `new`.

## 🧬 INPC on plain classes with `[INotifyPropertyChanged]`

When your class needs `INotifyPropertyChanged` but **cannot** inherit from `ObservableObject` or `ViewModelBase` — for example, a domain entity that already has a base class, a DTO produced by another tool, or a third-party type you partial-extend — annotate the class with `[INotifyPropertyChanged]` and the source generator emits the INPC scaffolding directly on it.

### What gets generated

Given:

```csharp
using Atc.XamlToolkit.Mvvm;

[INotifyPropertyChanged]
public partial class Customer
{
}
```

The generator emits a partial that adds:

| Member | Visibility | Purpose |
|---|---|---|
| `event PropertyChangedEventHandler? PropertyChanged` | `public` | The INPC contract. |
| `RaisePropertyChanged([CallerMemberName] string?)` | `protected` | Fires `PropertyChanged` for the caller's property. Compatible with source-generated `[ObservableProperty]` setters that emit `RaisePropertyChanged(...)` calls. |
| `OnPropertyChanged([CallerMemberName] string?)` | `protected` | Alias for `RaisePropertyChanged` — convenience for hand-written setters. |
| `OnPropertyChanged(PropertyChangedEventArgs)` | `protected` | Fires `PropertyChanged` with event arguments you keep, such as a static field. The generated `[ObservableProperty]` setters use it. A class that declares it itself keeps its own. |
| `Set<T>(ref T field, T newValue, [CallerMemberName] string?)` | `protected` | Equality-checked setter helper. Returns `true` if the value changed and `PropertyChanged` was fired. |

In a `sealed` class the four helper methods are `private` instead of `protected`. With `[assembly: GenerateDocumentationDefault]` the five generated members get XML summaries, so a public class in a project that reports missing documentation (CS1591) can use the attribute.

The generated `RaisePropertyChanged` shares the process-wide [`PropertyChangedEventArgsCache`](../../src/Atc.XamlToolkit/Mvvm/PropertyChangedEventArgsCache.cs), so allocation behaviour matches `ObservableObject`.

### Combining with `[ObservableProperty]`

`[INotifyPropertyChanged]` is fully compatible with `[ObservableProperty]` on fields and partial properties — you can opt a class into INPC and still use the property generator without any inheritance:

```csharp
using Atc.XamlToolkit.Mvvm;

[INotifyPropertyChanged]
public partial class Customer
{
    [ObservableProperty]
    private string firstName = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FullName))]
    private string lastName = string.Empty;

    public string FullName => $"{FirstName} {LastName}";
}
```

The `[ObservableProperty]` setter raises `PropertyChanged` through the `OnPropertyChanged(PropertyChangedEventArgs)` method generated by `[INotifyPropertyChanged]`, with a cached `PropertyChangedEventArgs` per property. Two generated files combine into the single partial class.

### Derived classes, and where the attribute does not apply

A class that derives from an `[INotifyPropertyChanged]` class inherits its members, so it can use `[ObservableProperty]` without the attribute of its own.

The attribute is reported as `AtcXamlToolkit0017` where it does not apply as written:

- **The base class already implements `INotifyPropertyChanged`** through `ObservableObject`, `ViewModelBase` or `[INotifyPropertyChanged]`: nothing is generated for the attribute, and the class uses the base's members. Remove the attribute.
- **The base class implements `INotifyPropertyChanged` by hand:** the members are still generated, so code that calls them keeps compiling, but the generated `PropertyChanged` event hides the base's, and the changes the base raises do not reach subscribers. A generated member that hides a member of the base is declared with `new`, so the generated code has no CS0108 or CS0114 warning. Let the base class derive from `ObservableObject` or carry `[INotifyPropertyChanged]`, then remove the attribute.
- **A static class or a record:** nothing is generated. The attribute supports classes only, and a static class cannot implement an interface.

### When to choose what

| Scenario | Recommended |
|---|---|
| New ViewModel, full toolkit features (commands, messenger, IsDirty, validation) | Inherit from `ViewModelBase` |
| New ViewModel, INPC + validation only, no UI-state or messenger | Inherit from `ObservableValidator` |
| New plain observable, INPC only | Inherit from `ObservableObject` |
| Existing class with a fixed base class — opt into INPC without changing inheritance | `[INotifyPropertyChanged]` |
| DTO-shaped class that wraps another DTO with change tracking | `[ObservableDtoViewModel]` |

### Requirements

- The class **must be declared `partial`** (the generator emits `AtcXamlToolkit0002` warning if it is not).
- The attribute targets classes only (`AttributeTargets.Class`).

---

## 🪶 Weak event listening

`Atc.XamlToolkit.Mvvm` ships a thin sugar layer on top of `WeakReference` for the classic "consumer-side" leak: a short-lived view-model subscribes to a long-lived model's event and forgets to unsubscribe before being collected. The model's event keeps the view-model rooted forever.

The `Messenger` already covers this for pub/sub messaging — these helpers cover the cases where you can't change the source (you're listening to `INotifyCollectionChanged` on a `List<T>` someone else gave you, or `INotifyPropertyChanged` on a model you don't own).

### `WeakCollectionChangedListener` / `WeakPropertyChangedListener`

```csharp
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Atc.XamlToolkit.Mvvm;

public sealed class CustomerViewModel : ViewModelBase
{
    private IDisposable? lineItemsListener;

    public void AttachTo(ObservableCollection<LineItem> lineItems)
    {
        lineItemsListener = WeakCollectionChangedListener.Subscribe(
            lineItems,
            this,
            static (vm, _, e) => vm.OnLineItemsChanged(e));
    }

    private void OnLineItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        // Handle add/remove/reset…
    }

    public override void Cleanup()
    {
        // Optional eager teardown — otherwise GC of `this` will let the
        // listener auto-unsubscribe on the next raise.
        lineItemsListener?.Dispose();
        base.Cleanup();
    }
}
```

The same shape works for `INotifyPropertyChanged`:

```csharp
using var listener = WeakPropertyChangedListener.Subscribe(
    model,
    this,
    static (vm, _, e) =>
    {
        if (e.PropertyName == nameof(Model.Status))
        {
            vm.RefreshFromStatus();
        }
    });
```

### Why a `static` lambda

The first argument of the callback is the live subscriber. **Pass a static lambda** (`static (s, sender, args) => s.…`) so the lambda doesn't accidentally capture `this` — which would defeat the weak-reference contract by re-introducing a strong root.

### `WeakEventListener<TSubscriber, TEventArgs>` (generic primitive)

For `EventHandler<TEventArgs>`-shaped events that aren't INPC/INotifyCollectionChanged, build on the generic primitive directly:

```csharp
using var listener = new WeakEventListener<MyViewModel, JobCompletedEventArgs>(
    this,
    static (vm, _, e) => vm.OnJobCompleted(e),
    h => jobRunner.Completed += h,
    h => jobRunner.Completed -= h);
```

### Lifetime semantics

- **Subscriber held weakly.** When the subscriber is collected, the next raise auto-unsubscribes the listener from the source.
- **Source held strongly via the closure.** Don't store the listener as a static — that pins the source for the process lifetime. Store it as an instance field and dispose it (or let the field reference die with the instance).
- **Disposal is idempotent.** Calling `Dispose()` more than once is safe.
- **Not a fit for fire-and-forget without a handle.** If you don't keep the returned `IDisposable` alive, GC may collect the listener before the first event raise. Keep the field while you're interested.

---

## 🌍 Texts that follow a language switch

A property that reads a text in code, such as `public string Status => Resources.Status_Ok;`, gives its binding the text of the language at that moment. After a language switch, the binding keeps showing the old text until something raises `PropertyChanged` for the property.

Mark such a property with `[NotifyOnCultureChange]`, and call `CultureChange.NotifyChanged()` once after each switch. The source generator raises `PropertyChanged` for the marked properties of every view model that is alive, and for nothing else. A text the view model keeps in a field is made again in `OnCultureChanged()`:

```csharp
public sealed partial class OperationTileViewModel : ViewModelBase
{
    private readonly int itemCount;

    public OperationTileViewModel(int itemCount)
    {
        this.itemCount = itemCount;
        UpdateSummary();
    }

    // Read from the resources each time: raised on a switch
    [NotifyOnCultureChange]
    public string Status => Resources.Status_Ok;

    // Kept in a field: made again on a switch; its setter raises it
    [ObservableProperty]
    private string summary = string.Empty;

    partial void OnCultureChanged()
        => UpdateSummary();

    private void UpdateSummary()
        => Summary = string.Format(CultureInfo.CurrentCulture, Resources.Summary_Format, itemCount);
}
```

Call `NotifyChanged()` from one place in the app, on the UI thread:

```csharp
// CultureManager is Atc.Wpf's; use your app's own events when it has them
CultureManager.UiCultureChanged += (_, _) => CultureChange.NotifyChanged();
CultureManager.FormatCultureChanged += (_, _) => CultureChange.NotifyChanged();
```

- **Language and formats.** A change of the formats (dates, numbers) counts too, hence the two lines: a switch of both calls it twice, which only raises the texts twice. Atc.Wpf is to call it itself in a later version; the lines above can then go.
- **UI thread.** The view models run on the calling thread and raise `PropertyChanged`, which bindings expect on the UI thread.
- **No unsubscribe.** A view model registers itself when it is created and is held weakly. A class with `[INotifyPropertyChanged]` registers when its `PropertyChanged` event gets its first subscriber, and catches up on a switch it missed.
- **Order.** Every `OnCultureChanged()` of every view model runs before any marked property is raised, base class first, so a getter can read a text that another view model makes in its hook. A hook that sets an `[ObservableProperty]`, as above, raises it at once.
- **Without the generator.** Implement `ICultureChangeListener` and register the object with `CultureChange.Register`; a class derived from `ObservableObject` registers itself.
- On WinUI, a `{x:Bind}` binding follows `PropertyChanged` only with `Mode=OneWay` or `Mode=TwoWay`; its default is `OneTime`.

The generated code, the rules and the diagnostics are in [Texts that follow the culture](../SourceGenerators/ViewModel.md#-texts-that-follow-the-culture-with-notifyonculturechange).

---

## 🪟 MainWindowViewModelBase

`MainWindowViewModelBase` extends `ViewModelBase` with the lifecycle and chrome glue that almost every desktop app needs: a Loaded hook that auto-maximises when the window is at least as large as the screen, a Closing hook that drives orderly shutdown, an F11 fullscreen toggle, and an `ApplicationExitCommand` for menu / button binding. Each platform package ships its own implementation behind a shared interface (`IMainWindowViewModelBase`).

### Lifecycle hooks (all platforms)

| Member | When to wire | Default behavior |
|---|---|---|
| `OnLoaded(sender, e)` | `Loaded` (WPF / Avalonia) or `Activated` / `Loaded` (WinUI 3) | Auto-maximises if the host element is at least as large as the primary screen's working area. Virtual: override it to do more, and call `base.OnLoaded` to keep the auto-maximise. |
| `OnClosing(sender, e)` | `Closing` (WPF / Avalonia) or `Closed` (WinUI 3) | Shuts down the application: on WPF and Avalonia with the protected `ApplicationExitCode` (override to set a non-zero code), on WinUI 3 with `Application.Current.Exit()`, which takes no exit code, so `ApplicationExitCode` is set as `Environment.ExitCode` first. On WPF and Avalonia only when the main window closes (see [Closing and shutdown](#closing-and-shutdown)). Does nothing when `e.Cancel` is already `true`. Virtual: override it, and call `base.OnClosing` to shut down. |
| `OnKeyDown(sender, e)` | `KeyDown` on the window (WinUI 3: on the window content, with the `Window` as sender) | Toggles fullscreen on **F11** and marks the key handled. Virtual: override it to add shortcuts, and call `base.OnKeyDown` first to keep F11. |
| `OnKeyUp(sender, e)` | `KeyUp` on the window (WinUI 3: on the window content) | Does nothing. Virtual: override it to handle key releases. |
| `ApplicationExitCommand` | Bind to a Close / Exit menu item | Invokes `OnClosing`. |

### Platform differences at a glance

| | WPF | WinUI 3 | Avalonia |
|---|---|---|---|
| `WindowState` property on the VM | ✅ `System.Windows.WindowState` | ❌ — chrome state is on `AppWindow.Presenter` (`OverlappedPresenter`) | ✅ `Avalonia.Controls.WindowState` |
| Shutdown call | `Application.Current.Shutdown(exitCode)` | `Application.Current.Exit()` (exit code ignored by the platform) | `IClassicDesktopStyleApplicationLifetime.TryShutdown(exitCode)` |
| F11 implementation | Sets `WindowState = Maximized/Normal` | `OverlappedPresenter.Maximize()` / `Restore()` via `WindowNative.GetWindowHandle` | Sets `WindowState = Maximized/Normal` |
| Auto-maximise check on Loaded | Compares against `SystemParameters.PrimaryScreenWidth/Height` | Compares against the primary `DisplayArea.WorkArea` | Compares against `Screens.Primary.WorkingArea` |

### WPF example

```csharp
public class MainWindowViewModel : MainWindowViewModelBase
{
    protected override int ApplicationExitCode => 0;

    // Add a shortcut of your own and keep F11.
    public override void OnKeyDown(object sender, KeyEventArgs e)
    {
        base.OnKeyDown(sender, e);

        if (!e.Handled && e.Key == Key.F5)
        {
            Refresh();
            e.Handled = true;
        }
    }

    // Add your top-level commands and properties here.
}
```

```xml
<Window x:Class="MyApp.MainWindow"
        WindowState="{Binding WindowState, Mode=TwoWay}"
        Loaded="MainWindow_OnLoaded"
        Closing="MainWindow_OnClosing"
        KeyDown="MainWindow_OnKeyDown"
        KeyUp="MainWindow_OnKeyUp">
    ...
</Window>
```

```csharp
private void MainWindow_OnLoaded(object sender, RoutedEventArgs e)
    => ((MainWindowViewModel)DataContext).OnLoaded(sender, e);

private void MainWindow_OnClosing(object sender, CancelEventArgs e)
    => ((MainWindowViewModel)DataContext).OnClosing(sender, e);

private void MainWindow_OnKeyDown(object sender, KeyEventArgs e)
    => ((MainWindowViewModel)DataContext).OnKeyDown(sender, e);

private void MainWindow_OnKeyUp(object sender, KeyEventArgs e)
    => ((MainWindowViewModel)DataContext).OnKeyUp(sender, e);
```

### Closing and shutdown

On WPF and Avalonia, `OnClosing` shuts the application down only when the main window closes:

- The main window is `Application.Current.MainWindow` on WPF and `IClassicDesktopStyleApplicationLifetime.MainWindow` on Avalonia. WPF makes the first window an application creates its main window, until it closes.
- When the sender is another window, `OnClosing` does nothing, and that window closes on its own. A second window can share the main window's view model, or a test can show the main window in an application that has a main window of its own, without shutting the application down.
- When the application has no main window, any window shuts it down, as before. The `ApplicationExitCommand` always shuts it down.
- If your app starts with another window, such as a login window that it hides instead of closing, set `MainWindow` to the window that stays open. Otherwise closing that window does not shut the app down.

`OnClosing` does nothing when `e.Cancel` is already `true`, so wire it after any `Closing` handler that may cancel the close. Cancelling after `OnClosing` is too late on WPF: `Application.Shutdown` is queued and closes every window, cancelled or not. To ask before the app closes, override it:

```csharp
public override void OnClosing(object sender, CancelEventArgs e)
{
    ArgumentNullException.ThrowIfNull(e);

    if (HasUnsavedChanges && !ConfirmDiscardChanges())
    {
        e.Cancel = true;
    }

    // Shuts down only when the close goes ahead
    base.OnClosing(sender, e);
}
```

### WinUI 3 notes

- WinUI 3 has no `Window.WindowState` property; chrome state lives on `AppWindow.Presenter`. `MainWindowViewModelBase` resolves the `AppWindow` from the `Window` via `WindowNative.GetWindowHandle` + `Win32Interop.GetWindowIdFromWindow`, so the sender passed to `OnLoaded` / `OnKeyDown` **must** be the `Window` itself for the auto-maximise and F11 features to work; with any other sender, such as the window content, they do nothing. A WinUI `Window` has no `KeyDown` event: handle `KeyDown` on its content and pass the window (`this`) as sender.
- WinUI 3 has no main window to compare the sender with, so `OnClosing` exits the app for any window: wire only the main window's `Closed` to it.
- `Window.Closed` uses `WindowEventArgs`, not `CancelEventArgs`. Bridge it in your wiring code: construct a `new CancelEventArgs()` and forward to `OnClosing` (the platform won't honour `Cancel = true` from `Closed`, but the contract is preserved for cross-platform code).
- See the [platform notes on `RelayCommandAsync`](../Command/AsyncCommandCancellation.md#platform-specific-implementation-notes) for how `IsExecuting` bindings work with `x:Bind` on async commands.

### Avalonia example

```csharp
public class MainWindowViewModel : MainWindowViewModelBase
{
    protected override int ApplicationExitCode => 0;
}
```

```xml
<Window xmlns="https://github.com/avaloniaui"
        x:Class="MyApp.MainWindow"
        x:DataType="vm:MainWindowViewModel"
        WindowState="{Binding WindowState, Mode=TwoWay}">
    <Window.KeyBindings>
        ...
    </Window.KeyBindings>
</Window>
```

Wire `Loaded`, `Closing`, `KeyDown`, `KeyUp` from code-behind exactly like WPF (the event signature differs — `OnLoaded` takes `EventArgs` instead of `RoutedEventArgs`).

---

## 💬 Closing a dialog from its view model

A dialog's view model decides when the dialog is done: after a save, on Cancel, when a background
task finishes. `ViewModelDialogBase` lets it say so without a reference to the window: it implements
`IRequestClose`, and `RequestClose` raises its `CloseRequested` event.

```csharp
public sealed partial class EditCustomerViewModel : ViewModelDialogBase
{
    [RelayCommand]
    private async Task Save()
    {
        await repository.SaveAsync(customer);
        RequestClose(dialogResult: true);
    }

    [RelayCommand]
    private void Cancel()
        => RequestClose(dialogResult: false);
}
```

- `RequestClose(bool? dialogResult = null)` raises `CloseRequested` with a `CloseRequestedEventArgs`
  whose `DialogResult` is the value given. A non-null value is also stored in the view model's
  `DialogResult` property first.
- `null` closes without a result, for a window that is not a dialog.
- Any class can implement `IRequestClose` (one event) when it cannot derive from
  `ViewModelDialogBase`.

### WPF: `WindowCloser`

In WPF, `WindowCloser.Source` closes the window for you. Bind it to the window's view model:

```xml
<Window
    x:Class="MyApp.EditCustomerWindow"
    xmlns:mvvm="clr-namespace:Atc.XamlToolkit.Mvvm;assembly=Atc.XamlToolkit.Wpf"
    mvvm:WindowCloser.Source="{Binding}">
```

- A window shown with `ShowDialog()` gets the request's result, which `ShowDialog()` returns.
- A window shown with `Show()` just closes (setting `DialogResult` on it would throw).
- A request from a background thread is handled on the window's thread.
- A request before the window is shown (for example while the view model loads) is carried out once
  the window has loaded, so `ShowDialog()` returns its result at once.
- A request while the window is closing (for example from a `Closing` handler, also while it shows a
  message box) waits until the close is over, trying again about every 100 milliseconds. If a
  `Closing` handler cancelled the close, the window closes on the request then; if the close went
  ahead, a dialog returns the request's result. So a dialog that cancels `Closing` while work runs
  can request the close when the work ends.
- A request after the window closed is ignored.
- A `Closing` handler that cancels every close must not request one too: the window would try to
  close again about every 100 milliseconds.
- The window stops listening when `Source` changes and when it closes, so a view model that outlives
  its window does not keep the window alive.

### Avalonia: `WindowCloser`

In Avalonia, `WindowCloser.Source` closes the window too. Bind it to the window's view model:

```xml
<Window
    x:Class="MyApp.EditCustomerWindow"
    xmlns:mvvm="using:Atc.XamlToolkit.Mvvm"
    x:DataType="local:EditCustomerViewModel"
    mvvm:WindowCloser.Source="{Binding}">
```

In WPF and Avalonia, `xmlns:atcToolkit="https://github.com/atc-net/atc-xaml-toolkit/tree/main/schemas/xaml-toolkit"` maps `WindowCloser` as well, together with the behaviors and the value converters.

- The window closes with the request's result, which `ShowDialog<bool?>()` returns (`ShowDialog<bool>()`
  returns `false` for a request without a result). A window shown with `Show()` just closes.
- The close always runs on the UI thread, after the work queued before it, also for a request from the
  UI thread.
- A request before the window is shown is carried out once the window has opened: a window closed
  before it is shown cannot be shown any more.
- A request from a `Closing` handler is carried out after that close, so `Closing` is not raised inside
  itself. If a handler cancelled the close, the window closes on the request then, with the request's
  result; if the close went ahead, the request is dropped, and a dialog returns the result of that close.
- A request after the window closed is ignored.
- A `Closing` handler that cancels every close must not request one too: the window would try to close
  again and again.
- The window stops listening when `Source` changes and when it closes.

### WinUI: `WindowCloser.Attach`

A WinUI `Window` is not a `DependencyObject`, so it cannot carry an attached property. Attach the closer in
the window's code-behind, on the UI thread:

```csharp
public sealed partial class EditCustomerWindow : Window
{
    public EditCustomerWindow(EditCustomerViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        WindowCloser.Attach(this, viewModel);
    }

    public EditCustomerViewModel ViewModel { get; }
}
```

- A WinUI window has no dialog result: read the view model's `DialogResult` after the window closed.
- The close runs on the window's `DispatcherQueue`, after the work queued before it, also for a request
  from another thread.
- A request before the window is activated for the first time is carried out once it is.
- A request after the window closed is ignored.
- The closer stops when the window closes, and when the `IDisposable` that `Attach` returns is disposed.
- A `Closed` handler that keeps the window open (`args.Handled = true`) must run before the closer's, so
  attach the closer after adding it; otherwise the closer has already stopped.

The samples show a dialog closed from its view model on all three platforms
(`SampleControls/Mvvm/DialogClosing`).

---

## 🙋 Asking the view: `Interaction<TInput, TOutput>`

Sometimes a view model needs an answer that only the view can get: confirm a delete, pick a file, show a
dialog and wait for its result. `Interaction<TInput, TOutput>` lets it ask without a reference to the view.
The view model owns the interaction and awaits `HandleAsync`; the view registers the handler that answers.

```csharp
public sealed partial class OrdersViewModel : ViewModelBase
{
    public Interaction<string, bool> ConfirmDelete { get; } = new();

    public ObservableCollection<Order> Orders { get; } = [];

    [ObservableProperty]
    private Order? selectedOrder;

    [RelayCommand("Delete")]
    private async Task DeleteAsync()
    {
        if (SelectedOrder is { } order &&
            await ConfirmDelete.HandleAsync($"Delete the order {order.Number}?"))
        {
            Orders.Remove(order);
        }
    }
}
```

The view registers its handler when it loads, and disposes the registration when it unloads. In WPF:

```csharp
public partial class OrdersView
{
    private IDisposable? confirmDeleteRegistration;

    public OrdersView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        confirmDeleteRegistration?.Dispose();
        confirmDeleteRegistration = ((OrdersViewModel)DataContext).ConfirmDelete.RegisterHandler(
            question => MessageBox.Show(question, "Delete", MessageBoxButton.YesNo) == MessageBoxResult.Yes);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        confirmDeleteRegistration?.Dispose();
        confirmDeleteRegistration = null;
    }
}
```

In WinUI the handler shows a `ContentDialog` with the view's `XamlRoot` and awaits `ShowAsync()`. In Avalonia
it awaits a dialog window's `ShowDialog<T>(owner)`.

- `RegisterHandler` takes three kinds of handler: one that answers at once (`Func<TInput, TOutput>`), one that
  answers with a task (`Func<TInput, Task<TOutput>>`), and one that also takes the cancellation token given
  to `HandleAsync` (`Func<TInput, CancellationToken, Task<TOutput>>`). It returns the registration; disposing
  the registration removes the handler.
- The newest registration answers. Disposing it gives the turn back to the one registered before it. So a
  view that is created again can register before the old view unloads, and a dialog can take over an
  interaction while it is open.
- With no handler, `HandleAsync` fails with an `UnhandledInteractionException`, which is an
  `InvalidOperationException`. Its message names the interaction:
  `the interaction 'ConfirmDelete' (Interaction<String, Boolean>)`. The name is the one given to the
  constructor, or else the name of the property or field whose initializer creates the interaction. A view
  model that can do without an answer checks `HasHandler` first.
- A handler registered on the UI thread runs on the UI thread, also when the view model asks from a
  background thread: the request goes through the `SynchronizationContext` of the thread that registered.
  A handler registered without one, as in a unit test, runs on the calling thread.
- A token cancelled before the handler runs cancels the request. After that, the handler decides.
- A registration keeps its handler, and through it the view, alive as long as the view model. Dispose it
  when the view unloads or closes.

A unit test answers the question itself:

```csharp
[Fact]
public async Task Delete_WhenConfirmed_RemovesTheOrder()
{
    var order = new Order(1042);
    var viewModel = new OrdersViewModel { Orders = { order }, SelectedOrder = order };
    using var registration = viewModel.ConfirmDelete.RegisterHandler(_ => true);

    await viewModel.DeleteCommand.ExecuteAsync(parameter: null);

    Assert.Empty(viewModel.Orders);
}
```

For this use, an interaction is better than a messenger message with a callback
(`NotificationMessageAction<bool>`):

- It belongs to the view model that asks, not to every recipient of the message type.
- The answer can be awaited.
- A question nobody answers throws an exception instead of being silently ignored.

The samples ask the view to confirm a delete on all three platforms (`SampleControls/Mvvm/Interactions`).

---

## ✅ Form Validation with Data Annotations

The `ViewModelBase` class implements `INotifyDataErrorInfo`, providing built-in support for validation using **Data Annotation attributes** from `System.ComponentModel.DataAnnotations`.

### 🎯 Key Features

- ✅ **Automatic validation** using standard Data Annotation attributes (`Required`, `Range`, `EmailAddress`, etc.)
- ✅ **Real-time validation** on property changes
- ✅ **Validation on initialization** option
- ✅ **Built-in error tracking** via `INotifyDataErrorInfo`
- ✅ **Performance optimized** with validation metadata caching
- ✅ **Framework support** for WPF, WinUI, and Avalonia

### 📋 Available Validation Attributes

Common validation attributes you can use:

| Attribute | Description | Example |
|-----------|-------------|---------|
| `Required` | Property must have a value | `[Required(ErrorMessage = "Name is required")]` |
| `MinLength` | Minimum string length | `[MinLength(2, ErrorMessage = "At least 2 characters")]` |
| `MaxLength` | Maximum string length | `[MaxLength(50, ErrorMessage = "Max 50 characters")]` |
| `Range` | Value must be within range | `[Range(18, 120, ErrorMessage = "Age 18-120")]` |
| `EmailAddress` | Must be valid email format | `[EmailAddress(ErrorMessage = "Invalid email")]` |
| `Phone` | Must be valid phone format | `[Phone(ErrorMessage = "Invalid phone number")]` |
| `RegularExpression` | Must match regex pattern | `[RegularExpression(@"^\d{5}$")]` |
| `StringLength` | String length constraints | `[StringLength(100, MinimumLength = 5)]` |
| `Url` | Must be valid URL | `[Url(ErrorMessage = "Invalid URL")]` |
| `Compare` | Must match another property | `[Compare(nameof(Password))]` |
| `CreditCard` | Must be valid credit card | `[CreditCard(ErrorMessage = "Invalid card")]` |

To describe properties for a property grid or a settings page (display name, group, range, editor hint), see [Property metadata](../Metadata/Readme.md).

---

## 🖼️ WPF Validation Example

### WPF ViewModel Implementation

```csharp
using System.ComponentModel.DataAnnotations;
using System.Windows;
using Atc.XamlToolkit.Mvvm;

namespace MyApp.ViewModels;

public partial class PersonViewModel : ViewModelBase
{
    public PersonViewModel()
    {
        // Initialize validation system
        InitializeValidation(
            validateOnPropertyChanged: true,     // Validate as user types
            validateAllPropertiesOnInit: false); // Don't validate empty form
    }

    [ObservableProperty]
    [Required(ErrorMessage = "First name is required")]
    [MinLength(2, ErrorMessage = "First name must be at least 2 characters long")]
    [MaxLength(50, ErrorMessage = "First name cannot exceed 50 characters")]
    private string firstName = string.Empty;

    [ObservableProperty]
    [Required(ErrorMessage = "Last name is required")]
    [MinLength(2, ErrorMessage = "Last name must be at least 2 characters long")]
    [MaxLength(50, ErrorMessage = "Last name cannot exceed 50 characters")]
    private string? lastName;

    [ObservableProperty]
    [Required(ErrorMessage = "Age is required")]
    [Range(18, 120, ErrorMessage = "Age must be between 18 and 120")]
    private int? age;

    [ObservableProperty]
    [EmailAddress(ErrorMessage = "Please enter a valid email address")]
    private string? email;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save()
    {
        // Validate all properties before saving
        if (!ValidateAllProperties())
        {
            MessageBox.Show("Please fix validation errors before saving.", "Validation Error");
            return;
        }

        // Save logic here
        MessageBox.Show($"Saved: {FirstName} {LastName}", "Success");
    }

    private bool CanSave() => !HasErrors;
}
```

### WPF XAML View

```xml
<UserControl 
    x:Class="MyApp.Views.PersonView"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:vm="clr-namespace:MyApp.ViewModels">

    <UserControl.DataContext>
        <vm:PersonViewModel />
    </UserControl.DataContext>

    <UserControl.Resources>
        <!-- Validation Error Template -->
        <ControlTemplate x:Key="ValidationErrorTemplate">
            <DockPanel>
                <Border BorderBrush="Red" BorderThickness="2" CornerRadius="2">
                    <AdornedElementPlaceholder />
                </Border>
            </DockPanel>
        </ControlTemplate>

        <!-- TextBox Style with Validation -->
        <Style x:Key="ValidatedTextBox" TargetType="TextBox">
            <Setter Property="Validation.ErrorTemplate" 
                    Value="{StaticResource ValidationErrorTemplate}" />
            <Style.Triggers>
                <Trigger Property="Validation.HasError" Value="True">
                    <Setter Property="ToolTip">
                        <Setter.Value>
                            <Binding Path="(Validation.Errors).CurrentItem.ErrorContent" 
                                     RelativeSource="{RelativeSource Self}" />
                        </Setter.Value>
                    </Setter>
                </Trigger>
            </Style.Triggers>
        </Style>

        <!-- Error Display Template -->
        <DataTemplate x:Key="ValidationErrorTemplate" DataType="ValidationResult">
            <TextBlock Foreground="Red" Text="{Binding ErrorContent}" TextWrapping="Wrap" />
        </DataTemplate>

        <!-- Error ItemsControl Style -->
        <Style x:Key="ErrorDisplay" TargetType="ItemsControl">
            <Setter Property="Margin" Value="5,0,0,0" />
            <Setter Property="VerticalAlignment" Value="Center" />
            <Setter Property="ItemTemplate" Value="{StaticResource ValidationErrorTemplate}" />
        </Style>
    </UserControl.Resources>

    <Grid Margin="20">
        <Grid.ColumnDefinitions>
            <ColumnDefinition Width="120" />
            <ColumnDefinition Width="250" />
            <ColumnDefinition Width="*" />
        </Grid.ColumnDefinitions>
        <Grid.RowDefinitions>
            <RowDefinition Height="Auto" />
            <RowDefinition Height="10" />
            <RowDefinition Height="Auto" />
            <RowDefinition Height="10" />
            <RowDefinition Height="Auto" />
            <RowDefinition Height="10" />
            <RowDefinition Height="Auto" />
            <RowDefinition Height="20" />
            <RowDefinition Height="Auto" />
            <RowDefinition Height="10" />
            <RowDefinition Height="Auto" />
        </Grid.RowDefinitions>

        <!-- First Name -->
        <TextBlock Grid.Row="0" Grid.Column="0" VerticalAlignment="Center">
            First Name *
        </TextBlock>
        <TextBox x:Name="FirstNameTextBox" 
                 Grid.Row="0" Grid.Column="1"
                 Style="{StaticResource ValidatedTextBox}"
                 Text="{Binding FirstName, 
                                UpdateSourceTrigger=PropertyChanged, 
                                ValidatesOnNotifyDataErrors=True, 
                                NotifyOnValidationError=True}" />
        <ItemsControl Grid.Row="0" Grid.Column="2"
                      ItemsSource="{Binding ElementName=FirstNameTextBox, Path=(Validation.Errors)}"
                      Style="{StaticResource ErrorDisplay}" />

        <!-- Last Name -->
        <TextBlock Grid.Row="2" Grid.Column="0" VerticalAlignment="Center">
            Last Name *
        </TextBlock>
        <TextBox x:Name="LastNameTextBox" 
                 Grid.Row="2" Grid.Column="1"
                 Style="{StaticResource ValidatedTextBox}"
                 Text="{Binding LastName, 
                                UpdateSourceTrigger=PropertyChanged, 
                                ValidatesOnNotifyDataErrors=True, 
                                NotifyOnValidationError=True}" />
        <ItemsControl Grid.Row="2" Grid.Column="2"
                      ItemsSource="{Binding ElementName=LastNameTextBox, Path=(Validation.Errors)}"
                      Style="{StaticResource ErrorDisplay}" />

        <!-- Age -->
        <TextBlock Grid.Row="4" Grid.Column="0" VerticalAlignment="Center">
            Age *
        </TextBlock>
        <TextBox x:Name="AgeTextBox" 
                 Grid.Row="4" Grid.Column="1"
                 Style="{StaticResource ValidatedTextBox}"
                 Text="{Binding Age, 
                                UpdateSourceTrigger=PropertyChanged, 
                                ValidatesOnNotifyDataErrors=True, 
                                NotifyOnValidationError=True}" />
        <ItemsControl Grid.Row="4" Grid.Column="2"
                      ItemsSource="{Binding ElementName=AgeTextBox, Path=(Validation.Errors)}"
                      Style="{StaticResource ErrorDisplay}" />

        <!-- Email -->
        <TextBlock Grid.Row="6" Grid.Column="0" VerticalAlignment="Center">
            Email
        </TextBlock>
        <TextBox x:Name="EmailTextBox" 
                 Grid.Row="6" Grid.Column="1"
                 Style="{StaticResource ValidatedTextBox}"
                 Text="{Binding Email, 
                                UpdateSourceTrigger=PropertyChanged, 
                                ValidatesOnNotifyDataErrors=True, 
                                NotifyOnValidationError=True}" />
        <ItemsControl Grid.Row="6" Grid.Column="2"
                      ItemsSource="{Binding ElementName=EmailTextBox, Path=(Validation.Errors)}"
                      Style="{StaticResource ErrorDisplay}" />

        <!-- Validation Status -->
        <TextBlock Grid.Row="8" Grid.Column="0" Grid.ColumnSpan="3" Margin="0,0,0,5">
            <Run Text="Has Errors: " />
            <Run FontWeight="Bold" Text="{Binding HasErrors, Mode=OneWay}" />
        </TextBlock>

        <!-- Save Button -->
        <Button Grid.Row="10" Grid.Column="1"
                Padding="10,5"
                Command="{Binding SaveCommand}"
                Content="Save" />
    </Grid>
</UserControl>
```

**Key WPF Binding Properties:**

- `ValidatesOnNotifyDataErrors=True` - Enables `INotifyDataErrorInfo` validation
- `NotifyOnValidationError=True` - Notifies when validation errors occur
- `UpdateSourceTrigger=PropertyChanged` - Validates as user types
- `Validation.ErrorTemplate` - Custom visual for validation errors
- `Validation.Errors` - Collection of validation error messages

---

## 🪟 WinUI Validation Example

### WinUI ViewModel Implementation

```csharp
using System.ComponentModel.DataAnnotations;
using Atc.XamlToolkit.Mvvm;

namespace MyApp.ViewModels;

public partial class PersonViewModel : ViewModelBase
{
    public PersonViewModel()
    {
        InitializeValidation(
            validateOnPropertyChanged: true,
            validateAllPropertiesOnInit: false);
    }

    [ObservableProperty]
    [Required(ErrorMessage = "First name is required")]
    [MinLength(2, ErrorMessage = "First name must be at least 2 characters long")]
    [MaxLength(50, ErrorMessage = "First name cannot exceed 50 characters")]
    private string firstName = string.Empty;

    [ObservableProperty]
    [Required(ErrorMessage = "Last name is required")]
    [MinLength(2, ErrorMessage = "Last name must be at least 2 characters long")]
    [MaxLength(50, ErrorMessage = "Last name cannot exceed 50 characters")]
    private string? lastName;

    [ObservableProperty]
    [Required(ErrorMessage = "Age is required")]
    [Range(18, 120, ErrorMessage = "Age must be between 18 and 120")]
    private int? age;

    [ObservableProperty]
    [EmailAddress(ErrorMessage = "Please enter a valid email address")]
    private string? email;

    // Helper properties for error display in WinUI
    public string? FirstNameError => GetErrorsForProperty(nameof(FirstName));
    public string? LastNameError => GetErrorsForProperty(nameof(LastName));
    public string? AgeError => GetErrorsForProperty(nameof(Age));
    public string? EmailError => GetErrorsForProperty(nameof(Email));

    private string? GetErrorsForProperty(string propertyName)
    {
        var errors = GetErrors(propertyName).Cast<string>().ToList();
        return errors.Count > 0 ? string.Join(", ", errors) : null;
    }

    // x:Bind re-reads a property only when PropertyChanged names it, and a WinUI
    // command re-reads CanExecute only when it raises CanExecuteChanged.
    // Both are refreshed here whenever the validation errors change.
    protected override void OnErrorsChanged(string propertyName)
    {
        base.OnErrorsChanged(propertyName);

        RaisePropertyChanged(nameof(FirstNameError));
        RaisePropertyChanged(nameof(LastNameError));
        RaisePropertyChanged(nameof(AgeError));
        RaisePropertyChanged(nameof(EmailError));
        SaveAsyncCommand.RaiseCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        if (!ValidateAllProperties())
        {
            // Show validation error (implementation depends on your app)
            return;
        }

        // Save logic here
        await Task.CompletedTask;
    }

    private bool CanSave() => !HasErrors;
}
```

### WinUI XAML View

```xml
<UserControl
    x:Class="MyApp.Views.PersonView"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:atcToolkitValueConverters="using:Atc.XamlToolkit.ValueConverters"
    xmlns:vm="using:MyApp.ViewModels">

    <UserControl.Resources>
        <!-- x:Bind converts an int? to text, but not text back to an int? -->
        <atcToolkitValueConverters:NullableIntToStringValueConverter x:Key="NullableIntToStringConverter" />
    </UserControl.Resources>

    <Grid Margin="20" ColumnSpacing="10" RowSpacing="10">
        <Grid.ColumnDefinitions>
            <ColumnDefinition Width="120" />
            <ColumnDefinition Width="250" />
            <ColumnDefinition Width="*" />
        </Grid.ColumnDefinitions>
        <Grid.RowDefinitions>
            <RowDefinition Height="Auto" />
            <RowDefinition Height="Auto" />
            <RowDefinition Height="Auto" />
            <RowDefinition Height="Auto" />
            <RowDefinition Height="20" />
            <RowDefinition Height="Auto" />
            <RowDefinition Height="Auto" />
        </Grid.RowDefinitions>

        <!-- First Name -->
        <TextBlock Grid.Row="0" Grid.Column="0" VerticalAlignment="Center">
            First Name *
        </TextBlock>
        <TextBox Grid.Row="0" Grid.Column="1"
                 Text="{x:Bind ViewModel.FirstName, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}" />
        <TextBlock Grid.Row="0" Grid.Column="2"
                   Margin="5,0,0,0"
                   VerticalAlignment="Center"
                   Foreground="Red"
                   Text="{x:Bind ViewModel.FirstNameError, Mode=OneWay}"
                   TextWrapping="Wrap" />

        <!-- Last Name -->
        <TextBlock Grid.Row="1" Grid.Column="0" VerticalAlignment="Center">
            Last Name *
        </TextBlock>
        <TextBox Grid.Row="1" Grid.Column="1"
                 Text="{x:Bind ViewModel.LastName, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}" />
        <TextBlock Grid.Row="1" Grid.Column="2"
                   Margin="5,0,0,0"
                   VerticalAlignment="Center"
                   Foreground="Red"
                   Text="{x:Bind ViewModel.LastNameError, Mode=OneWay}"
                   TextWrapping="Wrap" />

        <!-- Age -->
        <TextBlock Grid.Row="2" Grid.Column="0" VerticalAlignment="Center">
            Age *
        </TextBlock>
        <TextBox Grid.Row="2" Grid.Column="1"
                 Text="{x:Bind ViewModel.Age, Converter={StaticResource NullableIntToStringConverter}, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}" />
        <TextBlock Grid.Row="2" Grid.Column="2"
                   Margin="5,0,0,0"
                   VerticalAlignment="Center"
                   Foreground="Red"
                   Text="{x:Bind ViewModel.AgeError, Mode=OneWay}"
                   TextWrapping="Wrap" />

        <!-- Email -->
        <TextBlock Grid.Row="3" Grid.Column="0" VerticalAlignment="Center">
            Email
        </TextBlock>
        <TextBox Grid.Row="3" Grid.Column="1"
                 Text="{x:Bind ViewModel.Email, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}" />
        <TextBlock Grid.Row="3" Grid.Column="2"
                   Margin="5,0,0,0"
                   VerticalAlignment="Center"
                   Foreground="Red"
                   Text="{x:Bind ViewModel.EmailError, Mode=OneWay}"
                   TextWrapping="Wrap" />

        <!-- Validation Status -->
        <TextBlock Grid.Row="5" Grid.Column="0" Grid.ColumnSpan="3">
            <Run Text="Has Errors: " />
            <Run FontWeight="Bold" Text="{x:Bind ViewModel.HasErrors, Mode=OneWay}" />
        </TextBlock>

        <!-- Save Button -->
        <Button Grid.Row="6" Grid.Column="1"
                Padding="10,5"
                Command="{x:Bind ViewModel.SaveAsyncCommand}"
                Content="Save" />
    </Grid>
</UserControl>
```

The code-behind exposes the view model to `x:Bind`:

```csharp
using Microsoft.UI.Xaml.Controls;
using MyApp.ViewModels;

namespace MyApp.Views;

public sealed partial class PersonView : UserControl
{
    public PersonView()
    {
        InitializeComponent();
    }

    public PersonViewModel ViewModel { get; } = new();
}
```

**WinUI Validation Notes:**

- WinUI uses `x:Bind` for compiled bindings (better performance)
- Helper properties (`FirstNameError`, etc.) provide error text for display
- Nothing in the toolkit raises `PropertyChanged` for the helper properties. The `OnErrorsChanged` override raises it, else the error texts never update
- The same override calls `SaveAsyncCommand.RaiseCanExecuteChanged()`, so the Save button follows `HasErrors`
- `UpdateSourceTrigger=PropertyChanged` enables real-time validation
- Error messages displayed in separate `TextBlock` elements

---

## 🌐 Avalonia Validation Example

### Avalonia ViewModel Implementation

```csharp
using System.ComponentModel.DataAnnotations;
using Atc.XamlToolkit.Mvvm;

namespace MyApp.ViewModels;

public partial class PersonViewModel : ViewModelBase
{
    public PersonViewModel()
    {
        InitializeValidation(
            validateOnPropertyChanged: true,
            validateAllPropertiesOnInit: false);
    }

    [ObservableProperty]
    [Required(ErrorMessage = "First name is required")]
    [MinLength(2, ErrorMessage = "First name must be at least 2 characters long")]
    [MaxLength(50, ErrorMessage = "First name cannot exceed 50 characters")]
    private string firstName = string.Empty;

    [ObservableProperty]
    [Required(ErrorMessage = "Last name is required")]
    [MinLength(2, ErrorMessage = "Last name must be at least 2 characters long")]
    [MaxLength(50, ErrorMessage = "Last name cannot exceed 50 characters")]
    private string? lastName;

    [ObservableProperty]
    [Required(ErrorMessage = "Age is required")]
    [Range(18, 120, ErrorMessage = "Age must be between 18 and 120")]
    private int? age;

    [ObservableProperty]
    [EmailAddress(ErrorMessage = "Please enter a valid email address")]
    private string? email;

    // An Avalonia command re-reads CanExecute only when it raises CanExecuteChanged,
    // so the Save button is refreshed here whenever the validation errors change.
    protected override void OnErrorsChanged(string propertyName)
    {
        base.OnErrorsChanged(propertyName);
        SaveAsyncCommand.RaiseCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        if (!ValidateAllProperties())
        {
            // Show validation error (implementation depends on your app)
            return;
        }

        // Save logic here
        await Task.CompletedTask;
    }

    private bool CanSave() => !HasErrors;
}
```

### Avalonia AXAML View

```xml
<UserControl 
    xmlns="https://github.com/avaloniaui"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:vm="clr-namespace:MyApp.ViewModels"
    x:Class="MyApp.Views.PersonView"
    x:DataType="vm:PersonViewModel">

    <UserControl.DataContext>
        <vm:PersonViewModel />
    </UserControl.DataContext>

    <Grid Margin="20" ColumnDefinitions="120,10,250" RowDefinitions="Auto,10,Auto,10,Auto,10,Auto,20,Auto,10,Auto">

        <!-- First Name -->
        <TextBlock Grid.Row="0" Grid.Column="0" VerticalAlignment="Center">
            First Name *
        </TextBlock>
        <TextBox Grid.Row="0" Grid.Column="2"
                 Text="{Binding FirstName}" />

        <!-- Last Name -->
        <TextBlock Grid.Row="2" Grid.Column="0" VerticalAlignment="Center">
            Last Name *
        </TextBlock>
        <TextBox Grid.Row="2" Grid.Column="2"
                 Text="{Binding LastName}" />

        <!-- Age -->
        <TextBlock Grid.Row="4" Grid.Column="0" VerticalAlignment="Center">
            Age *
        </TextBlock>
        <TextBox Grid.Row="4" Grid.Column="2"
                 Text="{Binding Age}" />

        <!-- Email -->
        <TextBlock Grid.Row="6" Grid.Column="0" VerticalAlignment="Center">
            Email
        </TextBlock>
        <TextBox Grid.Row="6" Grid.Column="2"
                 Text="{Binding Email}" />

        <!-- Validation Status -->
        <TextBlock Grid.Row="8" Grid.Column="0" Grid.ColumnSpan="3">
            <Run Text="Has Errors: " />
            <Run FontWeight="Bold" Text="{Binding HasErrors, Mode=OneWay}" />
        </TextBlock>

        <!-- Save Button -->
        <Button Grid.Row="10" Grid.Column="2"
                Padding="10,5"
                Command="{Binding SaveAsyncCommand}"
                Content="Save" />
    </Grid>
</UserControl>
```

**Avalonia Validation Notes:**

- Avalonia automatically supports `INotifyDataErrorInfo` validation
- Bindings automatically display validation errors
- Use `x:DataType` for compiled bindings (better performance)
- Visual error indicators appear automatically on controls with errors
- The `OnErrorsChanged` override refreshes the Save button; an Avalonia command does not re-read `CanExecute` on its own

---

## ⚙️ Validation Methods

### InitializeValidation

Configure validation behavior in your ViewModel constructor:

```csharp
public PersonViewModel()
{
    InitializeValidation(
        validateOnPropertyChanged: true,     // Validate each property as it changes
        validateAllPropertiesOnInit: false); // Don't validate empty form on load
}
```

**Parameters:**

- `validateOnPropertyChanged` - If `true`, validates properties automatically when they change
- `validateAllPropertiesOnInit` - If `true`, validates all properties immediately after initialization

### ValidateProperty

Manually validate a specific property:

```csharp
protected bool ValidateProperty(object? value, [CallerMemberName] string? propertyName = null)
```

**Example:**

```csharp
public string Email
{
    get => email;
    set
    {
        email = value;
        ValidateProperty(value);  // Manually trigger validation
        RaisePropertyChanged();
    }
}
```

### ValidateAllProperties

Validate all properties at once (useful before saving):

```csharp
protected bool ValidateAllProperties()
```

**Example:**

```csharp
[RelayCommand]
private void Save()
{
    if (!ValidateAllProperties())
    {
        MessageBox.Show("Please fix all validation errors.");
        return;
    }
    
    // Proceed with save
}
```

### INotifyDataErrorInfo Properties

`ViewModelBase` implements these properties:

```csharp
public bool HasErrors { get; }  // True if any validation errors exist
public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;
public IEnumerable GetErrors(string? propertyName);  // Get errors for a property
```

### OnErrorsChanged

`OnErrorsChanged(string propertyName)` is called each time the errors of a property change. `ValidateAllProperties()` and `ClearAllErrors()` call it with the name of each property whose errors changed (an error that went included), then once with `string.Empty` for the object's errors as a whole: a binding asks a view model for its property's errors again only when the event names that property, as an empty name means the object's own errors. It raises `ErrorsChanged`, and `PropertyChanged` for `HasErrors` when that value changes. It raises nothing for other properties.

Override it to refresh what depends on the errors:

```csharp
protected override void OnErrorsChanged(string propertyName)
{
    base.OnErrorsChanged(propertyName);

    // A command whose CanExecute reads HasErrors
    SaveCommand.RaiseCanExecuteChanged();

    // A property computed from GetErrors(...), for x:Bind in WinUI
    RaisePropertyChanged(nameof(FirstNameError));
}
```

**When is `CanExecute` read again?**

- **WPF:** the commands hook `CommandManager.RequerySuggested`, so WPF re-reads `CanExecute` after user input, such as typing or a focus change. A change made from code, for example when an `await` completes, is not seen until the next input or a call to `RaiseCanExecuteChanged()`.
- **WinUI and Avalonia:** `CanExecute` is read again only when the command raises `CanExecuteChanged`: through `DependentCommandNames`, `[NotifyCanExecuteChangedFor]`, or a call to `RaiseCanExecuteChanged()`.

So a `CanSave() => !HasErrors` method needs the `OnErrorsChanged` override above on WinUI and Avalonia.

---

## 💡 Validation Best Practices

### ✅ Do's

- ✅ **Use Data Annotations** for simple validation rules
- ✅ **Provide clear error messages** to guide users
- ✅ **Validate on property change** for immediate feedback
- ✅ **Check `HasErrors` before saving** to prevent invalid data
- ✅ **Call `ValidateAllProperties()`** before form submission
- ✅ **Use `CanExecute` with `HasErrors`** to enable/disable save buttons, and call `RaiseCanExecuteChanged()` from [`OnErrorsChanged`](#onerrorschanged)

### ❌ Don'ts

- ❌ Don't validate empty forms on initialization (users haven't started yet)
- ❌ Don't forget to call `InitializeValidation()` in constructor
- ❌ Don't use manual validation when Data Annotations work
- ❌ Don't ignore `HasErrors` when saving data

### 📝 Example: Complete Validation Workflow

```csharp
public partial class CustomerViewModel : ViewModelBase
{
    public CustomerViewModel()
    {
        // 1. Initialize validation
        InitializeValidation(
            validateOnPropertyChanged: true,
            validateAllPropertiesOnInit: false);
    }

    // 2. Add validation attributes
    [ObservableProperty]
    [Required(ErrorMessage = "Customer name is required")]
    [MinLength(3, ErrorMessage = "Name must be at least 3 characters")]
    private string customerName = string.Empty;

    [ObservableProperty]
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email format")]
    private string email = string.Empty;

    [ObservableProperty]
    [Range(1, 150, ErrorMessage = "Age must be between 1 and 150")]
    private int age;

    // 3. Use HasErrors for command CanExecute, and refresh it when the errors change
    protected override void OnErrorsChanged(string propertyName)
    {
        base.OnErrorsChanged(propertyName);
        SaveAsyncCommand.RaiseCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        // 4. Final validation check before save
        if (!ValidateAllProperties())
        {
            return;
        }

        // 5. Save valid data
        await _repository.SaveCustomerAsync(new Customer
        {
            Name = CustomerName,
            Email = Email,
            Age = Age
        });
    }

    private bool CanSave() => !HasErrors;
}
```

---

### 🚀 Getting started using `ViewModelBase`

Below is a simple example demonstrating how to create a ViewModel using `ViewModelBase`:

```csharp
public class MyViewModel : ViewModelBase
{
    private IRelayCommandAsync? saveCommand;

    public IRelayCommandAsync SaveCommand => saveCommand ??= new RelayCommandAsync(SaveCommandHandler, CanSaveCommandHandler);

    private string myProperty;

    public string MyProperty
    {
        get => myProperty;
        set
        {
            if (myProperty == value)
            {
                return;
            }

            myProperty = value;
            RaisePropertyChanged();
        }
    }

    private Task SaveCommandHandler()
    {
        return Task.CompletedTask;
    }

    public bool CanSaveCommandHandler()
    {
        return true;
    }
}
```
