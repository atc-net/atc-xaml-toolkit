# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Repository Overview

This is the **Atc.XamlToolkit** repository, a cross-platform MVVM toolkit for building WPF, WinUI 3, and Avalonia applications. It targets .NET 10 (C# 14) and includes source generators to eliminate boilerplate code.

**Solution File:** The repository uses `Atc.XamlToolkit.slnx`, the new XML-based Visual Studio solution format introduced in Visual Studio 2022 17.11+. All dotnet CLI commands work normally with this format.

## Build Commands

```bash
# Restore NuGet packages
dotnet restore

# Build in Debug mode
dotnet build

# Build in Release mode (warnings treated as errors)
dotnet build -c Release

# Build NuGet packages (package validation fails the pack on a public API break against the baseline)
dotnet pack -c Release

# Run all tests
dotnet test

# Run tests in Release mode
dotnet test -c Release --no-build

# Run tests for a specific project
dotnet test test/Atc.XamlToolkit.Tests/
dotnet test test/Atc.XamlToolkit.Wpf.Tests/
dotnet test test/Atc.XamlToolkit.WinUI.Tests/
dotnet test test/Atc.XamlToolkit.Avalonia.Tests/
dotnet test test/Atc.XamlToolkit.SourceGenerators.Tests/
dotnet test test/Atc.XamlToolkit.XamlStyler.Tests/

# Run sample applications (for testing/debugging)
dotnet run --project sample/Atc.XamlToolkit.WpfSample/
dotnet run --project sample/Atc.XamlToolkit.WinUISample/
dotnet run --project sample/Atc.XamlToolkit.AvaloniaSample/

# Run the benchmarks (BenchmarkDotNet, Release only; the filter selects which)
dotnet run -c Release --project benchmark/Atc.XamlToolkit.Benchmarks -- --filter *
```

## Project Structure

The repository is organized into distinct platform-specific and shared packages:

### Core Projects (`./src/`)

- **Atc.XamlToolkit** - Base package with platform-agnostic MVVM infrastructure:
  - `buildTransitive/Atc.XamlToolkit.targets`: warns `AtcXamlToolkitCfg0001` when the consumer's C# compiler is older than the Roslyn version the generators reference. When `Microsoft.CodeAnalysis.CSharp` is raised in the generator project, raise `_AtcXamlToolkitMinimumCompilerVersion` with it (`CompilerVersionCheckTests` fails until then), and the SDK version in `README.md` and `docs/GettingStarted.md`
  - `ViewModelBase`, `ObservableObject`
  - Command interfaces and base implementations
  - `PortableRelayCommand`, `PortableRelayCommand<T>`, `PortableRelayCommandAsync`, `PortableRelayCommandAsync<T>`: the commands of a library without a platform package (`[RelayCommand]` creates them there); `CanExecuteChanged` is raised on the `SynchronizationContext` of the thread that subscribed (internal `PortableCanExecuteChangedEvent`), with no requery after input
  - Messaging system (Messenger, GenericMessage, etc.); `RequestMessage<TResponse>` / `AsyncRequestMessage<TResponse>` (`IRequestMessage`) are sent with the `MessengerExtensions.Request` extension, which keeps the message's own type as `TMessage` (the messenger delivers by `typeof(TMessage)`) and throws when nobody replied; a second `Reply` throws
  - `CultureChange.NotifyChanged()`, `ICultureChangeListener`, `[NotifyOnCultureChange]`: view models that follow a language or format switch (weak registry, two phases: every hook, then every raise)
  - `Interaction<TInput, TOutput>` (`Mvvm/`): a question a view model asks its view with `HandleAsync`, answered by the newest handler the view registered (`RegisterHandler` returns the registration, disposed to remove it). A handler runs on the `SynchronizationContext` of the thread that registered it; with no handler the task faults with `UnhandledInteractionException`, which names the interaction (`[CallerMemberName]` of the initializer)
  - Data converters base classes
  - Performance utilities (BooleanBoxes; `WeakAction` / `WeakFunc` in the `Atc.XamlToolkit` namespace, under `WeakDelegates/`)
  - `Threading/`: `IUiDispatcher` (run work on the UI thread from a view model), `UiDispatcherPriority`, `InlineUiDispatcher` (runs inline, for tests)

- **Atc.XamlToolkit.Wpf** - WPF-specific implementation:
  - WPF command implementations (RelayCommand, RelayCommandAsync)
  - WPF-specific behaviors (EventToCommandBehavior, AnimationBehavior, FocusBehavior, KeyboardNavigationBehavior). `EventToCommandBehavior` takes an event of any handler type on all three platforms, and its command gets what `EventArgsConverter` returns, else the event args (`PassEventArgsToCommand`), else `CommandParameter`. `HandledEventsToo` subscribes through the routed event instead of the CLR event (WPF `EventManager.GetRoutedEventsForOwner` up the base types; Avalonia `RoutedEventRegistry` and the generic `AddHandler<TEventArgs>`, `HandledEventsTooHandlers`, as the `Delegate` overload wraps exceptions in `TargetInvocationException`; WinUI `UiElementRoutedEvents`, the fixed list of `UIElement` identifiers), and `MarkAsHandled` sets `Handled` after the command ran (WinUI: `HandledEventArgsSetters`, a table of the WinUI types with `Handled`). The WinUI tests check both WinUI lists against the WinUI assembly (`InternalsVisibleTo`)
  - WPF value converters
  - MainWindowViewModelBase for WPF lifecycle management
  - `WpfUiDispatcher`

- **Atc.XamlToolkit.WinUI** - WinUI 3-specific implementation:
  - WinUI command implementations
  - WinUI behaviors
  - WinUI value converters (they use the culture of the binding's `ConverterLanguage`, else `CultureInfo.CurrentCulture`: internal `ConverterLanguage.ToCulture()`); `MultiBoolToBoolValueConverter` and `MultiBoolToVisibilityVisibleValueConverter` also have static `And` / `Or` (2 to 4 `bool` values) for `x:Bind`, as WinUI has no `MultiBinding`
  - MainWindowViewModelBase for WinUI lifecycle
  - `WinUiDispatcher` (create it on the UI thread, or pass the `DispatcherQueue`)

- **Atc.XamlToolkit.Avalonia** - Avalonia-specific implementation:
  - Avalonia command implementations
  - Avalonia behaviors, on `Xaml.Behaviors.Interactivity` (the Avalonia 12 line of the behaviors; the `Avalonia.Xaml.Behaviors` package id stops at Avalonia 11 and fails to load on 12 once a behavior is added to `Interaction.Behaviors`, which `InteractionBehaviorsTests` covers)
  - Avalonia value converters
  - WPF and Avalonia map the XAML namespace `https://github.com/atc-net/atc-xaml-toolkit/tree/main/schemas/xaml-toolkit` to the behaviors, `Mvvm` (`WindowCloser`) and the converters (`AssemblyInfo.cs`); `.../schemas/value-converters` maps the converters only
  - MainWindowViewModelBase for Avalonia lifecycle
  - `AvaloniaUiDispatcher`

- **Atc.XamlToolkit.SourceGenerators** - Roslyn source generators (netstandard2.0):
  - ViewModelGenerator - Processes `[ObservableProperty]`, `[ComputedProperty]`, `[RelayCommand]`, `[INotifyPropertyChanged]`
  - ObservableDtoViewModelGenerator - Processes `[ObservableDtoViewModel]`
  - `Analyzers/ObservablePropertyFieldWriteAnalyzer` - a `DiagnosticAnalyzer` in the same assembly (no `Microsoft.CodeAnalysis.Workspaces`, so it needs no assembly of its own; the code fixes have one): `AtcXamlToolkit0033` for a write to an `[ObservableProperty]` or `[DirectProperty]` field (assignment, increment, `ref`/`out`, deconstruction; also of a field or property of a struct field, not a method called on it) outside the object's own constructor and object initializers. It runs on the compilation with the generated files, skips generated code, an `[ObservableProperty]` field with a framework-element attribute (a `[DirectProperty]` beside it makes the property), a `[DirectProperty]` field beside another property attribute or passed by `ref` to `AvaloniaObject.SetAndRaise` (`ObservablePropertyFieldReferences.IsPassedToSetAndRaise`), and a field with no generated property. It names the property to set in the diagnostic's properties (`PropertyToSetKey`, for the code fix) only where the property can take the write: not `ref`/`out` or a struct member, and not in the property's partial hooks or a method its callbacks name, which run in the setter. Tests: `RunAnalyzerAfterGeneratorsAsync<TAnalyzer>`, and `RunAnalyzerAfterGeneratorsForAvaloniaConsumerAsync<TAnalyzer>` / `CodeActionTestRunner.ApplyCodeFixForAvaloniaConsumerAsync` with the real Avalonia (`CreateAvaloniaConsumerCompilation`) for `[DirectProperty]`, whose generated setter must bind
  - `Analyzers/PartialPropertyCandidateAnalyzer` - `AtcXamlToolkit0041` (`[ObservableProperty]`, C# 14) and `AtcXamlToolkit0042` (`[DependencyProperty]` / `[StyledProperty]`, C# 13): Info, off by default, on a field that has a generated instance property (`ToolkitGeneratedCode.HasGeneratedInstanceProperty`: declared only in trees the three generators made, `IsMadeByTheGenerators`, and no other attributed field or class attribute giving its name, of which the generator makes one), not with `GenerateClrAccessors = false` nor on `[AttachedProperty]` / `[DirectProperty]`. It checks only what the field shows: the fix refuses the rest, and a refused field stays reported, so what is left after `dotnet format` is the to-do list. Tests: `RunRulesOffByDefaultAfterGeneratorsAsync<TAnalyzer>` (and `...ForLanguageVersionAsync`, `...ForAvaloniaConsumerAsync`) turn the rules that are off by default on
  - `Analyzers/MarkerFieldDiagnosticSuppressor` - a `DiagnosticSuppressor` (`AtcXamlToolkitSPR0001`-`0006`): CS0169, CA1823, IDE0051, CS8618 and IDE0044 on a field with `[DependencyProperty]`, `[StyledProperty]`, `[AttachedProperty]` or `[RoutedEvent]` (the generated code never uses it; not on a `[DirectProperty]` field, which is the value), and CS8618 on an `[ObservableProperty(IsRequired = true)]` field whose required property exists. CS8618 with a constructor sits at the constructor, the field in `AdditionalLocations[0]`. Not CS0649 (code reads the marker field) nor CS0414 / IDE0052 (its initializer is ignored). So the repository has no `NoWarn` or `.editorconfig` entry for these. Tests: `GetInputWarningsAfterGeneratorsAsync` with `PrivateFieldRulesTestAnalyzer`, which reports CA1823, IDE0051 and IDE0044 as the analyzers a test compilation does not run
  - FrameworkElementGenerator - Processes `[DependencyProperty]`, `[StyledProperty]` (Avalonia), `[DirectProperty]` (Avalonia), `[AttachedProperty]`, `[RoutedEvent]` (WPF only), `[DefaultStyleKey]` (WPF, Avalonia), `[TemplatePartField]`, `[UseDependencyPropertyTemplate]` / `[DependencyPropertyTemplate]`, and `[RelayCommand]` in controls, behaviors and helpers

- **Atc.XamlToolkit.SourceGenerators.CodeFixers** - the code fixes of the generators' and analyzers' diagnostics and the refactorings (netstandard2.0), an assembly of their own because they reference `Microsoft.CodeAnalysis.Workspaces` (`RS1038`). The core package packs it beside the generator in `analyzers/dotnet/cs` (the compiler finds no analyzer in it; the IDE loads it). `Microsoft.CodeAnalysis.CSharp.Workspaces` is pinned to the generator's `Microsoft.CodeAnalysis.CSharp` version (`CompilerVersionCheckTests`). It reaches the generator's internals (`InternalsVisibleTo`):
  - `CodeFixes/ObservablePropertyFieldWriteCodeFixProvider` - `AtcXamlToolkit0033`: puts the property the diagnostic names in place of the field reference, as `this.Name` where a local or parameter hides it (bound speculatively, `PropertyReferences`), Fix All by `BatchFixer`
  - `Refactorings/FieldToPartialPropertyRefactoringProvider` - an attributed field to a partial property through `FieldConversions` (an `IFieldConversion` per field; several applied in one rewrite per document, kept apart by `Conflict`). An `[ObservableProperty]` field to a C# 14 partial property (`PartialPropertyConversion`, the declaration from `PartialPropertyDeclarations`): `PropertyName` / `SetterAccessModifier` / `IsRequired` become the declaration's, an attribute not valid on a property gets `field:`, every reference (`SymbolFinder`, crefs included; those of the field's own project, each once, as a project with two target frameworks has each file twice) becomes the property. Every write becomes a set, so it is refused where that would not compile or would change behaviour: `ref`/`out`/`in`/`ref` expression, `FieldWrite.InPlace`, a mutating call on a struct field, a write the setter runs itself (`ObservablePropertyFieldReferences.RunsInTheSetter`), a string of a toolkit attribute of the class naming the field (callbacks, `CanExecute`: copied into generated code; a `nameof` is renamed; not a display text, `Category`, `Description` or a `[PropertyDisplay]` label, which is written as a string), and a constructor or object-initializer write when the setter does more than notify; also a field with a modifier besides `private` (`readonly`, `volatile`, `static`), two declarators, before C# 14. A `[DependencyProperty]` / `[StyledProperty]` field to a C# 13 partial property (`DependencyPropertyConversion`, `DependencyPropertyShape`): the declaration comes from the generator's model (`FrameworkElementInspectorHelper.InspectPropertyAttribute`: `Name`, `MemberAccessModifier` narrowed, `UseNewKeyword`, `SetterKeyword`, none when `IsReadOnly`), so the generated code stays the same; `PropertyName` / `AccessModifier` / `SetterAccessModifier` and positional arguments leave the attribute. The field is a marker, so it is refused with an initializer, another attribute, any reference that is not a `cref` (renamed), `IsReadOnly` with a setter as accessible as the property, `GenerateClrAccessors = false`, a modifier besides `private` / `readonly`, two declarators, an attribute with a target, copied text naming it (`CopiedTextNames`), before C# 13
  - `CodeFixes/FieldToPartialPropertyCodeFixProvider` - `AtcXamlToolkit0041` / `0042`: the conversion of the refactoring, one equivalence key for both. Its Fix All (`FieldToPartialPropertyFixAllProvider`, Document / Project / Solution, what `dotnet format analyzers --diagnostics` runs) marks the fields with a `SyntaxAnnotation` and converts in passes: each pass works the pending conversions out on the current solution, applies those that do not `Conflict` with one applied before, and leaves the rest for the next (`this.next.count`). With no diagnostics it returns an action that changes nothing: `dotnet format` runs the fix of each project that references the package, all with the diagnostics found before the first run, which a later run does not find, and prints "Unable to fix" for no action
  - Tests (in the generator test project): `CodeActionTestRunner` runs a fix or a refactoring (at the `$$` caret of the first source) as the IDE does, on a workspace project with the generators as an analyzer reference, so the generated members bind. The refactoring tests also check that the result has no warning with the generators and that every generated setter is the same as before, the backing field aside; for a dependency or styled property, that the generated code is the same, its doc comments and `partial` aside. The analyzer's rules that are off by default are on in the runner, `ApplyFixAllAsync` runs a Fix All in any scope, and `ApplyFixAllAsDotnetFormatAsync` (and `...InTwoTargetsAsync`) as `dotnet format` does: the equivalence key of the first diagnostic of any id, `null` when it has no fix, one id, and the fix run once per project with the diagnostics of before the first run (`DotnetFormatDiagnosticProvider`)

- **Atc.XamlToolkit.XamlStyler** - XAML formatting engine (netstandard2.0 + net10.0), compatible with the XAML Styler extension for Visual Studio and its `Settings.XamlStyler` files; no dependency on the other packages:
  - `XamlStylerService` - formats XAML text with the options given (`LineEnding.Preserve` keeps the text's line break); files go through `XamlFileFormatter`. The defaults are the `XamlStylerOptions` property initializers, and `XamlStylerOptions.Parse` reads a `Settings.XamlStyler`
  - `Processing/` - `XamlFileFormatter` and `XamlStylerSettingsResolver`: settings per file from `Settings.XamlStyler` and `.editorconfig`, a result per file instead of exceptions, a content guard, writes through a temporary file and leaves a file another program saved meanwhile (`Error`); used by the atc-auto-formatter CLI. `Options/SettingsFileKeys` knows the keys of a `Settings.XamlStyler` (setting names, the C# names that differ, the keys only the Visual Studio extension uses): a key that is no setting, or a C# name, is a note in `XamlStylerSettings.ConfigFileWarnings`, not an error
  - Test input under `test/Atc.XamlToolkit.XamlStyler.Tests/TestData` is left unformatted on purpose; exclude it when formatting the repository
  - The sample XAML is formatted with the repository's `Settings.XamlStyler`: `SampleCorpusTests` checks each sample file as a check run would (`FormatFile(path, write: false)` is `Unchanged`), so a new or changed sample view is formatted with those settings

- **`src/Shared/`** - source files compiled into each platform package as an internal type of its own (a linked `Compile` item in each `.csproj`), so the packages share code without one depending on another's internals, which a consumer may update apart:
  - `Behaviors/EventHandlerAdapter.cs` - the handler `EventToCommandBehavior` adds to the event it finds by name, for any delegate type: a `(reference, reference)` handler binds to a method without compiled code, any other shape (a struct, one or no parameter, a return value) through an expression compiled once per handler type. The event args are the second parameter, or the only one

### Test Projects (`./test/`)

Each source project has a corresponding test project using xUnit, NSubstitute, AwesomeAssertions, and AutoFixture.

### Benchmark Project (`./benchmark/`)

`Atc.XamlToolkit.Benchmarks` (BenchmarkDotNet): `ObservableObject` property change, `Messenger`, the `ViewModelGenerator` on 200 view models, and `XamlStylerService`. It is not a test project and is not packed; see `docs/Performance/Readme.md`.

### Sample Projects (`./sample/`)

Sample applications demonstrating the toolkit for WPF, WinUI, and Avalonia.

**Sample Project Structure:**
- Each sample follows a consistent pattern with auto-discovery of views
- Views are organized in `SampleControls/[Category]/` folders (e.g., `SampleControls/FrameworkElements/`, `SampleControls/Behaviors/`)
- Component controls go in `[Category]Components/` subfolders
- MainWindowViewModel uses reflection to discover and display all views ending with "View" in `SampleControls` namespace
- Views automatically appear in TreeView navigation without manual registration

**Naming Conventions:**
- Views: `[Feature]View.xaml` and `[Feature]View.xaml.cs` (e.g., `AttachedPropertyView`, `DependencyPropertyView`)
- Components: `[ComponentName].xaml/.cs` in `[Category]Components/` folder
- Namespace: `Atc.XamlToolkit.[Platform]Sample.SampleControls.[Category]`
- Components namespace: `Atc.XamlToolkit.[Platform]Sample.SampleControls.[Category]Components`

**Platform XAML Differences:**
- WPF: Uses `clr-namespace:` for XML namespace declarations, no `Spacing` property on StackPanel
- WinUI: Uses `using:` for XML namespace declarations, has `Spacing` property
- Avalonia: Uses `clr-namespace:` and `using:` interchangeably, has `Spacing` property

## Architecture

### MVVM Pattern

The toolkit is built around the MVVM pattern with the following core components:

1. **ViewModelBase** - Base class for all ViewModels with:
   - INotifyPropertyChanged implementation via ObservableObject
   - INotifyDataErrorInfo implementation with validation support (through `ObservableValidator`)
   - Built-in properties: IsEnabled, IsVisible, IsBusy, IsDirty, IsSelected
   - Messenger integration for decoupled communication
   - Validation infrastructure using DataAnnotations
   - All ViewModelBase properties are marked with `[JsonIgnore]` to prevent serialization issues

2. **ObservableObject** - Lightweight base class providing INotifyPropertyChanged

3. **Commands** - Command infrastructure with:
   - Synchronous: `RelayCommand`, `RelayCommand<T>`
   - Asynchronous: `RelayCommandAsync`, `RelayCommandAsync<T>` (with cancellation token support)
   - Base classes in core package, platform-specific implementations in platform packages, and the portable commands in the core package for a library without a platform package
   - `IErrorHandler` (namespace `Atc.XamlToolkit`) for centralized error handling, used by the async commands and the UI dispatchers' `Post`; `CommandErrorHandler.Default` for the async commands given none (the generated ones)
   - The command base classes keep their state in private fields; a derived command asks `HasCanExecute` (sync bases) instead of reading a field

4. **Messaging** - Pub/sub messaging system for decoupled communication:
   - Messenger (singleton or instance)
   - GenericMessage<T>, NotificationMessage, PropertyChangedMessage<T>
   - Weak references to prevent memory leaks

### Source Generator System

The source generators use Roslyn to analyze code and generate boilerplate at compile-time:

**Key Components:**
- **Inspectors** - Analyze syntax nodes to detect attributes and gather metadata
- **Builders** - Generate C# source code from metadata
- **Models** - Data structures representing the metadata for code generation

**Generated Code Patterns:**
- Properties from fields: `[ObservableProperty] private string name;` → `public string Name { get; set; }`
- Partial properties (C# 14): `[ObservableProperty] public partial string Name { get; private set; }` → its implementation, `get => field;` and the setter, with the declaration's modifiers and accessor accessibility (`PartialPropertyModifiers`, `GetterAccessModifier` on `ObservablePropertyToGenerate`; `PropertySymbolExtensions.IsImplementablePartialDefinition()`). Nothing is copied from the declaration (the compiler merges the attributes of both parts); a declaration in a `#nullable disable` region gets its implementation in one (`NullableAnnotationsDisabled`). `PropertyName`, `SetterAccessModifier` and `IsRequired` are `AtcXamlToolkit0013` there, a property it cannot implement `AtcXamlToolkit0030`, a file before C# 14 `AtcXamlToolkit0031`. Code that looks for the `[ObservableProperty]` members of a class (base classes included) takes both `IFieldSymbol` and partial `IPropertySymbol` (`ViewModelGeneratorHelper.HasObservablePropertyAttribute(ISymbol)`)
- Partial dependency and styled properties: `[DependencyProperty]` / `[StyledProperty] public partial T Name { get; set; }` → the `NameProperty` field (with the property's accessibility, `new` over an accessible base member of that name) and `get => (T)GetValue(NameProperty);` / `set => SetValue(...)` (`PartialPropertyModifiers`, `GetterAccessModifier` on `BaseFrameworkElementPropertyToGenerate`; `FrameworkElementInspectorHelper.InspectPartialPropertyAttribute`; `PropertySymbolExtensions.IsImplementableWithoutBackingField()`). No `field`, so get-only is allowed and there is no C# 14 check. `PropertyName`, `AccessModifier`, `SetterAccessModifier`, `GenerateClrAccessors = false` and an initializer (CS8050) are `AtcXamlToolkit0013`, a property it cannot implement `AtcXamlToolkit0030`, one in a property template `AtcXamlToolkit0020`. `IsReadOnly = true` with a `set` accessor as accessible as the property is `AtcXamlToolkit0013` (the field form makes the key's setter private). A partial property left out would not compile, so it wins every name clash (`AtcXamlToolkit0019`): `FrameworkElementInspector` registers the partial properties' names before the attached properties are inspected, and `DependencyPropertyInspector` leaves out a field or class attribute of a partial property's name. `AtcXamlToolkit0032` on such a member points to the change callback or partial hooks instead of `[ObservableProperty]`. `[ObservableProperty]` beside `[DependencyProperty]`, `[StyledProperty]`, `[DirectProperty]` or `[AttachedProperty]` is left out by `ViewModelGenerator` and reported as `AtcXamlToolkit0013` (`ViewModelGeneratorHelper.GetFrameworkElementPropertyAttributeName`). The `{Name}Property` identifier gets `new` when a base class has an accessible member of that name (`IdentifierHidesInherited`), apart from the CLR property of a field, which gets it for a base property of its name (`UseNewKeyword`)
- Direct properties (Avalonia): `[DirectProperty]` on a private instance field, which is the value (the generated setter is `SetAndRaise(NameProperty, ref this.field, value)`), or on a C# 14 partial property (`ref field`, an initializer allowed, a `set` accessor needed; `GetDeclarationThatCanUseFieldKeyword`) → a `DirectProperty<TOwner, T>` registered with `RegisterDirect` (getter, setter unless `IsReadOnly`, `unsetValue`, `defaultBindingMode`, `enableDataValidation`). It is a `DependencyPropertyToGenerate` with `DirectPropertyBackingField` (the field's name, or `field`) and `IsReadOnlyDirectProperty`, in the list of the styled properties, so the callbacks share one static constructor; `UnsetValue` is read into the default value slot (`FrameworkElementPropertyOptions`). `FrameworkElementInspector.InspectDirectProperties` runs for a class that `CanOwnDirectProperties` (an `AvaloniaObject`), else `AtcXamlToolkit0039`; a `const`, `static`, `readonly` or `volatile` field, or one beside another property attribute (that one is generated), is `AtcXamlToolkit0013`, one in a property template `AtcXamlToolkit0020`, a partial property before C# 14 `AtcXamlToolkit0031`. `ClearValue(AvaloniaProperty)` leaves a direct property unchanged; the typed `ClearValue(DirectPropertyBase<T>)` and a binding that gives no value set the unset value. Docs: `docs/SourceGenerators/DirectProperty.md`
- Commands from methods: `[RelayCommand] private void Execute()` → `public IRelayCommand ExecuteCommand { get; }`
- Computed properties: `[ComputedProperty]` automatically detects dependencies and generates notifications
- DTO ViewModels: `[ObservableDtoViewModel]` wraps DTOs with INotifyPropertyChanged, IsDirty tracking, and validation
- Culture: `[NotifyOnCultureChange]` on a field, property or class → the class implements `ICultureChangeListener` (`partial void OnCultureChanged()`, `protected virtual` `RefreshCultureDependentStateCore()` / `RaiseCultureDependentPropertiesCore()`, overridden base first); `ObservableObject` registers in its constructor, an `[INotifyPropertyChanged]` class on its first `PropertyChanged` subscriber (`CultureChangeInspector`, `AtcXamlToolkit0022` / `0023`)
- Raising: a generated setter calls `OnPropertyChanged(<Name>ChangedArgs)` with a `private static readonly PropertyChangedEventArgs` field per raised name, which `BuilderBase.AppendPropertyChangedRaise()` collects and `GenerateEnd()` appends (a `nameof` argument that is a plain identifier, else the by-name call); `PropertyChangedRaiseInspector.UsesCachedArgs()` keeps the by-name call (`RaiseWithCachedArgs` on the models) for a class with no toolkit base or `[INotifyPropertyChanged]`, and for one whose own or non-toolkit base declares `RaisePropertyChanged(string)` / `OnPropertyChanged(string)`; an `[Obsolete]` property raises by name from its own setter. `ObservableObject.RaisePropertyChanged(string)` checks the name only when someone listens, and accepts the names an `ICustomTypeDescriptor` lists
- INPC on plain classes: `[INotifyPropertyChanged]` adds `PropertyChanged` event + `RaisePropertyChanged` / `OnPropertyChanged` / `OnPropertyChanged(PropertyChangedEventArgs)` / `Set<T>` to a partial class without requiring `ObservableObject` inheritance; composes with `[ObservableProperty]`
- Validation: `[NotifyDataErrorInfo]` on an `[ObservableProperty]` member, or on its class or a base class for a member with a `ValidationAttribute`, makes the setter call `ValidateProperty` (`ViewModelGeneratorHelper.ValidatesOnChange`, which the partial-property refactoring asks too). A member without one is left out under the class attribute, so errors set with `AddError` stay. On a class that is not an `ObservableValidator` the class attribute is `AtcXamlToolkit0009` at the attribute; a class whose only toolkit attribute it is needs no `partial` (`AtcXamlToolkit0002` leaves it out)

**Source Generator Attributes:**
- Located in `src/Atc.XamlToolkit/Mvvm/Attributes/`
- All attributes are runtime attributes (not compile-time only)
- Support callbacks, dependency tracking, and broadcasting changes via Messenger

### Platform Separation and Source Generator Platform Detection

Each platform package (Wpf, WinUI, Avalonia) has:
- Platform-specific command implementations (different ICommand interfaces)
- Platform-specific behaviors (using Microsoft.Xaml.Behaviors.* libraries)
- Platform-specific value converters (different IValueConverter interfaces)
- Shared namespace: All use `Atc.XamlToolkit` namespace via RootNamespace setting

**Critical Platform-Specific Features:**

1. **DependencyProperty / StyledProperty:**
   - WPF/WinUI: Use `[DependencyProperty]` → generates `DependencyProperty` with `PropertyMetadata`; on WPF with `FrameworkPropertyMetadata` when `Flags`, `DefaultUpdateSourceTrigger` or `IsAnimationProhibited` is set, or with the class `MetadataType` names
   - The attribute classes differ per platform (`src/Atc.XamlToolkit.{Wpf,WinUI,Avalonia}/Controls/Attributes/`): the WPF-only options (`Flags`, `IsReadOnly`, `AddOwnerOf`, `MetadataType`, ...) do not exist on the WinUI and Avalonia attributes, nor `CoerceValueCallback` / `ValidateValueCallback` on WinUI, so using one there is a compile error, not something the generator ignores
   - Avalonia: Use `[StyledProperty]` → generates `StyledProperty<T>` with `Avalonia.AvaloniaProperty.Register<>()`; `Inherits`, `DefaultBindingMode`, `CoerceValueCallback`, `ValidateValueCallback` and (styled only) `EnableDataValidation` become named arguments of `Register` / `RegisterAttached` (`GetAvaloniaRegistrationArguments`), and the Avalonia `[AttachedProperty]` `TargetType` is also `THost`
   - Avalonia uses plain bool values (no BooleanBoxes) and registers callbacks in static constructor via `.Changed.AddClassHandler<T>()`; a class with a static constructor of its own gets static field initializers instead
   - Avalonia: `[DirectProperty]` → `DirectProperty<TOwner, T>` with `AvaloniaProperty.RegisterDirect<,>()`, whose value is kept in a field of the control (see the generated code patterns above); the attribute exists in the Avalonia package only

2. **AttachedProperty:**
   - WPF/WinUI: Static owner class allowed
   - Avalonia: Owner class MUST be non-static and inherit from `AvaloniaObject`
   - Avalonia doesn't use BooleanBoxes for boolean setters

3. **RoutedEvent (WPF ONLY):**
   - WPF: Full support with `EventManager.RegisterRoutedEvent()`, routing strategies (Bubble/Tunnel/Direct)
   - WinUI 3: NOT supported - no `RoutedEvent` or `EventManager` classes exist
   - Avalonia: NOT supported - different event system, cannot create custom routed events
   - `RoutedEventAttribute` only exists in the WPF package, so `[RoutedEvent]` does not compile in a WinUI or Avalonia project
   - Source generator skips routed event generation for non-WPF platforms (the `XamlPlatform.Wpf` check in `FrameworkElementGenerator.Execute`) and reports `AtcXamlToolkit0010` (`FrameworkElementGeneratorHelper.RegisterRoutedEventOnNonWpfDiagnostic`)
   - Use standard .NET events for WinUI and Avalonia instead

4. **WinUI Threading and DispatcherQueue:**
   - **Critical**: `DispatcherQueue.GetForCurrentThread()` returns `null` when called from non-UI threads
   - Source generator captures DispatcherQueue **once at the start** of command execution (when on UI thread)
   - The captured DispatcherQueue is reused in try/finally blocks for `AutoSetIsBusy` property updates
   - This prevents `RPC_E_WRONG_THREAD` (0x8001010E) COM exceptions when PropertyChanged events trigger x:Bind updates
   - Implementation in `CommandBuilderBase.cs`: `BuildExecuteExpressionForAutoSetIsBusy()` and `AppendDispatcherInvokeAsync()`
   - WPF and Avalonia don't have this issue as their dispatchers handle cross-thread calls differently

5. **IsExecuting Property Binding Support:**
   - **All async commands now implement `INotifyPropertyChanged`** to support `IsExecuting` property bindings
   - `RelayCommandAsyncBase` and `RelayCommandAsyncBase<T>` raise `PropertyChanged` when `IsExecuting` changes
   - **WinUI-specific implementation**:
     - `RelayCommandAsync` and `RelayCommandAsync<T>` override `OnPropertyChanged()` to marshal events to UI thread
     - Uses `DispatcherQueue.TryEnqueue()` when called from background threads to prevent cross-thread exceptions
     - **Critical for x:Bind**: WinUI's compiled bindings only subscribe to PropertyChanged on the root ViewModel
     - Source generator creates special properties for WinUI async commands that re-raise PropertyChanged on the ViewModel when `IsExecuting` changes, and with `SupportsCancellation` also `CanBeCanceled` and `IsCancellationRequested`
     - This allows `{x:Bind ViewModel.DoStuffCommand.IsExecuting, Mode=OneWay}` to work correctly
   - **WPF/Avalonia**: Standard `{Binding}` automatically subscribes to intermediate objects in property paths
   - Implementation: `CommandBuilderBase.cs:AppendPublicProperties()` generates full properties for WinUI async commands

**Platform Detection:**
- Source generators use `XamlPlatform` enum (Wpf, WinUI, Avalonia) to generate platform-appropriate code
- Detection logic in `CompilationExtensions.GetXamlPlatform()` based on project references (WinUI is checked first, then WPF, then Avalonia; WPF is the fallback)

**Which classes FrameworkElementGenerator picks up:**
- A `partial` class is handled when:
  - The class or one of its members carries `[DependencyProperty]`, `[StyledProperty]`, `[AttachedProperty]`, `[RoutedEvent]`, `[DefaultStyleKey]`, `[TemplatePartField]` or `[UseDependencyPropertyTemplate]` (any class name, any base class), OR
  - It inherits from `UserControl`, `DependencyObject`, `FrameworkElement`, OR
  - It inherits from `AvaloniaObject` or `Window` (Avalonia windows and controls, the WinUI `Window`) and `ViewModelGeneratorHelper.CanRaisePropertyChanged` is false, so the two generators never both make its commands, OR
  - Its name ends with **"Attach"**, **"Behavior"**, or **"Helper"**
- The last three rules only matter for `[RelayCommand]` in a control, window, behavior or helper; `[RelayCommand]` alone does not qualify a class, so view model commands stay with `ViewModelGenerator`
- `ViewModelGeneratorHelper.GeneratesCommandsFor()` combines the three generators' rules; a `[RelayCommand]` in a partial class none of them handles is `AtcXamlToolkit0024`. `CompilationExtensions.UsesPortableRelayCommands()` (core package without a platform package) makes the three generators create the core's `PortableRelayCommand*` instead (`UsesPortableRelayCommands` on the models and `CommandBuilderBase`: no platform usings, no WinUI `x:Bind` re-raise, `AutoSetIsBusy` awaits with `ConfigureAwait(true)` and sets `IsBusy` inline or through the `IUiDispatcher` member); `LacksRelayCommandTypes()` (neither kind, an `Atc.XamlToolkit` older than the generator) drops the commands and reports `AtcXamlToolkit0026`
- The check is `HasAnythingAroundFrameworkElement()` in `NamedTypeSymbolExtensions.cs`
- A class marked `[DependencyPropertyTemplate]` gets no code of its own; its attributed fields are generated in every class that names it in `[UseDependencyPropertyTemplate(typeof(...))]` (`PropertyTemplateInspector.cs`, see `docs/SourceGenerators/PropertyTemplate.md`)
- The fields the generator skips (not private, PascalCase, a routed event field that is not a `RoutedEvent` or ends with `Event`), the partial properties it cannot implement (`AtcXamlToolkit0030`) and what a template carries besides its fields (`AtcXamlToolkit0020`) are reported by pipelines of their own in `FrameworkElementDiagnosticHelper.cs` (fields and properties share one, `RegisterMemberDiagnostics`), so a member or a template is reported once, also when the main pipeline drops the class. So is a `DefaultValue` that names a `PropertyDefaultValueConstants` constant the number type lacks, such as `NaN` on a `uint` (`AtcXamlToolkit0028`, an error; the generated code takes the type's default). `DefaultValueConstants.cs` is the one list of which type has which constant, shared with `ObjectExtensions.TransformDefaultValueIfNeeded()`. On WPF the same pipeline reports a default value the generated code writes as a value of another type than the property's (`AtcXamlToolkit0040`, an error; WPF throws when it registers the property): `DefaultValueTypeInspector` binds, where the attribute is, the `DefaultValueExpression` or the text `FrameworkElementInspectorHelper.GetStatedDefaultValueAsWritten()` gives (which `Extract` writes too), and accepts what WPF's check accepts: identity, boxing, an implicit reference conversion, `T` to `T?`, and a cast or unboxing unless the text is a literal or a `new`. A text that does not bind is not reported
- A Metadata attribute (`[PropertyDisplay]`, `[PropertyRange]`, `[PropertyEditorHint]`, `[PropertyBrowsable]`) on a field without `[ObservableProperty]` is `AtcXamlToolkit0029` (`ViewModelDiagnosticHelper`): only `ObservablePropertyInspector` copies field attributes to a property. `[NotifyPropertyChangedFor]`, `[NotifyCanExecuteChangedFor]` and `[NotifyDataErrorInfo]` on a field or property without `[ObservableProperty]` are `AtcXamlToolkit0032`, found by the per-class pipelines that check their arguments: each `ForDeclarationsWithAttributes` registers a `ForAttributeWithMetadataName` of its own, which binds its candidates on every edit, so widen a pipeline (as `ObservablePropertyMemberDiagnostics` takes fields and properties, `DeclarationOf.FieldOrProperty`) rather than add one
- The generators find a class by the full metadata names of its attributes (`ForAttributeWithMetadataName`, the lists in `AttributeMetadataNames`), so an alias of any file, a `global using` included, works, and an attribute that does not resolve (a missing `using`, another library's attribute of the same name) generates and reports nothing; `GetToolkitAttributeName()` skips one that does not resolve beside one that does. A name missing from a list drops what it finds: `GeneratorTests_ClassesFoundByTheirAttributes` has a case per attribute that needs a partial class. The one exception is the WPF-only `[RoutedEvent]` check (`AtcXamlToolkit0010`), which finds the attribute by the name it is written with (`GetSimpleAttributeName()`, a `using` alias of the same file included), because on WinUI and Avalonia the attribute does not resolve
- Common patterns: `DragBehavior`, `WatermarkTextBoxBehavior`, `CheckBoxHelper`

## Code Style and Rules

This repository uses the **ATC coding rules** (v1.0.0) defined in `.editorconfig`:

- **C# 14.0** with **nullable reference types enabled**
- **File-scoped namespaces** (IDE0160)
- **var** for all types (IDE0007/IDE0008)
- **Expression-bodied members** preferred
- **Private fields** use camelCase
- **Public members** use PascalCase
- **Interfaces** prefixed with 'I'
- **Generic type parameters** prefixed with 'T'
- **No public/protected fields** except const/static readonly
- **4 spaces** indentation (except for specific file types)
- **A comment directly above a member is a `///` XML doc comment** (`ATC240` of Atc.Analyzer): once a member has one, StyleCop asks for its `<param>`, `<typeparam>` and `<returns>` (SA1611, SA1618, SA1615), test methods included. A note that is not about the member goes inside its body (a blank line under the comment is SA1512)

**Analyzer Configuration:**
- Warnings are treated as errors in Release builds
- Multiple analyzers active: Atc.Analyzer, AsyncFixer, Asyncify, Meziantou, StyleCop, SonarAnalyzer
- AnalysisLevel: latest-All
- EnforceCodeStyleInBuild: true

**Important Suppressions:**
- IDE0058: Expression value is never used (disabled)
- SA1101: Prefix local calls with this (disabled)
- SA1200-SA1204: Ordering rules (disabled)
- CA1515: Make types internal (disabled for this library)

## Testing

- **Test Framework**: xUnit v3 with Xunit.StaFact for UI thread tests
- **Test Runner**: Microsoft.Testing.Platform (configured in `global.json`)
- **Mocking**: NSubstitute
- **Assertions**: AwesomeAssertions
- **Test Data**: AutoFixture with AutoFixture.Xunit3
- **Coverage**: Microsoft.Testing.Extensions.CodeCoverage
- Tests for source generators use `Microsoft.CodeAnalysis.CSharp` to verify generated code

## Source Generator Development

When working on source generators:

1. **Target Framework**: netstandard2.0 (required for Roslyn analyzers)
2. **Testing**: Use `Atc.XamlToolkit.SourceGenerators.Tests` project. A test compilation resolves the toolkit's attributes as a consumer's build does (`TestPlatformReferences`): the core package, `Atc`, the platform's attributes (WPF and WinUI compiled in memory from `src/*/Controls/Attributes/*.cs`, Avalonia from its package) and the SDK's implicit usings for the platform (no `System.IO` on WPF). The platform comes from the stub namespace in the input (`Microsoft.UI.Xaml`, `Avalonia`), else WPF. Other platform types (`UserControl`, `Brush`) do not resolve. `GeneratorTests_AttributesThatDoNotResolve` checks that an attribute that does not resolve generates and reports nothing, also beside one that resolves. `RunGeneratorWithLanguageVersion` parses the input as an earlier C# version (the generated files are parsed as the input is)
3. **Debugging**: Attach to a separate Visual Studio instance or use the sample projects
4. **Key Patterns**:
   - Inspectors detect and validate attributes on fields/methods/properties
   - An attribute's options are read once, into a record per attribute in `Models/AttributeOptions/` (`RelayCommandOptions`, `ObservablePropertyOptions`, `ObservableDtoViewModelOptions`, `FrameworkElementPropertyOptions`, `RoutedEventOptions`), through `AttributeArguments` (`Inspectors/Helpers/`): each argument from its bound value, else from the syntax as written (an argument that does not bind, such as `nameof` of a member the generators add). A literal reads the same either way; a type in `typeof` that does not bind is copied as written
   - The generators build their pipelines with `GeneratorPipelineHelper`: `CreateOnePerClass` (a `ForAttributeWithMetadataName` registration per attribute name; a class is analysed once, for the application that comes first in its source, and gives one model, with a hint name no other class has), `ForDeclarationsWithAttributes` (for a pipeline that only reports: each declaration that carries one of the attributes, on itself or on a member, looked at once, in the transform of its first application with the semantic model given there, never with the whole compilation, which would run on every edit; `DeclarationOf` picks the declaration, syntax only, so it is also the predicate and a node it turns down is never bound; `DeclarationContext.IsFirstFoundDeclarationOf` reports a class declared in parts once), `ForApplicationsOfAttributes` (the same, per application as written) and `RegisterProblemsOutput` (the diagnostics of the models with something to report, combined with the compilation). The transforms run again on every edit, for every node their predicate let through: read an attribute from the symbol's `AttributeData` (`IsAttribute`, bound once per compilation), not by binding its syntax, and compare names without building strings (`AttributeMetadataNames.Is`). `ViewModelGeneratorBenchmarks` measures it
   - `GeneratorTests_RelayCommand_EveryOptionCombination` compiles every combination of the `[RelayCommand]` options on every method shape; a change to the command expressions in `CommandBuilderBase` keeps it green
   - `RelayCommandArgumentsInspector` works out what the arguments of a `[RelayCommand]` give its command, and leaves out what the generated code could not use: a name that gives no identifier (the method's name instead, `AtcXamlToolkit0036`), `ParameterValue(s)` that do not fit the method (`0035`; a value is checked as the generated code writes it, bound speculatively where the attribute is), and a `CanExecute` of no usable member (`0034`; a member a generator adds is looked up where it comes from, an `[ObservableProperty]` field or a wrapped DTO). A `CanExecute` method is passed as a method group only when an overload has exactly the command's parameter types and returns `bool`, else called in a lambda (`CanExecuteUsesLambda`). `RelayCommandInspector` and `ViewModelDiagnosticHelper.GetRelayCommandArgumentDiagnostics` both call it, so what is left out is what is reported. A member the class declares with the command's name drops the command, with a cancel name its cancellation (`RelayCommandInspector.GetDeclaredNameReason`, `0036`); the private backing fields and `ValueTask` adapters get a number instead (`FieldName`). An `async void` method is `0037`
   - `InheritedCommandsInspector` works out what the members of a class's commands meet in its base classes. A base class in the compilation gets its commands from the generators, which the compilation lacks, so they are predicted exactly by running `RelayCommandInspector.Collect` on it (a partial class, `GeneratesCommandsFor`, not `LacksRelayCommandTypes`): a wrong `new` is CS0109, a wrong `override` CS0115. The prediction is kept per compilation in a static `ConditionalWeakTable` (as `CompilationExtensions.PlatformCache`), so the transforms of one edit inspect a base class once, not once per derived class. A command, cancel command or cancel method with the name of a base class's member is generated with `new` (`HidesInherited*` on `RelayCommandToGenerate`); the command is left out when its method overrides the method of that base command, or the member is abstract. Both are `AtcXamlToolkit0038`, reported from the models (`InheritedCommands`), which a class keeps when its only command is left out. `DisposeCommands()` (`DisposeCommandsToGenerate` on the three models) is `virtual` (plain in a sealed class), an `override` with the base method's accessibility that calls `base.DisposeCommands()`, or `new virtual` over one that cannot be overridden; none when the class declares one. Tests: `GeneratorTests_InheritedCommands`; the WPF sample's `TestInheritedCommands*ViewModel` builds a pair with warnings as errors
   - Builders construct code using StringBuilder and CodeAnalysis utilities
   - Models store metadata extracted by inspectors. They are immutable records (`init`, no `set`), so a cached model cannot be changed later: a model is built with `with`, and the `FrameworkElementInspectorHelper` steps take it by `ref` and replace it with a changed copy
   - Extensions provide reusable CodeAnalysis operations
   - A diagnostic with a `DiagnosticLocation` is reported from an output of its own, combined with `context.CompilationProvider` (only the models with something to report), through `DiagnosticLocation.ToLocation(compilation)`: then it points into the syntax tree and `#pragma` and `[SuppressMessage]` apply to it. The code generation output is not combined with the compilation, so it stays cached
   - A pipeline that only reports diagnostics, with no code generated from it, may carry `Diagnostic` or `Location` itself, as the `ViewModelDiagnosticHelper` pipelines (`EquatableArray<Diagnostic>`) and the routed event check (`RoutedEventLocations`) do. Its transform runs again for each compilation anyway, and the `Location`s of a file that was not edited stay equal, so the output is skipped. A record without a location would need a `Combine` with `context.CompilationProvider` to make the `Location`, which runs the output on every edit, for no gain. A model that code generation uses carries `DiagnosticLocation`, so its output stays cached. A `Diagnostic` compares its message arguments by reference, so such a pipeline passes names and literals as arguments, not text built in the transform, or it is re-run on every edit (`GeneratorTests_IncrementalCaching_PipelineValues`)
   - Generated code writes every type it uses with `global::` and its namespace, so a type or namespace in the consumer's code with the same name cannot take its place: fixed names come from `QualifiedNames.cs`, symbol types from `ToFullyQualifiedTypeName()`. `ToGeneratedCodeTypeName()` (the short name) is only for working out default values. The `using` directives stay, because user text copied from attributes (default values, callbacks) relies on them. When such text names something the generated file does not see otherwise, `CopiedTextImportsInspector` adds the `using` directives in scope where the attribute was written (the namespaces to `RequiredNamespaces`, `using static` and aliases to the models' `UsingDirectives`) and the namespaces that enclose a property template; text whose names resolve without them changes nothing. The members the generators add are not in the compilation they look at, so `GeneratedMemberNames.NamesAGeneratedMember` takes a name such as `SaveCommand` or a property from another field as seen when the class has the attributed member it is made from, or the DTO or property template it names with `typeof`. `RelayCommandInspector.HasIsBusyToSet` uses it too: `AutoSetIsBusy` in a class without an `IsBusy` it can set is `AtcXamlToolkit0013`, and the command is generated without the `IsBusy` code. Attributes copied from a field or a DTO property go through `CopiedAttributeExtensions.AddAttributesToCopy()`: kept as written when all arguments are literals, else rebuilt from `AttributeData` with `global::` names. A DTO property's attribute is also rebuilt when its short name finds another type in the view model's scope (`IsNameTakenInTheScopeOf`). The `ShadowedNames` folders under each sample's `SourceGeneratorTesting` declare such clashing types, so a short name in generated code breaks the sample builds

5. **Source Generator Architecture**:
   - `FrameworkElementGenerator` handles DependencyProperty / StyledProperty, AttachedProperty, RoutedEvent, DefaultStyleKey, TemplatePartField and property template generation
   - `ViewModelGenerator` handles ObservableProperty, ComputedProperty, and RelayCommand generation
   - `ObservableDtoViewModelGenerator` handles DTO wrapper generation
   - All generators in `src/Atc.XamlToolkit.SourceGenerators/Generators/`

6. **Key Files**:
   - Inspectors: `src/Atc.XamlToolkit.SourceGenerators/Inspectors/`
   - Builders: `src/Atc.XamlToolkit.SourceGenerators/Extensions/Builder/`
   - Models: `src/Atc.XamlToolkit.SourceGenerators/Models/`
   - Generated code appears in `obj/Debug/net10.0[-windows]/generated/Atc.XamlToolkit.SourceGenerators/`

7. **Platform-Aware Generation**:
   - Always check `XamlPlatform` enum when generating platform-specific code
   - Use conditional logic for features that differ between platforms (e.g., BooleanBoxes, callback registration)
   - Validate that WPF-only features (like RoutedEvent) don't generate code for other platforms

8. **Viewing Generated Code**:
   - Generated files are in `obj/[Configuration]/[TargetFramework]/generated/Atc.XamlToolkit.SourceGenerators/`
   - For WPF projects: `obj/Debug/net10.0-windows/generated/Atc.XamlToolkit.SourceGenerators/`
   - For WinUI projects: `obj/Debug/net10.0-windows10.0.19041.0/generated/Atc.XamlToolkit.SourceGenerators/`
   - For Avalonia projects: `obj/Debug/net10.0/generated/Atc.XamlToolkit.SourceGenerators/`
   - After changes to source generators, run `dotnet build-server shutdown` to force regeneration

## Important Conventions

### ViewModelBase Properties

All built-in ViewModelBase properties (IsEnabled, IsVisible, IsBusy, IsDirty, IsSelected) are marked with `[System.Text.Json.Serialization.JsonIgnore]` to prevent serialization issues when ViewModels are serialized.

### Validation

ViewModels support DataAnnotations validation:
- Call `InitializeValidation()` in constructor to enable
- Validation attributes can be on properties or backing fields (for source-generated properties)
- `ValidateProperty()` validates individual properties
- `ValidateAllProperties()` validates all properties
- `HasErrors` property indicates validation state

### Commands with Cancellation

Async commands support cancellation tokens:
- `RelayCommandAsync` can accept a `CancellationToken` parameter
- Commands automatically disable during execution
- `[RelayCommand(SupportsCancellation = true)]` generates cancel methods and cancel command properties
- When combined with `AutoSetIsBusy = true`, generates:
  - Automatic `IsBusy` property management with Dispatcher marshalling
  - `{CommandName}CancelCommand` property for XAML binding: the async command's own `CancelCommand`, which each command class creates (`CreateCancelCommand()`, the platform's `RelayCommand` or `PortableRelayCommand`) and which can execute only while `CanBeCanceled`. The bases raise `PropertyChanged` for `CanBeCanceled` and `IsCancellationRequested` and the cancel command's `CanExecuteChanged` when a run with a token starts or ends and when `Cancel()` cancels one (`AsyncRunTokenSources` holds the state)
  - `Cancel{CommandName}()` method for programmatic cancellation
  - Thread-safe UI updates via `Dispatcher.InvokeAsyncIfRequired()`
- Works with parameterized commands: generator creates correct lambda signatures (e.g., `async (query, cancellationToken) =>`)
- When a view model has exactly one `IUiDispatcher` member (a field, else a property, else a primary-constructor parameter), the `IsBusy` updates go through it, falling back to the platform's dispatcher while it is null; two or more report `AtcXamlToolkit0015`. Found by `UiDispatcherMemberInspector`, emitted by `CommandBuilderBase.AppendDispatcherInvokeAsync()` / `AppendDispatcherInvoke()`; only `ViewModelGenerator` sets it. See `docs/Threading/Readme.md`
- See `docs/Command/AsyncCommandCancellation.md` for details and comprehensive examples

### Package Validation

`src/Directory.Build.props` turns on package validation for the five packages against `PackageValidationBaselineVersion` (the last release). A pack that breaks the public API of that release fails (CP0002 and similar). An intended break is recorded with `dotnet pack <project> -c Release -p:GenerateCompatibilitySuppressionFile=true`, which writes the project's `CompatibilitySuppressions.xml`; commit it with the change. After a release, raise the baseline to it and delete the suppression files.

Package validation does not catch a member moved from an interface to its base interface: code compiled against the old version calls it on the interface that declared it, and gets `MissingMethodException`. Keep it declared there with `new`, as `IRelayCommand<T>.RaiseCanExecuteChanged` and `IRelayCommandAsync<T>.IsExecuting` / `Cancel` are.

### ObservableDtoViewModel

The `[ObservableDtoViewModel]` attribute generates wrapper ViewModels for DTOs:
- `IsDirty` property tracks changes
- `InnerModel` provides access to underlying DTO
- Supports `IgnorePropertyNames` and `IgnoreMethodNames` for selective generation
- `EnableValidationOnPropertyChanged` and `EnableValidationOnInit` copy validation attributes
- Works with `[ComputedProperty]` for automatic dependency detection

## Documentation

Comprehensive documentation is in the `./docs/` folder:
- Behaviors documentation in `docs/Behaviors/`
- Command documentation in `docs/Command/`
- Messaging documentation in `docs/Messaging/`
- Property metadata (`Atc.XamlToolkit.Metadata`) documentation in `docs/Metadata/`
- `BindingErrorTraceListener` documentation in `docs/Diagnostics/`
- UI dispatcher (`IUiDispatcher`) documentation in `docs/Threading/`
- MVVM documentation in `docs/Mvvm/`
- Source generator documentation in `docs/SourceGenerators/`
- Value converters documentation in `docs/ValueConverters/`
- XAML styling engine documentation in `docs/XamlStyler/`
- `docs/MigratingFromCommunityToolkitMvvm.md`: CommunityToolkit.Mvvm 8.4.2 mapped to the toolkit; its code blocks were compiled against both packages, so check a change to a name it maps (a command naming rule, an attribute option) against it

Refer to these when implementing new features or fixing bugs.
