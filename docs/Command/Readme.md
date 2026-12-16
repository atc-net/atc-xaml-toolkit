# 🎮 Commands

`Atc.XamlToolkit` ships four ICommand implementations — sync and async, with and without a typed parameter — plus the `[RelayCommand]` source generator that wraps them in zero-boilerplate properties on your `ViewModelBase`-derived view model. This page is the entry point. For deep-dives, jump to:

- [Async cancellation, `AutoSetIsBusy`, error handlers, and `IsExecuting` bindings](AsyncCommandCancellation.md)
- [Error handling for async commands — `IErrorHandler`](ErrorHandling.md)
- [Source-generated `[RelayCommand]` recipe](../SourceGenerators/ViewModel.md)

## Pick the right command

| Command | Use when | Source |
|---|---|---|
| `RelayCommand` | Fire-and-forget action, no parameter | `Action execute, Func<bool>? canExecute` |
| `RelayCommand<T>` | Action with a typed parameter (e.g., from `CommandParameter`) | `Action<T> execute, Func<T, bool>? canExecute` |
| `RelayCommandAsync` | `async Task` work, no parameter, optional `CancellationToken` overload | `Func<Task> execute` or `Func<CancellationToken, Task> execute` |
| `RelayCommandAsync<T>` | `async Task` work with a typed parameter | `Func<T, Task>` or `Func<T, CancellationToken, Task>` |

All four are available on every platform package (WPF / WinUI / Avalonia); their public API is identical. WinUI's async variants additionally marshal `PropertyChanged(IsExecuting)` to the UI thread (see [Platform-specific implementation notes](AsyncCommandCancellation.md#platform-specific-implementation-notes)). When `CanExecute` is read again differs per platform: see [When `CanExecute` is re-read](#when-canexecute-is-re-read). A library without a platform package gets the portable versions of the four from the core package: see [View models in a library without a platform package](#view-models-in-a-library-without-a-platform-package).

### The command interfaces

```text
ICommand
└── IRelayCommand                      RaiseCanExecuteChanged()
    ├── IRelayCommand<in T>
    │   └── IRelayCommandAsync<in T>   ExecuteAsync(T)
    └── IRelayCommandAsync             IsExecuting, ExecuteAsync(object?), Cancel(), Dispose(),
        │                              CanBeCanceled, IsCancellationRequested, CancelCommand
        └── IRelayCommandAsync<in T>
```

So a `List<IRelayCommand>` holds every command, and an `IRelayCommandAsync` every async command, generic or not. Through `IRelayCommandAsync`, a generic command converts the parameter of `ExecuteAsync(object?)` the way `Execute` does, and throws when it cannot: `ArgumentException` for a value of another type, `FormatException` or `OverflowException` for text that is not a value of the type. `T` is contravariant: a command for `object` can be used where an `IRelayCommand<string>` is expected.

## Quick recipes

### Sync command with `CanExecute`

```csharp
public partial class CustomerViewModel : ViewModelBase
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string? customerName;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save()
    {
        // …persist…
    }

    private bool CanSave() => !string.IsNullOrWhiteSpace(CustomerName);
}
```

