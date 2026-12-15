# Upgrading to version 5

Version 5 moves a few types to the namespace they belong in, makes fields of the command base classes private, and gives the XAML styler one way to format files and to load settings. Each change below says what to change in your code.

## Breaking changes

### Weak delegates are in `Atc.XamlToolkit`

`WeakAction`, `WeakAction<T>`, `WeakFunc<TResult>`, `WeakFunc<T, TResult>`, `IExecuteWithObject` and `IExecuteWithObjectAndResult` were declared in the `System` namespace. They are now in `Atc.XamlToolkit`, so they no longer come into every file through implicit usings, and no future .NET type of the same name can clash with them.

```csharp
using Atc.XamlToolkit;

var action = new WeakAction(this, OnSaved);
```

`WeakActionAndToken`, which only the messenger used, is internal.

### `IErrorHandler` is in `Atc.XamlToolkit`

`IErrorHandler` moved from `Atc.XamlToolkit.Command` to `Atc.XamlToolkit`: the UI dispatchers take one too, and code that only uses a dispatcher no longer needs the command namespace. `CommandErrorHandler` stays in `Atc.XamlToolkit.Command`.

```csharp
// Before
using Atc.XamlToolkit.Command;

public sealed class LoggingErrorHandler : IErrorHandler { ... }

// After
using Atc.XamlToolkit;

public sealed class LoggingErrorHandler : IErrorHandler { ... }
```

### The command base classes have no protected fields

`RelayCommandBase`, `RelayCommandBase<T>`, `RelayCommandAsyncBase` and `RelayCommandAsyncBase<T>` kept their state in protected fields (`waExecute`, `wfCanExecute`, `execute`, `executeWithCancellation`, `errorHandler`, `isExecuting`, `cancellationTokenSource`). They are private. A command that derives from a synchronous base and needs to know whether it has a `canExecute` asks the new `HasCanExecute`:

```csharp
// Before
if (wfCanExecute is not null) { ... }

// After
if (HasCanExecute) { ... }
```

### WinUI: `InvokeIfRequired` returns `bool`

From another thread, the WinUI `DispatcherQueue.InvokeIfRequired` queues the action and returns at once. When the queue no longer accepts work (it is shutting down), it dropped the action without a word. It now returns `false` in that case, and `true` when the action ran or was queued, as `DispatcherQueue.TryEnqueue` does.

Code that calls it as a statement compiles unchanged, but has to be compiled again: the method returned `void` before. To notice a dropped action:

```csharp
if (!dispatcherQueue.InvokeIfRequired(() => Status = "Done"))
{
    // The window is closing; the action will not run.
}
```

### XAML styler: files go through `XamlFileFormatter`

`XamlStylerService.StyleFile` is removed. It formatted once, without checking that no content was lost. `XamlFileFormatter.FormatFile` does both, keeps the file's line endings and byte order mark unless `.editorconfig` sets them, and reports problems as a result instead of throwing:

```csharp
// Before
var changed = new XamlStylerService(new XamlStylerOptions()).StyleFile(path);

// After
var result = new XamlFileFormatter().FormatFile(path, write: true);
var changed = result.Written;
```

Instead of `StyleFile(path, forceUtf8Bom: true)`, set `charset = utf-8-bom` in `.editorconfig`: `FormatFile` then writes a byte order mark.

### XAML styler: one way to load settings

`new XamlStylerOptions(path)` and `XamlStylerOptions.FromConfigFile(path)` fell back to the defaults, without a word, for a file that was missing or invalid. Both are removed, and so is `XamlStylerOptions.FindConfigFile`, which searched up to the drive root.

| Before | Now |
|--------|-----|
| `new XamlStylerOptions(path)`, `XamlStylerOptions.FromConfigFile(path)` | `XamlStylerOptions.Parse(File.ReadAllText(path))`, which throws `JsonException` naming the key for an invalid file; or `XamlStylerSettingsResolver.Resolve(xamlPath)`, which also applies `.editorconfig` |
| `XamlStylerOptions.FindConfigFile(startPath)` | `XamlStylerSettingsResolver.FindConfigFile(startPath, searchToDriveRoot: true)`; with `false`, the search stops at the solution or repository folder |

### XAML styler: `LineEnding.Auto` is `LineEnding.Preserve`

`LineEnding.Auto` meant the system's line break in `XamlStylerService` and the document's in `XamlFileFormatter`. It is renamed `Preserve` and means the document's line break in both. Its value is still `0`, the default.

### XAML styler: internal types

`XamlLanguageOptions` is removed (nothing used `UnescapedAttributeCharacters` or `IsFormatable`), and so is the second parameter of the `XamlStylerService` constructor. `NameSelector`, `AttributeSelector`, `MarkupExtensionParser` and the parser's `Argument`, `NamedArgument`, `PositionalArgument`, `Value`, `LiteralValue` and `MarkupExtension` are internal.

## Behaviour changes

### WPF: `BindingErrorTraceListener`

| What | Before | Now |
|------|--------|-----|
| `BindingErrorTraceListener.StartTrace()` and `ShowMessageBoxOnError` | `ShowMessageBoxOnError` was `true`, so each binding error also opened a modal `MessageBox` | `false`: each error goes to `BindingErrorOccurred` only, as on WinUI and Avalonia. For a dialog per error while debugging, call `StartTrace(SourceLevels.Error, TraceOptions.None, showMessageBoxOnError: true)` |

### `AnimationBehavior`

| What | Before | Now |
|------|--------|-----|
| A slide or scale animation on an element with a `RenderTransform` of its own | A transform of the type the animation needs was animated in place (on WPF one from a `Style` is frozen, and the animation threw `InvalidOperationException`); any other transform was replaced | `RenderTransform` becomes a `TransformGroup` of the behavior's scale, the element's own transform and the behavior's translation. The element's own transform is kept and never changed |
| A slide and a scale on the same element | Each replaced the other's transform | They share one group, so both show |
| `RenderTransformOrigin` | A scale animation set it to the centre | Not changed. On WPF and WinUI the scale is about the centre of the element; on Avalonia about `RenderTransformOrigin`, the centre unless it is set |
| Code that reads `RenderTransform` as a `TranslateTransform` or `ScaleTransform` after an animation | Got the animated transform | Gets the `TransformGroup`: the behavior's `ScaleTransform` is its first child, its `TranslateTransform` its last |

### WinUI and Avalonia behaviors

| What | Before | Now |
|------|--------|-----|
| `FocusBehavior` on an element that is not focusable, or not a tab stop | Set `Focusable` and `KeyboardNavigation.IsTabStop` to `true`, and left them so | Changes neither, as on WPF and WinUI. Set `Focusable="True"` on a `Border` or a panel that should take focus |
| `FocusBehavior` with `HasInitialFocus` | Focused when the element was attached to the visual tree | Focuses when the element is loaded (`Loaded`, `IsLoaded`), as on WPF and WinUI |
| `KeyboardNavigationBehavior`: a key whose command can execute, pressed in a child such as a `TextBox` | The child got the key first. On WinUI the behavior then ran the command too, on Avalonia only when the child left the key unhandled | The behavior sees the key first (tunnelling, as on WPF), runs the command and marks the key as handled, so the child does not get it. Return `false` from `CanExecute` to leave a key to the child |

### XAML styler

| What | Before | Now |
|------|--------|-----|
| Line breaks of `XamlStylerService.StyleDocument` with the default `LineEnding` | `Environment.NewLine`, so an LF document came back with CRLF on Windows | The line break of the document |
