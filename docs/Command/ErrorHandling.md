# 🛟 Error handling for async commands — `IErrorHandler`

`IErrorHandler` is the toolkit's hook for catching exceptions that escape the body of a `RelayCommandAsync` or `RelayCommandAsync<T>`. Bind one in at construction time and your command body gets a quiet, predictable failure path: when the command runs through `ICommand.Execute` (a button, a key binding), the exception lands at `HandleError(Exception)` instead of escaping to the UI thread and ending the process.

## The interface

```csharp
namespace Atc.XamlToolkit.Command;

public interface IErrorHandler
{
    void HandleError(Exception ex);
}
```

One method. The implementation chooses what to do with the exception — log, telemetry, user-facing toast, fail-fast in dev — and returns. Whatever you do, **return promptly**: `HandleError` runs on the thread that called `Execute`, through that thread's synchronization context. For a button that is the UI thread, so a long block here stalls the UI.

## Where it wires in

Pass an `IErrorHandler` to the `RelayCommandAsync` / `RelayCommandAsync<T>` constructors:

```csharp
public class CustomerViewModel : ViewModelBase
{
    private readonly IErrorHandler errorHandler;

    public IRelayCommandAsync SaveCommand { get; }

    public CustomerViewModel(IErrorHandler errorHandler)
    {
        this.errorHandler = errorHandler;

        SaveCommand = new RelayCommandAsync(
            SaveAsync,
            errorHandler: errorHandler);
    }

    private async Task SaveAsync()
    {
        // …work that may throw…
    }
}
```