The generator emits `public IRelayCommand SaveCommand`. `[NotifyCanExecuteChangedFor(nameof(SaveCommand))]` makes the generated `CustomerName` setter call `SaveCommand.RaiseCanExecuteChanged()`, so the button reads `CanSave` again on every platform. The generator does not look inside `CanSave`: without the attribute (or `DependentCommandNames`), nothing tells the button that `CanSave` may have changed. See [When `CanExecute` is re-read](#when-canexecute-is-re-read).

### Typed-parameter command

```csharp
[RelayCommand]
private void Delete(Customer customer)
{
    Customers.Remove(customer);
}
```

```xml
<Button Content="Delete"
        Command="{Binding DeleteCommand}"
        CommandParameter="{Binding}" />
```

The toolkit converts the `object?` parameter from the binding to `T` via `IConvertible` when possible. Conversion failures (overflow, wrong type, bad format) are caught — the command becomes a no-op rather than throwing — and async commands additionally route the conversion exception through the registered `IErrorHandler`.

Text is converted with the invariant culture, as XAML literals are (`CommandParameter="1.5"` is 1.5 on every machine). Enum and nullable value types are supported (`"Edit"` for a `RelayCommand<Mode>`, `"5"` for a `RelayCommand<int?>`). Text for `Guid`, `TimeSpan`, `Uri`, `DateTimeOffset` and other types with a `TypeConverter` that reads text is converted by that converter (`CommandParameter="7f2c1e0a-3b4d-4c5e-8f60-718293a4b5c6"` for a `[RelayCommand] void Open(Guid id)`). `CanExecute` converts the parameter the same way as `Execute`. A parameter of another type that cannot be converted to `T` is ignored.

**Null pass-through.** When the binding evaluates to `null` and `T` is a reference type, the toolkit invokes your delegate with `null`. The .NET runtime cannot distinguish `Customer` from `Customer?` (both resolve to the same `Type`), so the toolkit can't conditionally skip execution based on declared nullability — guard the parameter inside your delegate if `null` is unsafe. When `T` is a value type, a null parameter is replaced with `default(T)`.

### Async command with `IsBusy` + cancellation

```csharp
[RelayCommand(AutoSetIsBusy = true, SupportsCancellation = true)]
private async Task LoadAsync(CancellationToken cancellationToken)
{
    var data = await api.GetAsync(cancellationToken);
    Items = data;
}
```

The generator emits `LoadAsyncCommand`, `LoadAsyncCancelCommand`, and `CancelLoadAsync()`: the command name keeps the `Async` of the method name (see [Generated command names](../SourceGenerators/ViewModel.md#-generated-command-names)). `LoadAsyncCancelCommand` is the command's own `CancelCommand`, which can execute only while a run can be cancelled (`CanBeCanceled`), so a Cancel button bound to it is disabled when nothing runs. The body is wrapped in a `try`/`finally` that marshals `IsBusy = true/false` onto the UI dispatcher. See [Async cancellation](AsyncCommandCancellation.md) for the full story.

### Manual command (no source generator)

```csharp
public class MyViewModel : ViewModelBase
{
    public IRelayCommand SaveCommand { get; }

    public MyViewModel()
    {
        SaveCommand = new RelayCommand(SaveCore, () => !HasErrors);

        // HasErrors is not a generated property: tell the command when it may have changed.
        ErrorsChanged += (_, _) => SaveCommand.RaiseCanExecuteChanged();
    }

    private void SaveCore() { … }
}
```

Use this when you can't use the generator (e.g., a non-partial class, a base type that isn't `ViewModelBase`, or commands constructed at runtime from a factory).

## When `CanExecute` is re-read

A button calls `CanExecute` again only when the command raises `CanExecuteChanged`. What raises it depends on the platform:

| Platform | What raises `CanExecuteChanged` |
|---|---|
| WPF | The commands hook `CommandManager.RequerySuggested`. WPF raises it after keyboard and mouse input and focus changes, and when code calls `CommandManager.InvalidateRequerySuggested()`. A value set from code (a timer, an `await` that completes, a message) is not re-read until the next input. |
| WinUI, Avalonia | Only a call to `RaiseCanExecuteChanged()` on that command. |
| The portable commands, on any platform | Only a call to `RaiseCanExecuteChanged()` on that command. See [View models in a library without a platform package](#view-models-in-a-library-without-a-platform-package). |

On all three platforms an async command also raises it when it starts and when it ends, so its button is disabled while it runs.

There are three ways to call `RaiseCanExecuteChanged()`:

- `[NotifyCanExecuteChangedFor(nameof(SaveCommand))]` on an `[ObservableProperty]` field.
- `DependentCommandNames = [nameof(SaveCommand)]` on `[ObservableProperty]`.
- A direct call, when the state that `CanExecute` reads is not a generated property:

```csharp
public partial class ConnectionViewModel : ViewModelBase
{
    private bool isConnected;

    [RelayCommand(CanExecute = nameof(CanSend))]
    private void Send()
    {
        // …send…
    }

    private bool CanSend() => isConnected;

    public void OnConnectionChanged(bool connected)
    {
        isConnected = connected;
        SendCommand.RaiseCanExecuteChanged();
    }
}
```

On WPF, `RaiseCanExecuteChanged()` raises the `CanExecuteChanged` handlers of this command only, and not the requery of every command in the window that `CommandManager.InvalidateRequerySuggested()` is. Each handler is raised on the thread it was added on, at `Background` priority as WPF's own requery is, and calls that come before the dispatcher runs it make one raise. WPF's automatic requery after input still reaches every command.

`RaiseCanExecuteChanged()` can be called from any thread, on all three platforms. A call from another thread, such as a background callback, a `[NotifyCanExecuteChangedFor]` property set there, or the end of an async command awaited on a worker, is queued to the dispatcher of the thread the button subscribed on, normally the UI thread, and the button is updated there. On the UI thread itself, WinUI and Avalonia raise the event before the call returns; WPF raises it a moment later, at `Background` priority.

Write the same calls for all three platforms. Code that works on WPF only because the next mouse click re-reads every command does not work on WinUI or Avalonia.

## View models in a library without a platform package

A view-model library shared by a WPF and an Avalonia application references `Atc.XamlToolkit` and no platform package:

```text
MyApp.ViewModels   net10.0, references Atc.XamlToolkit
MyApp.Wpf          references MyApp.ViewModels and Atc.XamlToolkit.Wpf
MyApp.Avalonia     references MyApp.ViewModels and Atc.XamlToolkit.Avalonia
```

The core package has its own four commands for it: `PortableRelayCommand`, `PortableRelayCommand<T>`, `PortableRelayCommandAsync` and `PortableRelayCommandAsync<T>`, with the same constructors as the platform commands. `[RelayCommand]` creates them there by itself. The properties stay typed as `IRelayCommand` and `IRelayCommandAsync`, so the WPF, WinUI or Avalonia view binds to them as to any command:

```csharp
// MyApp.ViewModels: no reference to a UI framework
public partial class OrderViewModel : ViewModelBase
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string name = string.Empty;

    [RelayCommand(CanExecute = nameof(CanSave), AutoSetIsBusy = true)]
    private Task Save() => Task.Delay(500);

    private bool CanSave() => Name.Length > 0;
}
```

How they differ from the commands of a platform package:

- `CanExecuteChanged` is raised on the `SynchronizationContext` of the thread that subscribed: at once on that thread, queued from another. WPF, WinUI and Avalonia each install one on the UI thread, so a button is updated on its own thread.
- `CanExecute` is read again only when the command raises `CanExecuteChanged`: on `RaiseCanExecuteChanged()`, through `[NotifyCanExecuteChangedFor]`, and when an async command starts and ends. WPF's requery after input does not reach them.
- `AutoSetIsBusy` sets `IsBusy` on the thread the command started on: the generated code awaits the method on the `SynchronizationContext` captured when the command started, the UI thread's for a command that a button started. A view model with an `IUiDispatcher` member sets it through that member, as on every platform.
- On WinUI, `{x:Bind ViewModel.SaveCommand.IsExecuting, Mode=OneWay}` is not updated, as the library cannot know that `x:Bind` binds it. Bind `IsBusy` with `AutoSetIsBusy`, or use `{Binding}`.

A project that references a platform package gets that package's commands, as before. The portable commands can also be created by hand in any project.

## Error handling

The two async commands, `RelayCommandAsync` and `RelayCommandAsync<T>`, accept an optional `IErrorHandler errorHandler`; one without it uses `CommandErrorHandler.Default` when that is set, as the commands `[RelayCommand]` generates do. The sync commands take none:

```csharp
public class LogErrorHandler : IErrorHandler
{
    public void HandleError(Exception ex) => Log.Error(ex, "Command failed");
}

public MyViewModel()
{
    SaveCommand = new RelayCommandAsync(SaveAsync, errorHandler: new LogErrorHandler());
}
```

When an async command runs through `Execute` (a button, a key binding), exceptions thrown by the `execute` delegate **and** parameter-conversion failures are routed to `HandleError`. `await command.ExecuteAsync(...)` never calls the handler: the exception goes to the code that awaits. Sync commands have no handler: a parameter that cannot be converted makes the command do nothing, and an exception from your `execute` delegate goes to the caller (for a button, the UI thread's unhandled-exception event). Wrap the body in your own try/catch if you need to catch it.

See **[ErrorHandling.md](ErrorHandling.md)** for the full contract: when handlers fire (and when they don't — `OperationCanceledException` is silently swallowed), implementation patterns (logger / toast / view-model-wide), and the anti-patterns that turn a useful diagnostic hook into a process-killer.

## Cross-references

- [Async cancellation — full guide](AsyncCommandCancellation.md)
- [Source-generated `[RelayCommand]`](../SourceGenerators/ViewModel.md)
- [`MainWindowViewModelBase.ApplicationExitCommand`](../Mvvm/Readme.md#-mainwindowviewmodelbase) — example of binding a built-in command.
- [`EventToCommandBehavior`](../Behaviors/EventToCommandBehavior.md) — invoke a command from any event, not just buttons.
