# Async Command Cancellation Support

The `RelayCommandAsync` and `RelayCommandAsync<T>` classes now support cancellation tokens, allowing you to cancel long-running asynchronous operations.

## Features

- **Cancellation Token Support**: Pass a `CancellationToken` to your async command handlers
- **Built-in Cancellation Management**: Commands automatically manage `CancellationTokenSource` lifecycle
- **Cancellation State**: `CanBeCanceled` and `IsCancellationRequested` tell a view whether there is a run to cancel and whether it is winding down, and `CancelCommand` is a cancel command that is enabled only while there is a run to cancel
- **IDisposable Implementation**: Async command interfaces inherit from `IDisposable` for proper resource cleanup
- **Source Generator Support**: Automatic generation of `DisposeCommands()` helper method for ViewModels with async commands

## Basic Usage

### RelayCommandAsync with Cancellation

```csharp
public class MyViewModel : ObservableObject
{
    public IRelayCommandAsync LoadDataCommand { get; }

    public MyViewModel()
    {
        // Create command with cancellation token support
        LoadDataCommand = new RelayCommandAsync(LoadDataAsync);
    }

    private async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        for (int i = 0; i < 100; i++)
        {
            // Check if cancellation was requested
            cancellationToken.ThrowIfCancellationRequested();

            // Simulate work
            await Task.Delay(100, cancellationToken);

            // Update progress or data
            Progress = i;
        }
    }

    public void CancelOperation()
    {
        // Cancel the ongoing command execution
        LoadDataCommand.Cancel();
    }
}
```

### RelayCommandAsync<T> with Cancellation

```csharp
public class MyViewModel : ObservableObject
{
    public IRelayCommandAsync<string> SearchCommand { get; }

    public MyViewModel()
    {
        SearchCommand = new RelayCommandAsync<string>(SearchAsync);
    }

    private async Task SearchAsync(string query, CancellationToken cancellationToken)
    {
        // Perform search with cancellation support
        var results = await searchService.SearchAsync(query, cancellationToken);

        SearchResults = results;
    }

    public void CancelSearch()
    {
        SearchCommand.Cancel();
    }
}
```

## Advanced Scenarios

### With CanExecute and Error Handling

```csharp
public class DownloadViewModel : ObservableObject, IDisposable
{
    private readonly IErrorHandler errorHandler;
    public IRelayCommandAsync DownloadCommand { get; }

    public DownloadViewModel(IErrorHandler errorHandler)
    {
        this.errorHandler = errorHandler;

        DownloadCommand = new RelayCommandAsync(
            execute: DownloadFileAsync,
            canExecute: () => !DownloadCommand.IsExecuting,
            errorHandler: this.errorHandler);
    }

    private async Task DownloadFileAsync(CancellationToken cancellationToken)
    {
        using var client = new HttpClient();

        var response = await client.GetAsync(
            "https://example.com/largefile.zip",
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using var fileStream = File.Create("largefile.zip");

        await stream.CopyToAsync(fileStream, cancellationToken);
    }

    public void Dispose()
    {
        DownloadCommand.Dispose();
    }
}
```

### XAML Binding

Every async command has a cancel command of its own, `CancelCommand`. It calls `Cancel()`, and it can execute only while `CanBeCanceled` is true, so a Cancel button bound to it is disabled when there is nothing to cancel. The command raises its `CanExecuteChanged` itself, on every platform.

```xml
<Window>
    <StackPanel>
        <Button Content="Start Download"
                Command="{Binding DownloadCommand}" />

        <Button Content="Cancel Download"
                Command="{Binding DownloadCommand.CancelCommand}" />

        <TextBlock Text="Cancelling..."
                   Visibility="{Binding DownloadCommand.IsCancellationRequested, Converter={x:Static atcToolkitValueConverters:BoolToVisibilityVisibleValueConverter.Instance}}" />

        <ProgressBar Value="{Binding Progress}"
                     Maximum="100" />
    </StackPanel>
</Window>
```

```csharp
public class DownloadViewModel : ObservableObject
{
    public IRelayCommandAsync DownloadCommand { get; }

    private int progress;
    public int Progress
    {
        get => progress;
        set => Set(ref progress, value);
    }

    public DownloadViewModel()
    {
        DownloadCommand = new RelayCommandAsync(DownloadAsync);
    }

    private async Task DownloadAsync(CancellationToken cancellationToken)
    {
        for (int i = 0; i <= 100; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await Task.Delay(50, cancellationToken);
            Progress = i;
        }
    }
}
```

## Migration from Non-Cancellable Commands

Existing commands without cancellation support continue to work as before. The new overload is opt-in:

```csharp
// Old way (still works)
var command1 = new RelayCommandAsync(async () =>
{
    await Task.Delay(1000);
});

// New way with cancellation support
var command2 = new RelayCommandAsync(async (cancellationToken) =>
{
    await Task.Delay(1000, cancellationToken);
});
```

## Important Notes

1. **IDisposable**: `IRelayCommandAsync` and `IRelayCommandAsync<T>` now inherit from `IDisposable`. Dispose commands when the ViewModel is disposed to properly clean up `CancellationTokenSource` resources. The source generator automatically creates a `DisposeCommands()` helper method for ViewModels with async commands.

2. **Cancellation is Cooperative**: The async method must check the `CancellationToken` and respond to cancellation requests. Simply calling `Cancel()` doesn't forcibly stop the operation.

3. **OperationCanceledException**: When a cancellation token is triggered, operations typically throw `OperationCanceledException`. `Execute` (what a button calls) catches it and ends quietly; it never reaches an `IErrorHandler`. `await command.ExecuteAsync(...)` passes it on to the code that awaits.

