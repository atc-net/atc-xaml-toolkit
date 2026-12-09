# 🧵 UI dispatcher

A view model that loads data in the background has to update its bound properties and collections on the UI thread. `IUiDispatcher` does that without the view model referring to a platform's dispatcher. The view model takes it in its constructor, so it runs in unit tests and in WPF, WinUI and Avalonia alike.

| Type | Package | Use |
|------|---------|-----|
| `IUiDispatcher` | `Atc.XamlToolkit` | What a view model takes in its constructor |
| `UiDispatcherPriority` | `Atc.XamlToolkit` | `Low`, `Normal` or `High` |
| `InlineUiDispatcher` | `Atc.XamlToolkit` | Runs everything on the calling thread: for unit tests, and code without a UI |
| `WpfUiDispatcher` | `Atc.XamlToolkit.Wpf` | The WPF application's `Dispatcher` |
| `WinUiDispatcher` | `Atc.XamlToolkit.WinUI` | The UI thread's `DispatcherQueue` |
| `AvaloniaUiDispatcher` | `Atc.XamlToolkit.Avalonia` | `Dispatcher.UIThread` |

All of them are in the `Atc.XamlToolkit.Threading` namespace.

## 🧭 The interface

| Member | What it does |
|--------|--------------|
| `CheckAccess()` | `true` on the UI thread, or when there is no UI (on WinUI only on the UI thread, also after the queue shut down) |
| `Invoke(Action)`, `Invoke<T>(Func<T>)` | Runs the work on the UI thread and waits for it |
| `InvokeAsync(Action)`, `InvokeAsync<T>(Func<T>)` | Runs the work on the UI thread; the task completes when it ran |
| `InvokeAsync(Func<Task>)`, `InvokeAsync<T>(Func<Task<T>>)` | Starts asynchronous work on the UI thread; the task completes when the work's task completed |
| `Post(Action)`, `Post(Func<Task>)` | Queues the work and returns at once |

Each method takes a `UiDispatcherPriority` (default `Normal`); `InvokeAsync` also takes a `CancellationToken`.

```csharp
public sealed partial class CustomersViewModel(
    IUiDispatcher uiDispatcher,
    ICustomerRepository repository) : ViewModelBase
{
    public ObservableCollection<Customer> Customers { get; } = [];

    [RelayCommand(AutoSetIsBusy = true)]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var customers = await repository
            .GetAllAsync(cancellationToken)
            .ConfigureAwait(false);

        await uiDispatcher.InvokeAsync(
            () =>
            {
                Customers.Clear();
                foreach (var customer in customers)
                {
                    Customers.Add(customer);
                }
            },
            cancellationToken: cancellationToken);
    }
}
```

## 📏 Rules every implementation follows

- **On the UI thread** `Invoke` and `InvokeAsync` run the work before they return; the priority is ignored.
- **From another thread** the work is queued at the priority given. `Invoke` waits until it ran; the task of `InvokeAsync` completes when it ran.
- **Without a UI** the work runs on the calling thread instead of failing: in unit tests, and once the UI has shut down. Work that was queued with `Invoke` or `InvokeAsync` when the UI shut down still runs, once. Work queued with `Post` may be dropped: WPF and Avalonia drop it, WinUI's queue still runs what was queued before it shut down.
- **Cancellation:** a token cancelled before the work started cancels the task, and the work does not run; work that started runs to the end. A token that is already cancelled gives a cancelled task, also on the UI thread.
- **Exceptions:** `Invoke` throws the work's exception. `InvokeAsync` does not throw for the work (only `ArgumentNullException` for a `null` argument); its task carries the exception.
- **`Post` always queues** when there is a UI, also from the UI thread, so the work never runs inside the caller. It reports an exception to the `IErrorHandler` given to the constructor, also one thrown after an `await` in `Post(Func<Task>)`. Without an error handler the exception goes to the platform's unhandled-exception handling. Without a UI, an exception thrown before the work's first `await` goes to the caller of `Post`, and one thrown after it is raised on the caller's `SynchronizationContext`; where there is none, as in most unit tests, it is lost. Give `InlineUiDispatcher` an `IErrorHandler` in tests that should see it.
- **Deadlocks:** `Invoke`, and waiting for the task of `InvokeAsync`, cannot finish while the UI thread is blocked waiting for the caller, as with `Dispatcher.Invoke`. For example, a hosted service that calls `Invoke` while the UI thread stops the host with `host.StopAsync().GetAwaiter().GetResult()` hangs the application. Use `Post` there, or do not block the UI thread.
- **Priorities:**

  | `UiDispatcherPriority` | WPF `DispatcherPriority` | WinUI `DispatcherQueuePriority` | Avalonia `DispatcherPriority` |
  |------------------------|--------------------------|---------------------------------|-------------------------------|
  | `Low` | `Background` | `Low` | `Background` |
  | `Normal` | `Normal` | `Normal` | `Normal` |
  | `High` | `Send` | `High` | `Send` |

