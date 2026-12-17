# Upgrading to version 5

Version 5 moves a few types to the namespace they belong in, makes fields of the command base classes private, and gives the XAML styler one way to format files and to load settings. Each breaking change below says what to change in your code. The behaviour changes after them keep your code compiling (one adds a nullable warning, and one a generator warning, `AtcXamlToolkit0032`, which stops a build that treats warnings as errors), but an application can notice them.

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

### Async commands: the cancellation state and a cancel command

`IRelayCommandAsync`, and so `IRelayCommandAsync<T>`, has three new members: `CanBeCanceled`, `IsCancellationRequested` and `CancelCommand` (see [Async Command Cancellation](Command/AsyncCommandCancellation.md#xaml-binding)). The toolkit's commands have them. A class that implements the interface itself adds them, and a class that derives from `RelayCommandAsyncBase` or `RelayCommandAsyncBase<T>` implements the new abstract `CreateCancelCommand()`: the command of the platform that calls `Cancel()` and can execute while `CanBeCanceled` is true.

```csharp
protected override IRelayCommand CreateCancelCommand()
    => new RelayCommand(Cancel, () => CanBeCanceled, keepTargetAlive: true);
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

### Validation and messaging

| What | Before | Now |
|------|--------|-----|
| `ClearAllErrors()` and `ValidateAllProperties()` | Raised `ErrorsChanged` once, with an empty property name. A binding asks again only for the property an event names, so WPF kept showing errors that were gone | Raise `ErrorsChanged` for each property whose errors changed, then once with an empty name as before. A property whose errors stay the same raises nothing |
| `ViewModelBase` created without a messenger | Took `Messenger.Default` in its constructor, so a view model created before `Messenger.OverrideDefault` kept sending to the old messenger | Reads `Messenger.Default` the first time it uses its messenger, and keeps it. A messenger given to the constructor or set with `init` is used as before |

### Source generators

| What | Before | Now |
|------|--------|-----|
| `[RelayCommand]` in a library that references `Atc.XamlToolkit` and no platform package | Generated no command, and reported `AtcXamlToolkit0026` | Generates `PortableRelayCommand`, `PortableRelayCommand<T>`, `PortableRelayCommandAsync` or `PortableRelayCommandAsync<T>`. `AtcXamlToolkit0026` is reported only when neither kind of command type exists |
| An attribute that does not resolve (a missing `using`, a namespace that does not exist) | Was found by its name, and generated the same code as the attribute that resolves | Generates nothing and reports nothing, also next to an attribute that resolves; the compiler's CS0246 says what is wrong. `[RoutedEvent]` on WinUI and Avalonia is still reported as `AtcXamlToolkit0010` |
| An attribute used through a `global using` alias declared in another file | Was not found: the class got no generated code and no warning | Is found, as an alias of the same file is |
| `[NotifyPropertyChangedFor]`, `[NotifyCanExecuteChangedFor]` or `[NotifyDataErrorInfo]` on a field without `[ObservableProperty]` | Did nothing. The names it gave were checked (`AtcXamlToolkit0005`, `0006`), and `[NotifyDataErrorInfo]` was an error in a class that cannot validate (`AtcXamlToolkit0009`) | Reported as `AtcXamlToolkit0032`, a warning, at the attribute, and its arguments are not checked. Add `[ObservableProperty]` to the field, or remove the attribute |
| A field with `[ObservableProperty]` and `[DependencyProperty]`, `[StyledProperty]` or `[AttachedProperty]` | Both generators made a property of it: in a view model it did not compile (`CS0102`), in a control `[ObservableProperty]` was reported as `AtcXamlToolkit0014` | It is the dependency, styled or attached property alone, and `[ObservableProperty]` is reported as `AtcXamlToolkit0013`. The same goes for a partial property with both |
| Code that writes the field of an `[ObservableProperty]` outside a constructor (`name = value;`, `count++`, `ref count`, `margin.Left = 4` on a struct field) | Compiled without a warning, and skipped the generated setter: no `PropertyChanged`, callbacks, `IsDirty`, broadcast or validation | Reported as `AtcXamlToolkit0033`, a warning, so a project that treats warnings as errors no longer builds. Set the property instead (`Name = value;`), or suppress the warning where skipping the setter is intended |
| CS0169, CA1823, IDE0051, CS8618 and IDE0044 on a field with `[DependencyProperty]`, `[StyledProperty]`, `[AttachedProperty]` or `[RoutedEvent]`, and CS8618 on an `[ObservableProperty(IsRequired = true)]` field | Reported, so projects turned them off for every field (`<NoWarn>CS0169;CS8618;CA1823</NoWarn>`) | Suppressed on those fields only. Remove the `NoWarn` and `.editorconfig` entries: the warnings then find unused fields and missing values elsewhere. CS0649 on a marker field is kept, as it means code reads the field instead of the property |
| A `[RelayCommand]` whose `CanExecute`, `ParameterValue(s)` or name the generated code cannot use, or whose command name the class declares | An error in the generated file (`CS0103`, `CS1503`, `CS0102` and the like) | The error `AtcXamlToolkit0034`, `0035` or `0036` at the argument; the command is generated without it, or not at all when the class declares its name |
| A `CanExecute` that names a member another source generator adds (one that is not the toolkit's) | Compiled | The error `AtcXamlToolkit0034`: the toolkit's generators do not see what other generators add. Name a member declared by hand that reads it, such as `private bool CanSaveNow => CanSave;` |
| A `CanExecute` method whose parameter takes the command's through a conversion that is not a reference conversion (`CanSave(long)` or `CanSave(int?)` for `Save(int)`) | Did not compile: the method group did not convert | Compiles: the method is called in a lambda where the types are not the same |
| A class with a member named like a generated backing field (`saveCommand`) or `ValueTask` adapter (`SaveAsTask`), or a base class with one it can use | Did not compile (`CS0102`), or hid the base member (warning `CS0108` in the generated file) | The generated member gets a number (`saveCommand2`) |
| An `async void` `[RelayCommand]` method | Compiled without a warning; its command is synchronous and does not see the method's exceptions | Reported as `AtcXamlToolkit0037`, a warning. Return `Task` |
| A `[RelayCommand]` whose command, cancel command or cancel method has the name of a member of a base class, such as the command of the base class's own `[RelayCommand]` | Hid it without `new`: warning `CS0108` in the generated file | Declared with `new`, and reported as `AtcXamlToolkit0038`, a warning, at the attribute. A project that treats warnings as errors still stops; rename the command, or suppress the warning where hiding is intended |
| A `[RelayCommand]` on an override of a method that has `[RelayCommand]` with the same command name | Generated a second command that hid the base class's (`CS0108`) | No command is generated, and `AtcXamlToolkit0038` says to remove the attribute: the base class's command calls the override |
| The generated `DisposeCommands()` | `public void` in every class. A view model whose base class also had async commands got a second one that hid the first (`CS0108`), so disposing through the base class left the derived class's commands undisposed. A class that declared its own got a duplicate (`CS0111`) | `public virtual` (`public` in a sealed class). Where a base class has one, it overrides it with its accessibility and calls `base.DisposeCommands()`; one that cannot be overridden, such as one built with an earlier version, is hidden with `new` and still called. None is generated in a class that declares `DisposeCommands()` itself |
| The `{Name}CancelCommand` of `[RelayCommand(SupportsCancellation = true)]` | A `RelayCommand` with a backing field of its own and no `CanExecute`: a Cancel button bound to it was always enabled | The async command's own `CancelCommand`, which can execute only while a run can be cancelled: the button is disabled when nothing runs, and from the press until the next run. No `{name}CancelCommand` field is generated |
| `[ObservableProperty(GeneratePartialHooks = true)]` | Declared `On{Name}Changing({Type} value)` and `On{Name}Changed({Type} value)` | Also declares and calls `On{Name}Changing({Type} oldValue, {Type} newValue)` and `On{Name}Changed({Type} oldValue, {Type} newValue)`, as CommunityToolkit.Mvvm does; the old value of a reference type is `{Type}?`. A method of the class with one of these names and two parameters of the property's type that is not `partial` now clashes with the declaration (`CS0111`): make it the hook (`partial void`), or rename it. The setter keeps the old value in a local named `__oldValue`, also for `BroadcastOnChange`, where it was `oldValue`: callback text that named `oldValue` reads `__oldValue` |
| `InvertCanExecute = true` without a `CanExecute`, or `CanExecute = ""` | Had no effect, without a warning | Reported as `AtcXamlToolkit0013`, a warning |
| The messages of `AtcXamlToolkit0005`, `0006`, `0009` and `0014` | Began with `Field 'name'`, or named it as `on field 'name'` | Name the member without the word field (`'name'`, `on 'name'`), as it can also be a partial property. A test that matches the text needs the new one |
| The `{Name}Property` identifier generated for a `[DependencyProperty]`, `[StyledProperty]` or `[AttachedProperty]` field or class attribute | Was declared `new` when a base class had a property named like the generated CLR property (CS0109, as the base class has no such identifier), and not when a base class had only a member named like the identifier (CS0108) | Is declared `new` when a base class has an accessible member of the identifier's own name; the CLR property is declared `new` for a base class property of its name, as before |
| On WPF, a `DefaultValue` or `DefaultValueExpression` the generated code writes as a value of another type than the property's, such as `DefaultValue = 1` on an enum or `DefaultValueExpression = "5"` on a `double` | Compiled; WPF threw `ArgumentException` when it registered the property, so the class failed the first time it was used | The error `AtcXamlToolkit0040` at the argument. Write a value of the property type (`Orientation.Vertical`, `5d`) |

### Value converters

| What | Before | Now |
|------|--------|-----|
| `Convert` of `BoolToInverseBoolValueConverter`, `BoolToVisibilityCollapsedValueConverter`, `BoolToVisibilityVisibleValueConverter`, `BoolToWidthValueConverter`, the four `StringNullOrEmptyTo...ValueConverter`, `ToLowerValueConverter` and `ToUpperValueConverter`, given `null` or a value of another type | Threw `UnexpectedTypeException`. WPF does not catch an exception from a converter, so a binding to a property that was null for a moment could end the application | Returns the unset value (`DependencyProperty.UnsetValue`, on Avalonia `AvaloniaProperty.UnsetValue`), so the binding shows its `FallbackValue`. On WinUI, `x:Bind` casts the result, so a bad value there gives `InvalidCastException` |
| `ConvertBack` of the same converters and of both `NullToVisibility...ValueConverter`, given such a value | Threw `UnexpectedTypeException` | Leaves the source unchanged: returns `DependencyProperty.UnsetValue`, on Avalonia `BindingOperations.DoNothing` |

`ValueConverterBase` still throws from its `IValueConverter` methods. Its protected `TryConvert` and `TryConvertBack` are what return the unset value.

### Behaviors

| What | Before | Now |
|------|--------|-----|
| Avalonia `FocusBehavior` on an element that is not focusable, or not a tab stop | Set `Focusable` and `KeyboardNavigation.IsTabStop` to `true`, and left them so | Changes neither, as on WPF and WinUI. Set `Focusable="True"` on a `Border` or a panel that should take focus |
| Avalonia `FocusBehavior` with `HasInitialFocus` | Focused when the element was attached to the visual tree | Focuses when the element is loaded (`Loaded`, `IsLoaded`), as on WPF and WinUI |
| Avalonia `FocusBehavior`: an exception in the deferred focus or select-all | Ended in a task nobody observed | Surfaces on the UI thread, as on WPF and WinUI |
| WinUI and Avalonia `KeyboardNavigationBehavior`: a key whose command can execute, pressed in a child such as a `TextBox` | The child got the key first. On WinUI the behavior then ran the command too, on Avalonia only when the child left the key unhandled | The behavior sees the key first (tunnelling, as on WPF), runs the command and marks the key as handled, so the child does not get it. Return `false` from `CanExecute` to leave a key to the child |
| WPF `EventToCommandBehavior.Command` | `ICommand` | `ICommand?`, as on WinUI and Avalonia: it is `null` until it is bound. Code that reads it gets a nullable warning |
| Avalonia `EventToCommandBehavior` on an event whose handler is not of the `(object, EventArgs)` shape, such as an `Action<T>` or an `EventHandler<T>` of a struct | `ArgumentException` when the behavior was attached | Attaches, as on WPF and WinUI |
| `EventToCommandBehavior` with `PassEventArgsToCommand` on an event whose handler has one parameter, such as an `Action<T>` | The command got `null` on WPF and WinUI | The command gets the parameter's value |
| `EventToCommandBehavior` on an event whose handler returns a value, such as a `Func<T, bool>` | An exception when the behavior was attached, on all three platforms | Attaches; the handler returns the type's default value (`false`, `null`) after it runs the command |

### `AnimationBehavior`

| What | Before | Now |
|------|--------|-----|
| A slide or scale animation on an element with a `RenderTransform` of its own | A transform of the type the animation needs was animated in place (on WPF one from a `Style` is frozen, and the animation threw `InvalidOperationException`); any other transform was replaced | `RenderTransform` becomes a `TransformGroup` of the behavior's scale, the element's own transform and the behavior's translation. The element's own transform is kept and never changed |
| A slide and a scale on the same element | Each replaced the other's transform | They share one group, so both show |
| `RenderTransformOrigin` | A scale animation set it to the centre | Not changed. On WPF and WinUI the scale is about the centre of the element; on Avalonia about `RenderTransformOrigin`, the centre unless it is set |
| Code that reads `RenderTransform` as a `TranslateTransform` or `ScaleTransform` after an animation | Got the animated transform | Gets the `TransformGroup`: the behavior's `ScaleTransform` is its first child, its `TranslateTransform` its last |
| `FadeOut` on WPF and WinUI | Started at opacity 1, so a fade-out that interrupted a fade-in jumped to full opacity first | Starts at the opacity the element has, as on Avalonia |
| Fades on Avalonia | Linear | Eased, as on WPF and WinUI: a fade-in eases out, a fade-out eases in (cubic) |
| A new animation on Avalonia while one plays | The one playing went on under the new one | The new one stops the one playing of the same kind (fade, slide or scale), as on WPF. Animations of the other kinds go on |

### Main window view models

| What | Before | Now |
|------|--------|-----|
| WPF `MainWindowViewModelBase` when the window is loaded | Maximized the window when its declared `Width` or `Height` was at least that of the primary screen, so a window without a declared size, or one that fills the work area, was not maximized | Maximizes it when its actual width or height is at least the work area's, as on WinUI and Avalonia |
| WinUI `MainWindowViewModelBase.ApplicationExitCode` | Not used: `Application.Exit()` takes no exit code | Set as `Environment.ExitCode` before the application exits |

### WPF: `BindingErrorTraceListener`

| What | Before | Now |
|------|--------|-----|
| `BindingErrorTraceListener.StartTrace()` and `ShowMessageBoxOnError` | `ShowMessageBoxOnError` was `true`, so each binding error also opened a modal `MessageBox` | `false`: each error goes to `BindingErrorOccurred` only, as on WinUI and Avalonia. For a dialog per error while debugging, call `StartTrace(SourceLevels.Error, TraceOptions.None, showMessageBoxOnError: true)`. A UI test or harness that looks for the "Binding Error" dialogs keeps passing but checks nothing until the application passes `showMessageBoxOnError: true` |

### XAML styler

| What | Before | Now |
|------|--------|-----|
| Line breaks of `XamlStylerService.StyleDocument` with the default `LineEnding` | `Environment.NewLine`, so an LF document came back with CRLF on Windows | The line break of the document |
| An element that is not inline, such as a `Button`, right after text in a `TextBlock` or `Paragraph` | Put on a line of its own, which adds a space that shows | Stays on its line, after the text |
| The text of an inline element in a `TextBlock` or `Paragraph` that holds another inline element, written on one line (`<Bold>3 <Italic>new</Italic> messages</Bold>`) | Split over lines: the text after the start tag and the text after the inner element each went on a line of their own | Stays on the line of the element, with one space where the source had white space. Text written over several lines, and the content of a start tag broken over lines, keep their lines. Files with such content change once when formatted |
| `Figure`, `Floater` and `TimeSpan` | `Figure` and `Floater` were formatted as blocks, and `TimeSpan` as inline, because its name ends with `Span` | `Figure` and `Floater` are inline, `TimeSpan` is not |
| A `Settings.XamlStyler` that names a setting by its C# name, for the four settings whose C# name differs from the key | The setting was ignored | It is read, with a note in `XamlStylerSettings.ConfigFileWarnings`. When the file also has the key, the key wins. A key that is no setting is a note there too |

## After the upgrade: partial properties (optional)

Nothing in version 5 asks you to leave attributed fields: both forms are kept. To move a project to C# partial properties, which show the property where it is declared, the toolkit marks the fields that can be one with two info diagnostics that are off by default, `AtcXamlToolkit0041` (`[ObservableProperty]`, C# 14) and `AtcXamlToolkit0042` (`[DependencyProperty]` and `[StyledProperty]`, C# 13). Their fix converts a field, and `dotnet format` runs it over a solution:

```ini
[*.cs]
dotnet_diagnostic.AtcXamlToolkit0041.severity = suggestion
dotnet_diagnostic.AtcXamlToolkit0042.severity = suggestion
```

```bash
dotnet format analyzers MyApp.sln --diagnostics AtcXamlToolkit0041 AtcXamlToolkit0042 --severity info
```

Clear `AtcXamlToolkit0033` first, as the conversion makes every write of a field a set of its property. A field the conversion turns down stays a field and stays reported. See [Converting a project to partial properties](SourceGenerators/ViewModel.md#converting-a-project-to-partial-properties) and [for dependency properties](SourceGenerators/DependencyProperty.md#converting-a-project-to-partial-properties).