4. **IsExecuting**: The `IsExecuting` property remains true during cancellation until the async method completes or throws.

5. **CanBeCanceled and IsCancellationRequested**: both raise `PropertyChanged`, when a run with a token starts or ends and when `Cancel()` cancels one.

   | State | `IsExecuting` | `CanBeCanceled` | `IsCancellationRequested` |
   |---|---|---|---|
   | Nothing runs | false | false | false |
   | A run with a token is in progress | true | true | false |
   | `Cancel()` was called and the run has not ended yet | true | false | true |
   | A run of a delegate without a token is in progress | true | false | false |

   With two runs at once (`ExecuteAsync` does not wait for the first), `CanBeCanceled` is true while one of them has a token that is not cancelled, and `IsCancellationRequested` while one of them is winding down.

## Migration Guide

### Migrating Existing Async Commands

If you have existing async commands without cancellation support, here's how to migrate them:

#### Step 1: Update Method Signature

Add a `CancellationToken` parameter to your async method:

```csharp
// Before
private async Task LoadDataAsync()
{
    await Task.Delay(1000);
    // ... rest of implementation
}

// After
private async Task LoadDataAsync(CancellationToken cancellationToken)
{
    await Task.Delay(1000, cancellationToken);
    // ... rest of implementation
}
```

#### Step 2: Pass CancellationToken to Async APIs

Most .NET async APIs accept a `CancellationToken`:

```csharp
// Before
var response = await httpClient.GetAsync(url);
var data = await stream.ReadAsync(buffer, 0, buffer.Length);

// After
var response = await httpClient.GetAsync(url, cancellationToken);
var data = await stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken);
```

#### Step 3: Check for Cancellation in Loops

For long-running loops, periodically check for cancellation:

```csharp
private async Task ProcessItemsAsync(CancellationToken cancellationToken)
{
    foreach (var item in items)
    {
        // Check if cancellation was requested
        cancellationToken.ThrowIfCancellationRequested();

        await ProcessItemAsync(item, cancellationToken);
    }
}
```

#### Step 4: Update Command Initialization

The command initialization stays the same - the framework automatically detects the `CancellationToken` parameter:

```csharp
// Before and After - same code!
LoadDataCommand = new RelayCommandAsync(LoadDataAsync);
```

### Breaking Changes

**None!** This is a fully backward-compatible addition. Existing commands without `CancellationToken` continue to work unchanged.

### Considerations

- **Performance**: Commands with cancellation support use a `CancellationTokenSource`, which has minimal overhead
- **Memory**: Each command instance holds a `CancellationTokenSource` that is created/disposed per execution
- **Threading**: Cancellation is thread-safe and can be called from any thread

## Best Practices

### 1. Always Pass CancellationToken to Async APIs

When calling async methods, always pass the cancellation token:

```csharp
// ✅ Good
await Task.Delay(1000, cancellationToken);
await httpClient.GetAsync(url, cancellationToken);

// ❌ Bad - ignores cancellation
await Task.Delay(1000);
await httpClient.GetAsync(url);
```

### 2. Check Cancellation in CPU-Bound Operations

For CPU-intensive work, periodically check the token:

```csharp
private async Task ProcessDataAsync(CancellationToken cancellationToken)
{
    for (int i = 0; i < largeDataSet.Count; i++)
    {
        // Check every 100 iterations
        if (i % 100 == 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
        }

        ProcessItem(largeDataSet[i]);
    }
}
```

### 3. Dispose Commands When Appropriate

If you create commands in a ViewModel that gets disposed:

```csharp
public class MyViewModel : ObservableObject, IDisposable
{
    public IRelayCommandAsync LoadDataCommand { get; }

    public MyViewModel()
    {
        LoadDataCommand = new RelayCommandAsync(LoadDataAsync);
    }

    public void Dispose()
    {
        LoadDataCommand.Dispose();
    }

    private async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        // Implementation
    }
}
```

**Note:** When using the source generator with async commands, a `DisposeCommands()` helper method is automatically generated:

```csharp
public partial class MyViewModel : ViewModelBase, IDisposable
{
    [RelayCommand]
    private async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        // Implementation
    }

    public void Dispose()
    {
        DisposeCommands(); // Generated helper method
    }
}
```

The generated `DisposeCommands()` method automatically disposes all async commands in your ViewModel.

### 4. Handle OperationCanceledException Gracefully

When a button runs the command, you do not need to handle `OperationCanceledException`: `Execute` catches it and ends quietly. It never reaches the `IErrorHandler`, so the handler does not need to check for it:

```csharp
public sealed class MyErrorHandler : IErrorHandler
{
    public void HandleError(Exception exception)
    {
        // Never an OperationCanceledException: Execute has already caught it.
        Debug.WriteLine($"Error: {exception.Message}");
    }
}
```

Only code that awaits `ExecuteAsync` sees the cancellation:

```csharp
try
{
    await LoadDataCommand.ExecuteAsync(null);
}
catch (OperationCanceledException)
{
    // Cancelled
}
```

### 5. Design for Cancellation from the Start

When designing new features with async operations, consider cancellation from the beginning:

```csharp
// Good design - cancellation-aware from the start
public interface IDataService
{
    Task<List<Item>> LoadItemsAsync(CancellationToken cancellationToken);
}
```

### 6. Update UI During Long Operations

Provide feedback during cancellable operations:

```csharp
private async Task ProcessLargeFileAsync(CancellationToken cancellationToken)
{
    StatusMessage = "Processing file...";

    try
    {
        for (int i = 0; i < 100; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await ProcessChunkAsync(i, cancellationToken);
            Progress = i + 1;
            StatusMessage = $"Processing... {i + 1}%";
        }

        StatusMessage = "Completed successfully";
    }
    catch (OperationCanceledException)
    {
        StatusMessage = "Cancelled by user";
        throw;
    }
}
```

### 7. Multiple Async Commands with Independent Cancellation

Each command has its own cancellation token, allowing independent cancellation:

```csharp
public class DashboardViewModel : ObservableObject
{
    public IRelayCommandAsync LoadUsersCommand { get; }
    public IRelayCommandAsync LoadOrdersCommand { get; }
    public IRelayCommandAsync LoadReportsCommand { get; }

    public DashboardViewModel()
    {
        // Each command can be cancelled independently
        LoadUsersCommand = new RelayCommandAsync(LoadUsersAsync);
        LoadOrdersCommand = new RelayCommandAsync(LoadOrdersAsync);
        LoadReportsCommand = new RelayCommandAsync(LoadReportsAsync);
    }

    public void CancelAllOperations()
    {
        LoadUsersCommand.Cancel();
        LoadOrdersCommand.Cancel();
        LoadReportsCommand.Cancel();
    }
}
```

## Frequently Asked Questions (FAQ)

### Q: Do I need to change existing commands?

**A:** No! Existing commands without `CancellationToken` continue to work exactly as before. The cancellation support is opt-in through method signatures.

### Q: What happens if I call Cancel() when the command isn't executing?

**A:** Nothing: no token is cancelled and no `PropertyChanged` is raised. This is safe to call at any time.

### Q: Can I reuse a command after cancellation?

**A:** Yes! After cancellation completes (the async method throws `OperationCanceledException` or completes normally), the command can be executed again. A new `CancellationTokenSource` is created for each execution.

### Q: Does cancellation work across all platforms (WPF, WinUI, Avalonia)?

**A:** Yes! The cancellation support is implemented in the base classes, so it works identically across all XAML platforms.

### Q: How do I bind the cancel button to enable only when the command is executing?

**A:** Bind it to the command's own `CancelCommand`. It can execute only while `CanBeCanceled` is true, and the command raises its `CanExecuteChanged` when that changes, so it needs no code of yours on any platform:

```xml
<Button Content="Cancel" Command="{Binding LoadDataCommand.CancelCommand}" />
```

A `[RelayCommand(SupportsCancellation = true)]` gives the same command a name of its own, `LoadDataCancelCommand`.

### Q: What if my async method doesn't support CancellationToken?

**A:** You have two options:

1. **Wrap in a cancellable task** (for quick operations):
```csharp
private async Task LoadDataAsync(CancellationToken cancellationToken)
{
    await Task.Run(async () =>
    {
        await legacyService.LoadDataAsync(); // No cancellation support
    }, cancellationToken);
}
```

2. **Add cancellation support** to the service method (preferred for long operations)

### Q: Will cancellation forcibly stop my async method?

**A:** No! Cancellation in .NET is **cooperative**. Your async method must:
1. Accept a `CancellationToken` parameter
2. Pass it to async APIs
3. Check it periodically with `ThrowIfCancellationRequested()`

The token won't forcibly abort your code; you must design your method to respect cancellation.

### Q: Should I catch OperationCanceledException in my async method?

**A:** Usually not. Let it propagate: `Execute` catches it and ends quietly, and it never reaches the command's error handler. Only catch it if you need cleanup logic:

```csharp
private async Task LoadDataAsync(CancellationToken cancellationToken)
{
    try
    {
        await service.LoadDataAsync(cancellationToken);
    }
    catch (OperationCanceledException)
    {
        // Cleanup if needed
        CleanupPartialData();
        throw; // Re-throw to signal cancellation
    }
}
```

### Q: How do I test commands with cancellation support?

**A:** Use xUnit or your preferred test framework:

```csharp
[Fact]
public async Task Command_CanBeCancelled()
{
    // Arrange
    var taskCancelled = false;
    using var command = new RelayCommandAsync(async cancellationToken =>
    {
        try
        {
            await Task.Delay(5000, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            taskCancelled = true;
            throw;
        }
    });

    // Act
    var executeTask = command.ExecuteAsync(null);
    await Task.Delay(10);
    command.Cancel();

    try
    {
        await executeTask;
    }
    catch (OperationCanceledException)
    {
        // Expected
    }

    // Assert
    Assert.True(taskCancelled);
}
```

### Q: What's the performance impact of cancellation support?

**A:** Small. Each execution creates one `CancellationTokenSource` and disposes it when the execution ends, so nothing builds up over time. For a command a user starts, that is negligible.

### Q: Can I provide my own CancellationToken?

**A:** No, the command manages its own `CancellationTokenSource` internally. This ensures proper lifecycle management and prevents issues with shared tokens. Use the `Cancel()` method to trigger cancellation.

### Q: Does the source generator support CancellationToken?

**A:** Yes, with `SupportsCancellation = true`. A `CancellationToken` parameter alone is not enough.

#### 1. Method with a CancellationToken parameter

With `SupportsCancellation = true`, the command passes its own token to the method, and the generator adds a cancel command and a cancel method:

```csharp
public partial class MyViewModel : ViewModelBase
{
    [RelayCommand(SupportsCancellation = true)]
    private async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(1000, cancellationToken);
    }

    // Generator creates:
    // - public IRelayCommandAsync LoadDataAsyncCommand { get; }
    // - public IRelayCommand LoadDataAsyncCancelCommand { get; }
    // - public void CancelLoadDataAsync() => LoadDataAsyncCommand.Cancel();
}
```