Generated commands (the `[RelayCommand]` attribute) take no `IErrorHandler` from the attribute. Their exceptions go to `CommandErrorHandler.Default` (see [A default for the whole application](#a-default-for-the-whole-application)); for per-command error routing, create the `RelayCommandAsync` yourself.

## Async-only — and that's deliberate

The `try/catch (Exception ex) when ((errorHandler ?? CommandErrorHandler.Default) is { } handler)` block lives in `RelayCommandAsyncBase.Execute(object?)` (and `RelayCommandAsyncBase<T>.Execute(object?)`), the `ICommand` method that a button calls — **only async commands route exceptions through `HandleError`**. `ExecuteAsync` has no catch (see [`ExecuteAsync` never calls the handler](#executeasync-never-calls-the-handler)). Synchronous `RelayCommand` / `RelayCommand<T>` take no handler and let exceptions propagate to the caller. For a button that is the UI thread, so the exception reaches the app's unhandled-exception event.

Why the asymmetry?

- A sync command's exception is on the UI dispatcher anyway. A handler is rarely useful — wrap your `execute` body in a try/catch yourself if you want one.
- `ICommand.Execute` returns `void`, so an async command runs its work in an `async void` method. An exception that leaves an `async void` method is raised on the caller's synchronization context: on the UI thread it reaches the app's unhandled-exception event (for example `Application.DispatcherUnhandledException` on WPF or `Application.UnhandledException` on WinUI), and if nothing handles it there, the process ends. The handler is the interception point before that.

If you genuinely need a sync error sink: don't try to retrofit one through `IErrorHandler`. Use a delegating wrapper around your sync action.

## Four behaviours you should know

### `OperationCanceledException` is silently swallowed

```csharp
catch (OperationCanceledException)
{
    // Cancellation is expected and not an error - just complete silently
}
catch (Exception ex) when (errorHandler is not null)
{
    errorHandler.HandleError(ex);
}
```

The `OperationCanceledException` catch in `Execute` sits **before** the handler catch. Cancellation never reaches `HandleError`. This is intentional — when a `CancellationToken` is triggered (typically because the user clicked Cancel on a `[RelayCommand(SupportsCancellation = true)]` command), the cancellation is the success path, not an error. If you want cancellation visibility, instrument the cancellation site (the `Cancel{Command}()` method, or the post-cancel cleanup) — not the error handler.

### Parameter-conversion failures **are** routed

When you bind `CommandParameter="abc"` to a typed `IRelayCommandAsync<int>`, the toolkit tries to `Convert.ChangeType` the string (for a type such as `Guid` or `TimeSpan`, its `TypeConverter`). On failure (`InvalidCastException`, `FormatException`, `OverflowException`) it routes the conversion exception through your handler:

```csharp
public IRelayCommandAsync<int> ParseCommand { get; }

ParseCommand = new RelayCommandAsync<int>(
    ParseAsync,
    errorHandler: errorHandler);

// In XAML:
// <Button Command="{Binding ParseCommand}" CommandParameter="not-an-int" />
// → errorHandler.HandleError(FormatException) is called.
```

Without an error handler and without `CommandErrorHandler.Default`, the conversion failure becomes a no-op (the command silently doesn't run). With one, you get the diagnostic.

### Without a handler, the exception escapes

The `when` filter takes the command's handler, else `CommandErrorHandler.Default`. When there is neither, the catch doesn't engage. The exception leaves `Execute`, which is `async void`, and is raised on the caller's synchronization context. For a button that is the UI thread's unhandled-exception event; if nothing handles it there, the process ends. A parameter that cannot be converted is the exception: without a handler, the command does nothing.

### `ExecuteAsync` never calls the handler

`ExecuteAsync` has no catch. `await command.ExecuteAsync(...)` hands every exception, also `OperationCanceledException`, to the code that awaits; `HandleError` is not called.

This is what you want in a unit test: await `ExecuteAsync` and assert on the exception. A recording handler sees nothing on that path. To test the handler path, call `Execute(...)` instead. It returns at the first `await` that does not complete at once, so wait until the command has finished (`IsExecuting` is `false` again) before you check the handler.

## Patterns

### Logger-backed handler

The simplest and most common shape:

```csharp
public sealed class LogErrorHandler(ILogger<LogErrorHandler> logger) : IErrorHandler
{
    public void HandleError(Exception ex)
        => logger.LogError(ex, "Async command failed: {Message}", ex.Message);
}
```

Register once in DI, inject into every view-model that owns async commands.

### User-facing toast / dialog

If you want to surface errors to the user, keep the handler short and don't block in it. `HandleError` runs on the thread that called `Execute`: the UI thread for a button, but a pool thread when code calls `Execute` from one. A handler that can be used from both marshals to the UI thread through `IUiDispatcher`:

```csharp
using Atc.XamlToolkit.Command;
using Atc.XamlToolkit.Threading;

public sealed class ToastErrorHandler(IUiDispatcher uiDispatcher, IToastService toasts) : IErrorHandler
{
    public void HandleError(Exception ex)
        => uiDispatcher.Post(() => toasts.Error(ex.Message));
}
```

`IUiDispatcher` has an implementation for each platform (`WpfUiDispatcher`, `WinUiDispatcher`, `AvaloniaUiDispatcher`), so the handler is the same code on each. `Post` queues the work and returns at once. See [UI dispatcher](../Threading/Readme.md); for the platform `Dispatcher` extension methods, see [Dispatcher extensions](../Threading/Readme.md#-dispatcher-extensions).

### View-model-wide handler

When several commands inside one view-model share the same handling (most cases), expose it as an injected dependency and pass the same instance to every command:

```csharp
public partial class CustomerViewModel : ViewModelBase
{
    private readonly IErrorHandler errorHandler;

    public IRelayCommandAsync SaveCommand { get; }
    public IRelayCommandAsync DeleteCommand { get; }

    public CustomerViewModel(IErrorHandler errorHandler)
    {
        this.errorHandler = errorHandler;

        SaveCommand = new RelayCommandAsync(SaveAsync, errorHandler: errorHandler);
        DeleteCommand = new RelayCommandAsync(DeleteAsync, errorHandler: errorHandler);
    }
}
```

### A default for the whole application

`CommandErrorHandler.Default` receives the exceptions of every async command that was given no handler, which includes the commands `[RelayCommand]` generates. Set it once, when the application starts, for example to the logger-backed handler above:

```csharp
// App startup, after the host is built
CommandErrorHandler.Default = new LogErrorHandler(host.Services.GetRequiredService<ILogger<LogErrorHandler>>());
```

- A command reads it when an exception has to be handled, so commands created before it was set use it too.
- A command's own handler comes first: the default is not called for it.
- It is the same for the whole process. Tests that set it must not run in parallel with other command tests, and should set it back to `null`.
- It is for async commands only. A UI dispatcher reports the exceptions of `Post` to the handler given to its constructor.

## What not to do

| Anti-pattern | Why |
|---|---|
| Rethrow inside `HandleError` | The toolkit's catch was the last line of defense — rethrowing leaves the `async void` `Execute` and reaches the app's unhandled-exception event. If nothing handles it there, the process ends. |
| Block the calling thread | `HandleError` runs on the thread that called `Execute`, for a button the UI thread. A blocking call (`Thread.Sleep`, `.Result`, `.Wait()`) stalls the UI. Use async-throughout — but `HandleError` itself is `void`, so you can't `await` inside it. Marshal asynchronously to a background queue if you need long work. |
| Show a dialog from a thread that is not the UI thread | When code calls `Execute` from a pool thread, `HandleError` runs there. UI objects belong to the UI thread: `ContentDialog.ShowAsync` on WinUI throws `RPC_E_WRONG_THREAD`, and WPF and Avalonia controls throw `InvalidOperationException`. Marshal through `IUiDispatcher` first. |
| Treat `OperationCanceledException` as an error | It never reaches the handler — the catch order in `Execute` filters it out. Don't write defensive code that re-checks. |
| Use `IErrorHandler` for **sync** commands | Sync commands don't route to the handler. Wrap your sync `execute` in a try/catch if you need one. |
| Catch all and discard | Even `Debug.WriteLine` is better than `catch { }`. Silent failures are diagnosis-hostile. |

## Composition notes

### With `AutoSetIsBusy = true`

`AutoSetIsBusy` is an option of the generated commands, and generated commands take no handler (see above). The generator puts `IsBusy = true; try { … } finally { IsBusy = false; }` inside the delegate it passes to `RelayCommandAsync`. So the `finally` runs first, and the exception leaves the delegate after `IsBusy` is `false` again. With no handler, it then escapes `Execute`:

```
[user clicks Save]
→ IsBusy = true
→ SaveAsync() throws
→ IsBusy = false (generated finally)
→ the exception leaves Execute (no handler on a generated command)
```

A manual `RelayCommandAsync` with a handler and its own `try`/`finally` around the body behaves the same way: the `finally` runs, then `HandleError`. By the time `HandleError` is called, `IsBusy` is already `false`.

### With `SupportsCancellation = true`

Cancellation does not reach the handler (see above). The cancel command's `CanExecute` and the busy-state lifecycle compose normally.

### With `AsyncCommandCancellation` patterns

The full async cancellation guide ([AsyncCommandCancellation.md](AsyncCommandCancellation.md)) shows one example that wires `errorHandler:` on the `RelayCommandAsync` constructor in the same shape as above: [With CanExecute and Error Handling](AsyncCommandCancellation.md#with-canexecute-and-error-handling).

## Cross-references

- [`IErrorHandler` source](../../src/Atc.XamlToolkit/Command/IErrorHandler.cs)
- [`RelayCommandAsyncBase.Execute`](../../src/Atc.XamlToolkit/Command/RelayCommandAsyncBase.cs) — the actual try/catch site
- [Async cancellation — full guide](AsyncCommandCancellation.md)
- [Commands overview](Readme.md)
- [Source-generated `[RelayCommand]`](../SourceGenerators/ViewModel.md)