## 🔌 Registering it

**WPF.** `WpfUiDispatcher` reads `Application.Current.Dispatcher` at each call, so it can be created anywhere:

```csharp
services.AddSingleton<IUiDispatcher, WpfUiDispatcher>();
```

Without an `Application` (unit tests) or once its dispatcher has started to shut down, the work runs on the calling thread. For WPF hosted without an `Application`, for example in an `ElementHost` or an add-in, pass the dispatcher: `new WpfUiDispatcher(dispatcher)`.

**WinUI.** `new WinUiDispatcher()` takes the `DispatcherQueue` of the thread it is created on, and throws `InvalidOperationException` on a thread without one. Create it on the UI thread, or pass the queue:

```csharp
// In App.OnLaunched, on the UI thread
services.AddSingleton<IUiDispatcher>(new WinUiDispatcher());
```

Once the queue has shut down and accepts no more work, the work runs on the calling thread; `CheckAccess` still returns `false` off the UI thread. Unlike the `InvokeIfRequired` extension method, `Invoke` waits for the work, as on WPF and Avalonia.

**Avalonia.**

```csharp
services.AddSingleton<IUiDispatcher, AvaloniaUiDispatcher>();
```

It uses `Dispatcher.UIThread` once the `Application` exists; before that, the work runs on the calling thread. Pass a dispatcher to use another one: `new AvaloniaUiDispatcher(dispatcher)`.

To report the exceptions of `Post`, pass an `IErrorHandler` to any of the constructors, for example `new WpfUiDispatcher(errorHandler)`.

## 🧪 Unit tests

Give the view model an `InlineUiDispatcher`. It runs everything on the test's thread, and keeps the other rules: a cancelled token cancels the task, and the task of `InvokeAsync` carries the work's exception.

```csharp
[Fact]
public async Task Load_FillsTheCustomers()
{
    // Arrange
    var repository = new FakeCustomerRepository(new Customer("Ada"));
    var sut = new CustomersViewModel(new InlineUiDispatcher(), repository);

    // Act
    await sut.LoadAsyncCommand.ExecuteAsync(parameter: null);

    // Assert
    Assert.Single(sut.Customers);
    Assert.False(sut.IsBusy);
}
```

In Avalonia headless tests, the `Application` is visible only to code that the headless session runs, so an `AvaloniaUiDispatcher` created without a dispatcher runs the work on the test's own thread.

## 🔀 Lambdas and overloads

- An assignment, such as `() => IsBusy = true`, has a value, so it calls `Invoke<T>(Func<T>)` or `InvokeAsync<T>(Func<T>)`. The result is simply not used.
- An `async` lambda calls the `Func<Task>` overloads: `await uiDispatcher.InvokeAsync(async () => await SaveAsync())` completes when `SaveAsync` completed, and `uiDispatcher.Post(async () => ...)` reports an exception thrown after an `await`.

## 🧩 Generated AutoSetIsBusy code

`[RelayCommand(AutoSetIsBusy = true)]` sets `IsBusy` through the view model's `IUiDispatcher` when it has one. Without one, the generated code is the same as before: it uses the platform's dispatcher.

The generator looks for a member of type `IUiDispatcher`, of a type that implements it, or of a type parameter constrained to one (`where TDispatcher : IUiDispatcher`):

1. Exactly one field, declared in the class or reachable in a base class (not `private` there).
2. With no such field, exactly one property.
3. With neither, exactly one primary-constructor parameter. These parameters are not used; store the dispatcher in a field or property instead:
   - a parameter that is also passed to the base class or read in a field or property initializer, because reading it in the generated code as well would make the compiler warn (CS9107, CS9124);
   - a parameter named `x` or `cancellationToken`, or like a parameter of an `AutoSetIsBusy` command method, because in the generated command code that name means the command's parameter.

A static member is read through its class, for example `global::MyApp.ShellViewModel.UiDispatcher`. In a base class in the same project, the property generated for an `[ObservableProperty]` field is not visible to the generator, and the `private` field is not used: make the field `protected`, or write the property.

```csharp
global::Atc.XamlToolkit.Threading.IUiDispatcher? uiDispatcher0 = this.uiDispatcher;
if (uiDispatcher0 is not null)
{
    await uiDispatcher0
        .InvokeAsync(() => IsBusy = true)
        .ConfigureAwait(false);
}
else
{
    // The platform's dispatcher, as without an IUiDispatcher member
}
```

The member is read at each update, so a dispatcher assigned to a property after the view model was created is used from then on, and while it is `null` the platform's dispatcher is used.

With two or more members at the level that decides, the generator reports `AtcXamlToolkit0015` and uses the platform's dispatcher. A field takes precedence over a property, so a field and a property do not conflict.

The generator uses the member only in view models. `[RelayCommand(AutoSetIsBusy = true)]` in controls, behaviors and `[ObservableDtoViewModel]` classes keeps the platform's dispatcher.