Without `SupportsCancellation = true`, the generated command calls the method with `CancellationToken.None`, and `LoadDataAsyncCommand.Cancel()` has no effect.

#### 2. Method without a CancellationToken parameter

`SupportsCancellation = true` also works when your async method doesn't have a `CancellationToken` parameter. The generator still creates the cancel command and the cancel method:

```csharp
public partial class MyViewModel : ViewModelBase
{
    [RelayCommand(SupportsCancellation = true)]
    private async Task ProcessAsync()
    {
        // No CancellationToken parameter
        await Task.Delay(1000);
    }

    // Generator creates:
    // - public IRelayCommandAsync ProcessAsyncCommand { get; }
    // - public IRelayCommand ProcessAsyncCancelCommand { get; }
    // - public void CancelProcessAsync() => ProcessAsyncCommand.Cancel();
}
```

This is useful for:

- Convenience methods to cancel commands from code or XAML
- Consistent cancellation API across your ViewModels
- Commands that call services with their own cancellation handling

**See [ViewModel Source Generator Documentation](../SourceGenerators/ViewModel.md#-commands-with-cancellation-support) for more details and advanced scenarios.**

## Using Source Generator for Cancellation

The `[RelayCommand]` attribute makes working with cancellable async commands much simpler than manual command creation.

### Basic Example

```csharp
public partial class DownloadViewModel : ViewModelBase
{
    [RelayCommand(SupportsCancellation = true)]
    private async Task DownloadAsync(CancellationToken cancellationToken)
    {
        for (int i = 0; i <= 100; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Delay(50, cancellationToken);
            Progress = i;
        }
    }

    // Use the generated command:
    // <Button Content="Download" Command="{Binding DownloadAsyncCommand}" />
    // <Button Content="Cancel" Command="{Binding DownloadAsyncCancelCommand}" />
}
```

The command name keeps the `Async` of the method name. See [Generated command names](../SourceGenerators/ViewModel.md#-generated-command-names).

### Example with SupportsCancellation

```csharp
public partial class SearchViewModel : ViewModelBase
{
    [RelayCommand(SupportsCancellation = true)]
    private async Task SearchAsync(string query)
    {
        // Your existing method without CancellationToken
        var results = await searchService.SearchAsync(query);
        SearchResults = results;
    }

    // Generator creates CancelSearchAsync() method for easy access
    public void ClearSearch()
    {
        CancelSearchAsync(); // Generated method
        SearchResults = null;
    }

    // XAML binding:
    // <Button Content="Search" Command="{Binding SearchAsyncCommand}" CommandParameter="{Binding QueryText}" />
    // <Button Content="Cancel" Click="ClearSearchButton_Click" />
}
```

### Combining with CanExecute

```csharp
public partial class DataViewModel : ViewModelBase
{
    private bool hasConnection;

    [RelayCommand(CanExecute = nameof(HasConnection), SupportsCancellation = true)]
    private async Task LoadAsync()
    {
        await service.LoadDataAsync();
    }

    public bool HasConnection
    {
        get => hasConnection;
        set
        {
            if (Set(ref hasConnection, value))
            {
                LoadAsyncCommand.RaiseCanExecuteChanged();
            }
        }
    }
}
```

With a generated property, `[ObservableProperty]` and `[NotifyCanExecuteChangedFor(nameof(LoadAsyncCommand))]` on the `hasConnection` field do the same. See [When `CanExecute` is re-read](Readme.md#when-canexecute-is-re-read).

### Combining with AutoSetIsBusy

The most powerful combination is using `SupportsCancellation` with `AutoSetIsBusy`, which automatically manages the `IsBusy` property and enables cancellation. This combination also generates a dedicated cancel command for easy XAML binding.

**Key features when combining both:**

- ✅ **Automatic IsBusy management** - Sets `IsBusy = true` during execution, `false` when complete
- ✅ **Thread-safe UI updates** - Uses `Dispatcher.InvokeAsyncIfRequired()` ([dispatcher extensions](../Threading/Readme.md#-dispatcher-extensions)) for cross-thread property updates; without an `Application` (unit tests, shutdown) `IsBusy` is set on the current thread. In a library without a platform package it is set on the thread the command started on: see [View models in a library without a platform package](Readme.md#view-models-in-a-library-without-a-platform-package)
- ✅ **Cancel command generation** - Creates `{CommandName}CancelCommand` property, the command's own `CancelCommand`: enabled only while there is a run to cancel
- ✅ **Cancel method generation** - Creates `Cancel{CommandName}()` method
- ✅ **Proper exception handling** - `OperationCanceledException` is caught and handled silently

#### Basic Example: No Parameters with CancellationToken

```csharp
public partial class DownloadViewModel : ViewModelBase
{
    [ObservableProperty]
    private string statusMessage = "Ready to start...";

    [ObservableProperty]
    private int progress;

    [RelayCommand(AutoSetIsBusy = true, SupportsCancellation = true)]
    private async Task DownloadAsync(CancellationToken cancellationToken)
    {
        try
        {
            StatusMessage = "Starting download...";

            for (int i = 0; i <= 100; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await Task.Delay(50, cancellationToken);
                Progress = i;
                StatusMessage = $"Downloading... {i}%";
            }

            StatusMessage = "Download completed!";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Download cancelled!";
        }
    }

    // Generator creates:
    // - DownloadAsyncCommand (IRelayCommandAsync)
    // - DownloadAsyncCancelCommand (IRelayCommand) for easy XAML binding
    // - CancelDownloadAsync() method
    // - Automatic IsBusy = true/false management with Dispatcher marshalling
}
```

**Generated code:**

```csharp
public partial class DownloadViewModel
{
    private IRelayCommandAsync? downloadAsyncCommand;

    public IRelayCommandAsync DownloadAsyncCommand => downloadAsyncCommand ??= new RelayCommandAsync(
        async (CancellationToken cancellationToken) =>
        {
            var dispatcher0 = Application.Current?.Dispatcher;
            if (dispatcher0 is not null)
            {
                await dispatcher0
                    .InvokeAsyncIfRequired(() => IsBusy = true)
                    .ConfigureAwait(false);
            }
            else
            {
                IsBusy = true;
            }

            try
            {
                await DownloadAsync(cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                var dispatcher1 = Application.Current?.Dispatcher;
                if (dispatcher1 is not null)
                {
                    await dispatcher1
                        .InvokeAsyncIfRequired(() => IsBusy = false)
                        .ConfigureAwait(false);
                }
                else
                {
                    IsBusy = false;
                }
            }
        });

    public IRelayCommand DownloadAsyncCancelCommand => DownloadAsyncCommand.CancelCommand;

    public void CancelDownloadAsync()
    {
        DownloadAsyncCommand.Cancel();
    }
}
```

**XAML binding:**

```xml
<StackPanel>
    <Button Content="Start Download" Command="{Binding DownloadAsyncCommand}" />
    <Button Content="Cancel Download" Command="{Binding DownloadAsyncCancelCommand}" />

    <TextBlock Text="{Binding StatusMessage}" Margin="0,10,0,0" />
    <ProgressBar Value="{Binding Progress}" Maximum="100" Height="20" />

    <!-- IsBusy indicator -->
    <TextBlock Text="Processing..."
               Visibility="{Binding IsBusy, Converter={x:Static atcToolkitValueConverters:BoolToVisibilityVisibleValueConverter.Instance}}" />
</StackPanel>
```

`BoolToVisibilityVisibleValueConverter` is one of the toolkit's value converters; the `atcToolkitValueConverters` XML namespace is declared as shown in [Value Converters](../ValueConverters/Readme.md). WinUI has no `x:Static`: declare the converter as a resource there, for example `<atcToolkitValueConverters:BoolToVisibilityVisibleValueConverter x:Key="BoolToVisibilityVisibleValueConverter" />` in `App.xaml`. Avalonia has no `Visibility`: bind `IsVisible` to the bool, with no converter.

#### Example with Parameter and CancellationToken

When your command accepts a parameter, the generator creates the correct lambda signature with both the parameter and cancellation token:

```csharp
public partial class SearchViewModel : ViewModelBase
{
    [ObservableProperty]
    private string statusMessage = "Ready to search...";

    [ObservableProperty]
    private ObservableCollection<string> searchResults = new();

    [RelayCommand(AutoSetIsBusy = true, SupportsCancellation = true)]
    private async Task SearchAsync(string query, CancellationToken cancellationToken)
    {
        try
        {
            StatusMessage = $"Searching for '{query}'...";
            SearchResults.Clear();

            // Simulate search with delay
            await Task.Delay(2000, cancellationToken);

            // Simulate results
            for (int i = 1; i <= 10; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await Task.Delay(100, cancellationToken);
                SearchResults.Add($"Result {i} for '{query}'");
            }

            StatusMessage = $"Found {SearchResults.Count} results";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Search cancelled";
            SearchResults.Clear();
        }
    }

    // Generator creates:
    // - SearchAsyncCommand (IRelayCommandAsync<string>)
    // - SearchAsyncCancelCommand (IRelayCommand)
    // - CancelSearchAsync() method
}
```

**Generated code:**

```csharp
public partial class SearchViewModel
{
    private IRelayCommandAsync<string>? searchAsyncCommand;

    public IRelayCommandAsync<string> SearchAsyncCommand => searchAsyncCommand ??= new RelayCommandAsync<string>(
        async (query, cancellationToken) =>
        {
            var dispatcher0 = Application.Current?.Dispatcher;
            if (dispatcher0 is not null)
            {
                await dispatcher0
                    .InvokeAsyncIfRequired(() => IsBusy = true)
                    .ConfigureAwait(false);
            }
            else
            {
                IsBusy = true;
            }

            try
            {
                await SearchAsync(query, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                var dispatcher1 = Application.Current?.Dispatcher;
                if (dispatcher1 is not null)
                {
                    await dispatcher1
                        .InvokeAsyncIfRequired(() => IsBusy = false)
                        .ConfigureAwait(false);
                }
                else
                {
                    IsBusy = false;
                }
            }
        });

    public IRelayCommand SearchAsyncCancelCommand => SearchAsyncCommand.CancelCommand;

    public void CancelSearchAsync()
    {
        SearchAsyncCommand.Cancel();
    }
}
```

**XAML binding:**

```xml
<StackPanel>
    <TextBox x:Name="QueryTextBox" Text="{Binding QueryText, UpdateSourceTrigger=PropertyChanged}" />

    <StackPanel Orientation="Horizontal">
        <Button Content="Search"
                Command="{Binding SearchAsyncCommand}"
                CommandParameter="{Binding Text, ElementName=QueryTextBox}" />
        <Button Content="Cancel" Command="{Binding SearchAsyncCancelCommand}" Margin="5,0,0,0" />
    </StackPanel>

    <TextBlock Text="{Binding StatusMessage}" Margin="0,10,0,0" />
    <ListBox ItemsSource="{Binding SearchResults}" Height="200" />
</StackPanel>
```

#### Example with CanExecute + AutoSetIsBusy + SupportsCancellation

All three features can be combined for full command control:

```csharp
public partial class DataProcessingViewModel : ViewModelBase
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ProcessAsyncCommand))]
    private bool hasData;

    [ObservableProperty]
    private string statusMessage = "Ready";

    [RelayCommand(CanExecute = nameof(CanProcess), AutoSetIsBusy = true, SupportsCancellation = true)]
    private async Task ProcessAsync(string input, CancellationToken cancellationToken)
    {
        try
        {
            StatusMessage = $"Processing '{input}'...";

            for (int i = 0; i < 100; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await Task.Delay(50, cancellationToken);
                StatusMessage = $"Processing... {i}%";
            }

            StatusMessage = "Processing completed!";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Processing cancelled";
        }
    }

    private bool CanProcess(string input) => HasData && !string.IsNullOrEmpty(input);

    // Generator creates:
    // - ProcessAsyncCommand (IRelayCommandAsync<string>) with CanExecute logic
    // - ProcessAsyncCancelCommand (IRelayCommand)
    // - CancelProcessAsync() method
    // - Automatic IsBusy management
}
```

**Generated code:**

```csharp
public partial class DataProcessingViewModel
{
    private IRelayCommandAsync<string>? processAsyncCommand;
    private IRelayCommand? processAsyncCancelCommand;

    public IRelayCommandAsync<string> ProcessAsyncCommand => processAsyncCommand ??= new RelayCommandAsync<string>(
        async (input, cancellationToken) =>
        {
            var dispatcher0 = Application.Current?.Dispatcher;
            if (dispatcher0 is not null)
            {
                await dispatcher0
                    .InvokeAsyncIfRequired(() => IsBusy = true)
                    .ConfigureAwait(false);
            }
            else
            {
                IsBusy = true;
            }

            try
            {
                await ProcessAsync(input, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                var dispatcher1 = Application.Current?.Dispatcher;
                if (dispatcher1 is not null)
                {
                    await dispatcher1
                        .InvokeAsyncIfRequired(() => IsBusy = false)
                        .ConfigureAwait(false);
                }
                else
                {
                    IsBusy = false;
                }
            }
        },
        CanProcess);

    public IRelayCommand ProcessAsyncCancelCommand => processAsyncCancelCommand ??= new RelayCommand(CancelProcessAsync);

    public void CancelProcessAsync()
    {
        ProcessAsyncCommand.Cancel();
    }
}
```

#### Example Without CancellationToken Parameter

If your method doesn't have a `CancellationToken` parameter, the generator still creates a cancellable command by wrapping it:

```csharp
public partial class LegacyProcessingViewModel : ViewModelBase
{
    [ObservableProperty]
    private string statusMessage = "Ready";

    [RelayCommand(AutoSetIsBusy = true, SupportsCancellation = true)]
    private async Task ProcessAsync()
    {
        StatusMessage = "Processing...";
        await Task.Delay(5000);  // Note: No cancellation token
        StatusMessage = "Completed!";
    }

    // Generator creates a wrapper that accepts CancellationToken but doesn't pass it
    // Still generates cancel command and method
}
```

**Generated code:**

```csharp
public partial class LegacyProcessingViewModel
{
    private IRelayCommandAsync? processAsyncCommand;
    private IRelayCommand? processAsyncCancelCommand;

    public IRelayCommandAsync ProcessAsyncCommand => processAsyncCommand ??= new RelayCommandAsync(
        async (CancellationToken cancellationToken) =>
        {
            var dispatcher0 = Application.Current?.Dispatcher;
            if (dispatcher0 is not null)
            {
                await dispatcher0
                    .InvokeAsyncIfRequired(() => IsBusy = true)
                    .ConfigureAwait(false);
            }
            else
            {
                IsBusy = true;
            }

            try
            {
                await ProcessAsync().ConfigureAwait(false);  // Original method without CT
            }
            finally
            {
                var dispatcher1 = Application.Current?.Dispatcher;
                if (dispatcher1 is not null)
                {
                    await dispatcher1
                        .InvokeAsyncIfRequired(() => IsBusy = false)
                        .ConfigureAwait(false);
                }
                else
                {
                    IsBusy = false;
                }
            }
        });

    public IRelayCommand ProcessAsyncCancelCommand => processAsyncCancelCommand ??= new RelayCommand(CancelProcessAsync);

    public void CancelProcessAsync()
    {
        ProcessAsyncCommand.Cancel();
    }
}
```

**Note:** In this case, the command is cancellable, but the actual operation may not respect cancellation. For proper cancellation, update your method to accept and use a `CancellationToken`.

### DisposeCommands() Helper Method

When using the source generator with async commands (those returning `Task`), a `DisposeCommands()` helper method is automatically generated. This method disposes all async commands, making resource cleanup simple and consistent.

#### Generated DisposeCommands() Method

The source generator creates a `DisposeCommands()` method that calls `Dispose()` on all async commands:

```csharp
public partial class MyViewModel : ViewModelBase
{
    [RelayCommand]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(1000, cancellationToken);
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        await Task.Delay(1000);
    }

    // Generator creates:
    // - LoadAsyncCommand (IRelayCommandAsync)
    // - SaveAsyncCommand (IRelayCommandAsync)
    // - DisposeCommands() method
}
```

**Generated code:**

```csharp
public partial class MyViewModel
{
    private IRelayCommandAsync? loadAsyncCommand;
    private IRelayCommandAsync? saveAsyncCommand;

    public IRelayCommandAsync LoadAsyncCommand => loadAsyncCommand ??= new RelayCommandAsync(/*...*/);

    public IRelayCommandAsync SaveAsyncCommand => saveAsyncCommand ??= new RelayCommandAsync(/*...*/);

    public virtual void DisposeCommands()
    {
        LoadAsyncCommand.Dispose();
        SaveAsyncCommand.Dispose();
    }
}
```

Without `SupportsCancellation = true` there is no cancel command and no `Cancel…()` method, and `LoadAsync` gets `CancellationToken.None`.

#### Using DisposeCommands() in Your ViewModel

Simply call `DisposeCommands()` from your ViewModel's `Dispose()` method:

```csharp
public partial class MyViewModel : ViewModelBase, IDisposable
{
    [RelayCommand]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(1000, cancellationToken);
    }

    public void Dispose()
    {
        DisposeCommands(); // Automatically disposes all async commands
    }
}
```

#### Benefits

- ✅ **No manual disposal code** - The generator handles all command disposal
- ✅ **Consistent API** - Same disposal pattern across all ViewModels
- ✅ **No casting required** - Clean API without `(command as IDisposable)?.Dispose()`
- ✅ **Automatically updated** - Adding new async commands updates `DisposeCommands()` automatically
- ✅ **Type-safe** - Only disposes commands that actually implement `IDisposable`

#### Multiple Commands Example

When you have multiple async commands, `DisposeCommands()` disposes all of them:

```csharp
public partial class DashboardViewModel : ViewModelBase, IDisposable
{
    [RelayCommand]
    private async Task LoadUsersAsync(CancellationToken ct) { /*...*/ }

    [RelayCommand]
    private async Task LoadOrdersAsync() { /*...*/ }

    [RelayCommand(SupportsCancellation = true)]
    private async Task LoadReportsAsync(CancellationToken ct) { /*...*/ }

    public void Dispose()
    {
        DisposeCommands(); // Disposes all async commands: LoadUsersAsyncCommand, LoadOrdersAsyncCommand, and LoadReportsAsyncCommand
    }
}
```

**Generated DisposeCommands() method:**

```csharp
public virtual void DisposeCommands()
{
    LoadUsersAsyncCommand.Dispose();
    LoadOrdersAsyncCommand.Dispose();
    LoadReportsAsyncCommand.Dispose();
}
```

#### Note

The `DisposeCommands()` method is automatically generated when your ViewModel has at least one async command (those returning `Task`). All async commands implement `IDisposable` and are included in the disposal method, regardless of whether they support cancellation or not. Synchronous commands (non-async) are not included as they don't require disposal.

It is `virtual`, so a view model derived from one with async commands overrides it and calls `base.DisposeCommands()`: disposing through the base class disposes the commands of both. See [DisposeCommands() in a derived view model](../SourceGenerators/ViewModel.md#-disposecommands-helper-method).

### Combining with ExecuteOnBackgroundThread

```csharp
public partial class ProcessingViewModel : ViewModelBase
{
    [RelayCommand(ExecuteOnBackgroundThread = true, SupportsCancellation = true)]
    private async Task ProcessLargeDataAsync(CancellationToken cancellationToken)
    {
        // Runs on background thread with cancellation support
        await Task.Run(() =>
        {
            for (int i = 0; i < 1000000; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ProcessItem(i);
            }
        }, cancellationToken);
    }

    // Generator creates:
    // - ProcessLargeDataAsyncCommand with background execution
    // - ProcessLargeDataAsyncCancelCommand
    // - CancelProcessLargeDataAsync() method
}
```

### Migration from Manual to Source Generator

**Before (Manual):**

```csharp
public class MyViewModel : ViewModelBase
{
    public IRelayCommandAsync LoadDataCommand { get; }

    public MyViewModel()
    {
        LoadDataCommand = new RelayCommandAsync(LoadDataAsync);
    }

    private async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(1000, cancellationToken);
    }

    public void CancelLoad()
    {
        LoadDataCommand.Cancel();
    }
}
```

**After (Source Generator):**

```csharp
public partial class MyViewModel : ViewModelBase
{
    [RelayCommand(SupportsCancellation = true)]
    private async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(1000, cancellationToken);
    }

    // LoadDataAsyncCommand, LoadDataAsyncCancelCommand and CancelLoadDataAsync() are auto-generated
    // No constructor needed!
}
```

The generated command is `LoadDataAsyncCommand`, not `LoadDataCommand`: update the bindings, or keep the old name with `[RelayCommand("LoadData", SupportsCancellation = true)]`, which gives `LoadDataCommand`, `LoadDataCancelCommand` and `CancelLoadData()`.

### When to Use SupportsCancellation

| Scenario | Use SupportsCancellation? |
|----------|--------------------------|
| Method has `CancellationToken` parameter | Yes: without it the method gets `CancellationToken.None` and `Cancel()` has no effect |
| Method doesn't have `CancellationToken` parameter | Yes, if you need the cancel command or the `Cancel…()` method |
| Need explicit cancel method in code | Yes |
| Need to bind cancel button in XAML | Yes (it generates the cancel command) |
| Want consistent API across ViewModels | Yes |

## Binding to IsExecuting Property

All async commands expose an `IsExecuting` property that indicates whether the command is currently executing. This is useful for UI feedback, enabling/disabling buttons, and showing loading indicators.

### Basic Binding (WPF/Avalonia)

```xml
<!-- WPF / Avalonia -->
<StackPanel>
    <Button Content="Start Operation" Command="{Binding DoStuffAsyncCommand}" />

    <!-- Show execution status -->
    <TextBlock>
        <Run Text="IsExecuting: " />
        <Run FontWeight="Bold" Text="{Binding DoStuffAsyncCommand.IsExecuting, Mode=OneWay}" />
    </TextBlock>

    <!-- Loading indicator: WPF -->
    <ProgressBar IsIndeterminate="True"
                 Visibility="{Binding DoStuffAsyncCommand.IsExecuting, Converter={x:Static atcToolkitValueConverters:BoolToVisibilityVisibleValueConverter.Instance}}" />

    <!-- Loading indicator: Avalonia, whose IsVisible takes the bool -->
    <ProgressBar IsIndeterminate="True"
                 IsVisible="{Binding DoStuffAsyncCommand.IsExecuting}" />
</StackPanel>
```

### WinUI x:Bind Binding

WinUI's compiled bindings (`x:Bind`) require special handling for nested property paths. The source generator automatically handles this for you:

```xml
<!-- WinUI -->
<StackPanel>
    <Button Content="Start Operation" Command="{x:Bind ViewModel.DoStuffAsyncCommand}" />

    <!-- Show execution status -->
    <TextBlock>
        <Run Text="IsExecuting: " />
        <Run FontWeight="Bold" Text="{x:Bind ViewModel.DoStuffAsyncCommand.IsExecuting, Mode=OneWay}" />
    </TextBlock>

    <!-- Loading indicator -->
    <ProgressRing IsActive="{x:Bind ViewModel.DoStuffAsyncCommand.IsExecuting, Mode=OneWay}" />
</StackPanel>
```

**How it works:**

1. All async commands implement `INotifyPropertyChanged` and raise `PropertyChanged` when `IsExecuting`, `CanBeCanceled` or `IsCancellationRequested` changes
2. For WinUI, the source generator creates special command properties that re-raise `PropertyChanged` on the ViewModel when `IsExecuting` changes, and with `SupportsCancellation` also when `CanBeCanceled` or `IsCancellationRequested` does
3. This allows `x:Bind` to detect changes in the nested property path `ViewModel.DoStuffAsyncCommand.IsExecuting`
4. PropertyChanged events are automatically marshaled to the UI thread to prevent cross-thread exceptions

### Using with Cancel Button

The cancel command is disabled while there is nothing to cancel. To hide it instead, bind its `Visibility` to `CanBeCanceled`, or to `IsExecuting` as here:

```xml
<!-- WPF -->
<StackPanel Orientation="Horizontal">
    <Button Content="Start" Command="{Binding DoStuffAsyncCommand}" />
    <Button Content="Cancel" Command="{Binding DoStuffAsyncCancelCommand}"
            Visibility="{Binding DoStuffAsyncCommand.IsExecuting, Converter={x:Static atcToolkitValueConverters:BoolToVisibilityVisibleValueConverter.Instance}}" />
</StackPanel>
```

```xml
<!-- WinUI -->
<StackPanel Orientation="Horizontal" Spacing="10">
    <Button Content="Start" Command="{x:Bind ViewModel.DoStuffAsyncCommand}" />
    <Button Content="Cancel" Command="{x:Bind ViewModel.DoStuffAsyncCancelCommand}"
            Visibility="{x:Bind ViewModel.DoStuffAsyncCommand.IsExecuting, Mode=OneWay, Converter={StaticResource BoolToVisibilityVisibleValueConverter}}" />
</StackPanel>
```

### ViewModel Example

```csharp
public partial class MyViewModel : ViewModelBase
{
    [RelayCommand(SupportsCancellation = true, AutoSetIsBusy = true)]
    private async Task DoStuffAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(5000, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Task was cancelled
        }
    }

    // Generator creates:
    // - DoStuffAsyncCommand with IsExecuting property
    // - DoStuffAsyncCancelCommand for XAML binding
    // - CancelDoStuffAsync() method
    // - Automatic IsBusy = true/false management
}
```

### Platform-Specific Implementation Notes

**WPF & Avalonia:**
- Standard `{Binding}` automatically subscribes to `INotifyPropertyChanged` on intermediate objects
- No special handling required

**WinUI:**
- `x:Bind` only subscribes to PropertyChanged on the root ViewModel
- Source generator creates full properties (not expression-bodied) that wire up PropertyChanged subscriptions
- When `IsExecuting` changes (with `SupportsCancellation` also `CanBeCanceled` or `IsCancellationRequested`), the ViewModel raises PropertyChanged for the command property name
- PropertyChanged events are marshaled to the UI thread using `DispatcherQueue.TryEnqueue()`
- Not for commands generated in a view-model library without a platform package: it cannot know that its view uses `x:Bind`. Bind `IsBusy` there, or use `{Binding}`: see [View models in a library without a platform package](Readme.md#view-models-in-a-library-without-a-platform-package)

This ensures consistent behavior across all XAML platforms while optimizing for each platform's binding system.

## See Also

- [RelayCommand and RelayCommandAsync overview](Readme.md)
- [`IErrorHandler` — full contract & patterns](ErrorHandling.md)
- [`IErrorHandler`](../../src/Atc.XamlToolkit/IErrorHandler.cs) (source)
- [MVVM in WPF / WinUI / Avalonia](../Mvvm/Readme.md)
- [Source-generated commands and properties](../SourceGenerators/ViewModel.md)
