# Atc.XamlToolkit

This is a base library for building WPF, WinUI, or Avalonia applications with the MVVM design pattern.

## 📑 Table of Contents

- [Atc.XamlToolkit](#atcxamltoolkit)
  - [📑 Table of Contents](#-table-of-contents)
  - [🎁 Key Features](#-key-features)
    - [🏗️ MVVM Foundation](#️-mvvm-foundation)
    - [⚡ Commands](#-commands)
    - [🔔 Messaging System](#-messaging-system)
    - [🎭 Behaviors](#-behaviors)
      - [EventToCommandBehavior](#eventtocommandbehavior)
      - [AnimationBehavior](#animationbehavior)
      - [FocusBehavior](#focusbehavior)
      - [KeyboardNavigationBehavior](#keyboardnavigationbehavior)
    - [🎨 Value Converters](#-value-converters)
      - [Bool Converters](#bool-converters)
      - [String Converters](#string-converters)
      - [Null Converters](#null-converters)
    - [🧵 UI Dispatcher](#-ui-dispatcher)
    - [⚙️ Source Generators](#️-source-generators)
    - [🚀 Performance Optimizations](#-performance-optimizations)
    - [🖌️ XAML Styling Engine](#️-xaml-styling-engine)
    - [🔧 Utilities](#-utilities)
  - [🚀 Quick Start](#-quick-start)
    - [Installation](#installation)
    - [Basic Usage](#basic-usage)
  - [Requirements](#requirements)
  - [NuGet Packages Provided in this Repository](#nuget-packages-provided-in-this-repository)
  - [📚 Documentation](#-documentation)
    - [Get Started](#get-started)
    - [Core Concepts](#core-concepts)
    - [XAML Styling](#xaml-styling)
    - [Advanced Topics](#advanced-topics)
    - [Platform-Specific (Framework Elements)](#platform-specific-framework-elements)
    - [Source Generator Examples](#source-generator-examples)
    - [IDE snippets](#ide-snippets)
  - [🎯 Complete Feature List](#-complete-feature-list)
    - [Core MVVM Components](#core-mvvm-components)
    - [Commands](#commands)
    - [Messaging System](#messaging-system)
    - [Source Generators](#source-generators)
    - [Value Converters](#value-converters)
    - [Performance Optimizations](#performance-optimizations)
    - [Utilities](#utilities)
    - [XAML Styling Engine](#xaml-styling-engine)
  - [🌟 Why Choose Atc.XamlToolkit?](#-why-choose-atcxamltoolkit)
  - [How to contribute](#how-to-contribute)

## 🎁 Key Features

### 🏗️ MVVM Foundation

- **ViewModelBase** - Base class with INotifyPropertyChanged + Data-Annotations validation
- **[ObservableValidator](docs/Mvvm/Readme.md#-form-validation-with-data-annotations)** - `INotifyDataErrorInfo` with Data-Annotations validation; `ViewModelBase` derives from it
- **[MainWindowViewModelBase](docs/Mvvm/Readme.md#-mainwindowviewmodelbase)** - Main-window lifecycle (Loaded / Closing / KeyDown / KeyUp), F11 fullscreen toggle, `ApplicationExitCommand`
- **[ViewModelDialogBase](docs/Mvvm/Readme.md#-closing-a-dialog-from-its-view-model)** - Dialog-specific ViewModels that close their own window (`RequestClose`, `WindowCloser`)
- **[Interaction<TInput, TOutput>](docs/Mvvm/Readme.md#-asking-the-view-interactiontinput-toutput)** - A question a view model asks its view and awaits the answer to (confirm, pick a file, show a dialog); a unit test answers it with a handler of its own
- **ObservableObject** - Lightweight observable pattern
- **[`[INotifyPropertyChanged]`](docs/Mvvm/Readme.md#-inpc-on-plain-classes-with-inotifypropertychanged)** - Change notification on a class that cannot derive from `ObservableObject`
- **[CultureChange](docs/Mvvm/Readme.md#-texts-that-follow-a-language-switch)** - Texts that follow a language or format switch: `[NotifyOnCultureChange]` and one call to `CultureChange.NotifyChanged()`
- **[Weak event listeners](docs/Mvvm/Readme.md#-weak-event-listening)** - `WeakPropertyChangedListener`, `WeakCollectionChangedListener` and `WeakEventListener<TSubscriber, TEventArgs>`
- **[Property metadata](docs/Metadata/Readme.md)** - Display name, group, range and editor hints for properties, read with `PropertyMetadataDescriptor`
- **[BindingErrorTraceListener](docs/Diagnostics/BindingErrorTraceListener.md)** - Raises an event for every binding error, so you can log it or show it

### ⚡ Commands

- **RelayCommand** / **`RelayCommand<T>`** - Synchronous commands with `CanExecute` support
- **RelayCommandAsync** / **`RelayCommandAsync<T>`** - Async/await commands for responsive UIs with [cancellation token support](docs/Command/AsyncCommandCancellation.md)
  - **IDisposable support** - Async command interfaces inherit from `IDisposable` for proper resource cleanup
  - **Auto-generated DisposeCommands()** - Source generator creates helper method for disposing all cancellable commands
- **CanExecute refresh** - `RaiseCanExecuteChanged()`, or generated from `DependentCommandNames` and `[NotifyCanExecuteChangedFor]`; on WPF, `CanExecute` is also read again after user input ([when `CanExecute` is re-read](docs/Command/Readme.md#when-canexecute-is-re-read))
- **Error handling support** - The async commands take an `IErrorHandler` for exceptions from a command run by the UI ([error handling](docs/Command/ErrorHandling.md))

### 🔔 Messaging System

Decouple your ViewModels with a powerful messaging infrastructure:

- **Messenger** - Central message bus for app-wide communication
- **GenericMessage&lt;T&gt;** - Send typed messages between components
- **NotificationMessage** - Simple notifications with optional callbacks
- **PropertyChangedMessage&lt;T&gt;** - Broadcast property changes across ViewModels
- **RequestMessage&lt;T&gt;** / **AsyncRequestMessage&lt;T&gt;** - Ask a question and get a typed answer with `Request`
- **IRecipient&lt;T&gt;** - Register a class that handles a message type, with the `MessengerExtensions` methods
- **IMessenger** - Inject a messenger into a view model, or replace `Messenger.Default` in tests

Perfect for scenarios like:

- Cross-ViewModel communication without direct references
- Event aggregation patterns
- Plugin architectures
- Loosely-coupled component communication

```csharp
// Send a message
Messenger.Default.Send(new GenericMessage<User>(currentUser));

// Receive a message
Messenger.Default.Register<GenericMessage<User>>(this, msg =>
{
    var user = msg.Content;
    // Handle the user...
});
```

Learn more: [Messaging System Documentation](docs/Messaging/Readme.md)

### 🎭 Behaviors

Attach declarative behaviors to UI elements without code-behind. All behaviors work seamlessly across WPF, WinUI, and Avalonia platforms.

#### EventToCommandBehavior

Execute commands in response to any UI event, eliminating the need for code-behind event handlers.

- Works with any routed or standard .NET event, whatever its handler type
- Optional `CommandParameter` for passing custom data
- `PassEventArgsToCommand` to access event details, or `EventArgsConverter` to turn them into a value of the view model's own
- `HandledEventsToo` for an event a control marks handled itself, and `MarkAsHandled` to stop the event once the command ran
- Perfect for maintaining clean MVVM architecture

```xml
<!-- WPF Example -->
<Button Content="Save">
    <i:Interaction.Behaviors>
        <behaviors:EventToCommandBehavior 
            EventName="Click"
            Command="{Binding SaveCommand}" />
    </i:Interaction.Behaviors>
</Button>
```

[Learn more about EventToCommandBehavior](docs/Behaviors/EventToCommandBehavior.md)

#### AnimationBehavior

Provides simple, declarative animations for UI elements without writing animation code.

- **8 animation types**: FadeIn, FadeOut, SlideInFromLeft/Right/Top/Bottom, ScaleIn, ScaleOut
- Trigger-based or auto-start animations
- Customizable duration
- GPU-accelerated for smooth performance

```xml
<Border Background="LightBlue" Padding="20">
    <i:Interaction.Behaviors>
        <behaviors:AnimationBehavior 
            AnimationType="FadeIn"
            Duration="1000"
            AutoStart="True" />
    </i:Interaction.Behaviors>
    <TextBlock Text="I fade in automatically!" />
</Border>
```

[Learn more about AnimationBehavior](docs/Behaviors/AnimationBehavior.md)

#### FocusBehavior

Manages focus for UI elements declaratively through XAML properties.

- **HasInitialFocus** - Set focus when element loads
- **IsFocused** - Two-way bindable focus state
- **SelectAllOnFocus** - Automatically select text in TextBox
- **FocusTrigger** - Trigger focus from ViewModel

```xml
<TextBox Width="300">
    <i:Interaction.Behaviors>
        <behaviors:FocusBehavior 
            IsFocused="{Binding IsFieldFocused, Mode=TwoWay}"
            SelectAllOnFocus="True" />
    </i:Interaction.Behaviors>
</TextBox>
```

[Learn more about FocusBehavior](docs/Behaviors/FocusBehavior.md)

#### KeyboardNavigationBehavior

Enables custom keyboard navigation with arrow keys, Enter, Escape, and Tab through declarative command bindings.

- Arrow key navigation (Up, Down, Left, Right)
- Action keys (Enter, Escape, Tab)
- Enable/disable toggle
- Perfect for grids, lists, and custom controls

```xml
<Border Focusable="True">
    <i:Interaction.Behaviors>
        <behaviors:KeyboardNavigationBehavior
            UpCommand="{Binding NavigateUpCommand}"
            DownCommand="{Binding NavigateDownCommand}"
            LeftCommand="{Binding NavigateLeftCommand}"
            RightCommand="{Binding NavigateRightCommand}"
            EnterCommand="{Binding SelectCommand}" />
    </i:Interaction.Behaviors>
</Border>
```

[Learn more about KeyboardNavigationBehavior](docs/Behaviors/KeyboardNavigationBehavior.md)

**Complete Behaviors Documentation:** [Behaviors Overview](docs/Behaviors/Readme.md)

### 🎨 Value Converters

Extensive collection of ready-to-use XAML converters for WPF, WinUI, and Avalonia:

#### Bool Converters

- `BoolToInverseBoolValueConverter`
- `BoolToVisibilityCollapsedValueConverter`
- `BoolToVisibilityVisibleValueConverter`
- `BoolToWidthValueConverter`
- `MultiBoolToBoolValueConverter` (AND/OR logic; WinUI has no `MultiBinding`, so on WinUI it is for code only)
- `MultiBoolToVisibilityVisibleValueConverter` (on WinUI, for code only)

#### String Converters

- `StringNullOrEmptyToBoolValueConverter`
- `StringNullOrEmptyToInverseBoolValueConverter`
- `StringNullOrEmptyToVisibilityVisibleValueConverter`
- `StringNullOrEmptyToVisibilityCollapsedValueConverter`
- `NullableIntToStringValueConverter`
- `ToLowerValueConverter` / `ToUpperValueConverter`

#### Null Converters

- `NullToVisibilityCollapsedValueConverter`
- `NullToVisibilityVisibleValueConverter`

See detailed [Value Converters documentation](docs/ValueConverters/Readme.md)

### 🧵 UI Dispatcher

- **IUiDispatcher** - Run work on the UI thread from a view model without referring to a platform's dispatcher: `Invoke`, `InvokeAsync`, `Post`, `CheckAccess`
- **WpfUiDispatcher** / **WinUiDispatcher** / **AvaloniaUiDispatcher** - One per platform; without a UI (unit tests, shutdown) the work runs on the calling thread
- **InlineUiDispatcher** - Runs everything on the calling thread, for unit tests
- **Generated `AutoSetIsBusy` code** sets `IsBusy` through the view model's `IUiDispatcher` when it has one
- **[Dispatcher extensions](docs/Threading/Readme.md#-dispatcher-extensions)** - `InvokeIfRequired`, `InvokeAsyncIfRequired` and `BeginInvokeIfRequired` on each platform's own dispatcher

See the [UI Dispatcher documentation](docs/Threading/Readme.md)

### ⚙️ Source Generators

Eliminate boilerplate with powerful code generation:

- **[ObservableProperty]** - Auto-generate properties with change notification, from a private field or as the implementation of a C# 14 partial property
  - **[NotifyPropertyChangedFor]** - Also raise `PropertyChanged` for other properties
  - **[NotifyCanExecuteChangedFor]** - Call `RaiseCanExecuteChanged()` on commands when the property changes
  - **[NotifyDataErrorInfo]** - Validate the property in its setter; on a class, every property with a validation attribute
- **[NotifyOnCultureChange]** - Raise a property when the language or the formats change
- **[ComputedProperty]** - Auto-detect dependencies for computed properties and generate automatic notifications
- **[RelayCommand]** - Auto-generate command properties from methods
- **[INotifyPropertyChanged]** - Add change notification to a class that cannot derive from `ObservableObject`
  - `SupportsCancellation = true` generates cancel methods and `DisposeCommands()` helper for proper resource cleanup
- **[ObservableDtoViewModel]** - Auto-generate ViewModel wrappers for DTOs/POCOs with:
  - `IsDirty` tracking for change detection
  - `InnerModel` access to underlying DTO
  - Support for readonly properties
  - Method proxy generation
  - Selective generation with `IgnorePropertyNames` and `IgnoreMethodNames`
  - Automatic validation attribute copying with `EnableValidationOnPropertyChanged` and `EnableValidationOnInit`
  - Support for `[ComputedProperty]` with automatic dependency tracking
- **[DependencyProperty]** (WPF & WinUI 3) - Auto-generate dependency properties, from a private field, an attribute on the class, or as the implementation of a partial property
- **[StyledProperty]** (Avalonia) - Auto-generate styled properties, in the same three forms
- **[DirectProperty]** (Avalonia) - Auto-generate direct properties, which keep their value in a field of the control, from a private field or as the implementation of a partial property, read-only if wanted
- **[AttachedProperty]** (WPF, WinUI 3 & Avalonia) - Auto-generate attached properties
- **[RoutedEvent]** (WPF only) - Auto-generate routed events
- **[DefaultStyleKey]** (WPF & Avalonia) - Auto-generate the default style key override of a custom control
- **[TemplatePartField]** (WPF, WinUI 3 & Avalonia) - Declare a template part once, on its field, and auto-generate the lookup
- **[DependencyPropertyTemplate]** / **[UseDependencyPropertyTemplate]** (WPF, WinUI 3 & Avalonia) - Declare a set of properties and routed events once and generate it in several controls

> **Note:** Any `partial` class that uses `[DependencyProperty]`, `[AttachedProperty]`, `[StyledProperty]`, `[DirectProperty]`, `[RoutedEvent]`, `[DefaultStyleKey]`, `[TemplatePartField]` or `[UseDependencyPropertyTemplate]` is picked up, whatever it is called and whatever it derives from. A class that is not `partial` is reported as `AtcXamlToolkit0002`. For `[RelayCommand]` in a control, behavior or helper, the class must inherit from `UserControl`/`DependencyObject`/`FrameworkElement` or have a name ending with **"Attach"**, **"Behavior"**, or **"Helper"** (e.g., `DragBehavior`, `CheckBoxHelper`); otherwise the command is treated as a view model command.

Learn more about each generator:

- [SourceGenerators for AttachedProperties](docs/SourceGenerators/AttachedProperty.md)
- [SourceGenerators for the default style key](docs/SourceGenerators/DefaultStyleKey.md)
- [SourceGenerators for template parts](docs/SourceGenerators/TemplatePartField.md)
- [SourceGenerators for property templates](docs/SourceGenerators/PropertyTemplate.md)
- [SourceGenerators for DependencyProperties](docs/SourceGenerators/DependencyProperty.md)
- [SourceGenerators for direct properties (Avalonia)](docs/SourceGenerators/DirectProperty.md)
- [SourceGenerators for RoutedEvents](docs/SourceGenerators/RoutedEvents.md)
- [SourceGenerators for ViewModel](docs/SourceGenerators/ViewModel.md)

### 🚀 Performance Optimizations

- **BooleanBoxes** - Cached boolean boxing for reduced memory allocations
- **WeakAction/WeakFunc** - Memory-leak prevention for event handlers and callbacks
- **PropertyDefaultValueConstants** - Shared default values for common property types

### 🖌️ XAML Styling Engine

- **XamlFileFormatter** - Formats files for command-line tools, editors and agents: settings from `Settings.XamlStyler` and `.editorconfig`, a result per file instead of exceptions, a content guard, and writes through a temporary file. A file keeps its line endings and byte order mark
- **XamlStylerService** - Formats XAML text with the options given
  - 🔀 Attribute reordering with configurable rules
  - 📐 Indentation and element formatting
  - 🧩 Markup extension parsing (hand-written parser — zero external dependencies, no Irony)
- **Compliant** with [Xavalon/XamlStyler](https://github.com/Xavalon/XamlStyler) — drop-in compatible with existing `Settings.XamlStyler` configuration files
- **Multi-target** — `netstandard2.0` + `net10.0` for broad compatibility

See the [XAML Styling Engine documentation](docs/XamlStyler/Readme.md)

### 🔧 Utilities

- **DesignModeHelper** - Detect design-time vs runtime for better designer experience
- **Base Converter Classes** - `ValueConverterBase<TInput, TOutput>` and `MultiValueConverterBase<TInput, TOutput>` for creating custom converters
- **Error Handling** - `IErrorHandler` interface for centralized error handling in the async commands

## 🚀 Quick Start

### Installation

Install via NuGet Package Manager or .NET CLI:

**For WPF:**

```powershell
dotnet add package Atc.XamlToolkit.Wpf
```

**For WinUI:**

```powershell
dotnet add package Atc.XamlToolkit.WinUI
```

**For Avalonia:**

```powershell
dotnet add package Atc.XamlToolkit.Avalonia
```

**For XAML Styling (standalone formatter):**

```powershell
dotnet add package Atc.XamlToolkit.XamlStyler
```

### Basic Usage

```csharp
// Create a ViewModel with source-generated properties and commands
public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    private string userName = string.Empty;

    // Or a C# 14 partial property: the generator writes its implementation
    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    [RelayCommand]
    private async Task LoadDataAsync()
    {
        IsLoading = true;
        // Load data...
        IsLoading = false;
    }
}
```

📖 **[Read the full Getting Started Guide](docs/GettingStarted.md)** for a complete walkthrough.

## Requirements

- [.NET >= 10.0.400 - SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0), or Visual Studio 2026 18.9 or later: the source generators need its C# compiler. With an older one the build reports warnings AtcXamlToolkitCfg0001 and CS9057 and generates nothing, see [Requirements](docs/GettingStarted.md#requirements)
- [.NET 10 - Runtime for Avalonia](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
- [.NET 10 - Desktop Runtime for WPF](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
- [.NET 10 - Desktop Runtime for WinUI 3](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)

## NuGet Packages Provided in this Repository

| Nuget package                                                                                                                                                                                                  | Description                                                     | Dependencies                                                       |
|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|-----------------------------------------------------------------|--------------------------------------------------------------------|
| [![NuGet Version](https://img.shields.io/nuget/v/Atc.XamlToolkit.svg?label=Atc.XamlToolkit&logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/Atc.XamlToolkit)                                    | Base package with ViewModelBase, ObservableObject and the source generators | Atc                                                                |
| [![NuGet Version](https://img.shields.io/nuget/v/Atc.XamlToolkit.Wpf.svg?label=Atc.XamlToolkit.Wpf&logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/Atc.XamlToolkit.Wpf)                        | RelayCommand, MainWindowViewModelBase for WPF                   | Atc.XamlToolkit, Microsoft.Xaml.Behaviors.Wpf                      |
| [![NuGet Version](https://img.shields.io/nuget/v/Atc.XamlToolkit.WinUI.svg?label=Atc.XamlToolkit.WinUI&logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/Atc.XamlToolkit.WinUI)                  | RelayCommand, MainWindowViewModelBase for WinUI                 | Atc.XamlToolkit, Microsoft.WindowsAppSDK, Microsoft.Windows.SDK.BuildTools, Microsoft.Xaml.Behaviors.WinUI.Managed |
| [![NuGet Version](https://img.shields.io/nuget/v/Atc.XamlToolkit.Avalonia.svg?label=Atc.XamlToolkit.Avalonia&logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/Atc.XamlToolkit.Avalonia)         | RelayCommand, MainWindowViewModelBase for Avalonia              | Atc.XamlToolkit, Avalonia, Xaml.Behaviors.Interactivity            |
| [![NuGet Version](https://img.shields.io/nuget/v/Atc.XamlToolkit.XamlStyler.svg?label=Atc.XamlToolkit.XamlStyler&logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/Atc.XamlToolkit.XamlStyler) | XAML styling and formatting engine                              | None on net10.0; System.Text.Json and Microsoft.Bcl.Memory on netstandard2.0 |

The source generators are not a package of their own: `Atc.XamlToolkit` carries them as an analyzer, so every platform package brings them along. The same assembly holds an analyzer that warns when code writes the field of an `[ObservableProperty]` instead of setting its property (`AtcXamlToolkit0033`), with a code fix in the IDE that sets the property, a refactoring that turns an `[ObservableProperty]` field into a C# 14 partial property, and a suppressor for the compiler's "never used" warnings on the fields that only mark a dependency, styled or attached property or a routed event, so a project needs no `NoWarn` for them.

## 📚 Documentation

### Get Started

- **[Getting Started Guide](docs/GettingStarted.md)** - Complete walkthrough for beginners
- **[Migrating from CommunityToolkit.Mvvm](docs/MigratingFromCommunityToolkitMvvm.md)** - The types and attributes mapped, what has no equivalent, and using both in one project
- **[Upgrading to version 5](docs/UpgradingToV5.md)** - Breaking changes and behaviour changes since version 4
- **[Upgrading to version 4](docs/UpgradingToV4.md)** - Breaking changes and behaviour changes since version 3

### Core Concepts

- [MVVM Framework](docs/Mvvm/Readme.md) - ViewModels, `MainWindowViewModelBase` lifecycle, and validation
- [Commands](docs/Command/Readme.md) - `RelayCommand`, `RelayCommandAsync`, error handling
- [Async Command Cancellation](docs/Command/AsyncCommandCancellation.md) - CancellationToken support, `AutoSetIsBusy`, `IsExecuting`
- [Messaging System](docs/Messaging/Readme.md) - Decoupled communication between components, `IRecipient<T>`, injecting an `IMessenger`
- [Behaviors](docs/Behaviors/Readme.md) - EventToCommandBehavior and declarative behaviors
- [UI Dispatcher](docs/Threading/Readme.md) - `IUiDispatcher`: update bound state on the UI thread from view models, testable with `InlineUiDispatcher`; [dispatcher extensions](docs/Threading/Readme.md#-dispatcher-extensions)
- [Source Generators](docs/SourceGenerators/Readme.md) - Decision tree, platform matrix, generator deep-dives

### XAML Styling

- [XAML Styling Engine](docs/XamlStyler/Readme.md) - Format XAML from code or a tool, with the settings from `Settings.XamlStyler` and `.editorconfig`
- [XAML Styling options](docs/XamlStyler/Readme.md#options) - Every option with its `Settings.XamlStyler` key, default and allowed values

### Advanced Topics

- [Value Converters](docs/ValueConverters/Readme.md) - Complete converter reference
- [Performance Optimizations](docs/Performance/Readme.md) - BooleanBoxes, WeakAction, and more
- [Utilities and Helpers](docs/Utilities/Readme.md) - DesignModeHelper, base classes, and utilities
- [Property Metadata](docs/Metadata/Readme.md) - Attributes and `PropertyMetadataDescriptor` for a property grid or settings page
- [BindingErrorTraceListener](docs/Diagnostics/BindingErrorTraceListener.md) - Binding errors as an event, on WPF, WinUI and Avalonia

### Platform-Specific (Framework Elements)

- [Dependency Properties](docs/SourceGenerators/DependencyProperty.md) - Auto-generate dependency properties (WPF & WinUI)
- [Direct Properties](docs/SourceGenerators/DirectProperty.md) - Auto-generate direct properties, kept in a field of the control (Avalonia)
- [Attached Properties](docs/SourceGenerators/AttachedProperty.md) - Auto-generate attached properties (WPF, WinUI & Avalonia)
- [Routed Events](docs/SourceGenerators/RoutedEvents.md) - Auto-generate routed events (WPF only)

### Source Generator Examples

Example for ViewModel classes with source generation:

![MVVM Source Generation](docs/images/mvvm-source-generated.png)

For more details, see the [MVVM](docs/Mvvm/Readme.md) section.

### IDE snippets

Drop the snippets in [`snippets/`](snippets/README.md) into VS Code or Visual Studio so the boilerplate types itself — `obsprop` → `[ObservableProperty]` field, `obspartial` → `[ObservableProperty]` partial property, `relaycmd` → sync `[RelayCommand]`, `relaycmdcancel` → cancellable async command, `depprop` / `attprop` / `styledprop` for framework-element properties (`deppartial` / `styledpartial` for partial properties), plus a handful of others.

## 🎯 Complete Feature List

### Core MVVM Components

| Component | Description | Package |
|-----------|-------------|---------|
| `ViewModelBase` | Base ViewModel with INotifyPropertyChanged | Atc.XamlToolkit |
| `ObservableValidator` | `INotifyDataErrorInfo` with Data-Annotations validation | Atc.XamlToolkit |
| `MainWindowViewModelBase` | Main window lifecycle management | Atc.XamlToolkit.Wpf/WinUI/Avalonia |
| `ViewModelDialogBase` | Dialog-specific ViewModels | Atc.XamlToolkit |
| `WindowCloser` | Closes a window when its `ViewModelDialogBase` asks for it | Atc.XamlToolkit.Wpf/WinUI/Avalonia |
| `Interaction<TInput, TOutput>` | A question a view model asks its view and awaits the answer to | Atc.XamlToolkit |
| `ObservableObject` | Lightweight observable pattern | Atc.XamlToolkit |
| `WeakPropertyChangedListener`, `WeakCollectionChangedListener`, `WeakEventListener<TSubscriber, TEventArgs>` | Listen to events without keeping the listener alive | Atc.XamlToolkit |
| `PropertyMetadataDescriptor` | Reads the property metadata attributes | Atc.XamlToolkit |
| `BindingErrorTraceListener` | Binding errors as an event | Atc.XamlToolkit.Wpf/WinUI/Avalonia |

### Commands

| Command | Description | Async Support |
|---------|-------------|---------------|
| `RelayCommand` | Synchronous command | No |
| `RelayCommand<T>` | Synchronous command with parameter | No |
| `RelayCommandAsync` | Asynchronous command | Yes |
| `RelayCommandAsync<T>` | Asynchronous command with parameter | Yes |

All commands support:

- ✅ `CanExecute`, read again after `RaiseCanExecuteChanged()` ([when `CanExecute` is re-read](docs/Command/Readme.md#when-canexecute-is-re-read))
- ✅ Error handling via `IErrorHandler` for the async commands
- ✅ Auto-generation via `[RelayCommand]` attribute
- ✅ [Cancellation token support](docs/Command/AsyncCommandCancellation.md) for async commands

### Messaging System

| Type | Purpose |
|------|---------|
| `Messenger` | Central message bus |
| `IMessenger` | The messenger's interface, for injection and tests |
| `IRecipient<T>` | A class that handles one message type; registered with `MessengerExtensions` |
| `GenericMessage<T>` | Typed message passing |
| `NotificationMessage` | String-based notifications |
| `NotificationMessageAction` | Messages with callbacks |
| `NotificationMessageAction<T>` | Messages with parameterized callbacks |
| `PropertyChangedMessage<T>` | Property change broadcasts |
| `NotificationMessageWithCallback` | Generic callback support |
| `RequestMessage<T>`, `AsyncRequestMessage<T>` | A question with a typed answer, sent with `Request` |

### Source Generators

| Generator | Platform | Description |
|-----------|----------|-------------|
| `[ObservableProperty]` | WPF, WinUI, Avalonia | Auto-generate observable properties from private fields, or implement partial properties (C# 14) |
| `[NotifyPropertyChangedFor]` | WPF, WinUI, Avalonia | Raise `PropertyChanged` for other properties when an `[ObservableProperty]` changes |
| `[NotifyCanExecuteChangedFor]` | WPF, WinUI, Avalonia | Call `RaiseCanExecuteChanged()` on commands when an `[ObservableProperty]` changes |
| `[NotifyDataErrorInfo]` | WPF, WinUI, Avalonia | Validate an `[ObservableProperty]` in its setter; on a class, every one with a validation attribute |
| `[NotifyOnCultureChange]` | WPF, WinUI, Avalonia | Raise a property when `CultureChange.NotifyChanged()` is called after a language or format switch |
| `[INotifyPropertyChanged]` | WPF, WinUI, Avalonia | Add `PropertyChanged` and its helpers to a class that does not derive from `ObservableObject` |
| `[ComputedProperty]` | WPF, WinUI, Avalonia | Auto-detect dependencies for computed properties and generate automatic property change notifications |
| `[RelayCommand]` | WPF, WinUI, Avalonia | Auto-generate command properties |
| `[DependencyProperty]` | WPF, WinUI | Auto-generate dependency properties, also as the implementation of a partial property |
| `[StyledProperty]` | Avalonia | Auto-generate styled properties (Avalonia's equivalent to DependencyProperty), also as the implementation of a partial property |
| `[DirectProperty]` | Avalonia | Auto-generate direct properties, whose value is kept in a field of the control and set with `SetAndRaise`, also as the implementation of a partial property |
| `[AttachedProperty]` | WPF, WinUI, Avalonia | Auto-generate attached properties |
| `[RoutedEvent]` | WPF only | Auto-generate routed events (WPF's EventManager pattern not available in WinUI/Avalonia) |
| `[DefaultStyleKey]` | WPF, Avalonia | Auto-generate the default style key override of a custom control |
| `[TemplatePartField]` | WPF, WinUI, Avalonia | Declare a template part on its field; auto-generate the class's `[TemplatePart]` attribute and the lookup |
| `[DependencyPropertyTemplate]` | WPF, WinUI, Avalonia | Mark a class whose attributed fields are a reusable set of properties and routed events |
| `[UseDependencyPropertyTemplate]` | WPF, WinUI, Avalonia | Generate the members of a property template in a control |
| `[ObservableDtoViewModel]` | WPF, WinUI, Avalonia | Auto-generate DTO wrapper with readonly properties, method proxies, `IgnorePropertyNames/IgnoreMethodNames`, `IsDirty`, `InnerModel`, automatic validation attribute copying, and `[ComputedProperty]` support |

> **Note on Routed Events:** Routed events are a WPF-exclusive feature that uses `EventManager.RegisterRoutedEvent()` and supports event bubbling/tunneling through the visual tree. WinUI 3 and Avalonia use different event systems and do not support custom routed events. See the [RoutedEvents documentation](docs/SourceGenerators/RoutedEvents.md) for detailed platform comparison.

### Value Converters

**Bool Converters** (WPF, WinUI & Avalonia):

- `BoolToInverseBoolValueConverter`
- `BoolToVisibilityCollapsedValueConverter`
- `BoolToVisibilityVisibleValueConverter`
- `BoolToWidthValueConverter`
- `MultiBoolToBoolValueConverter`
- `MultiBoolToVisibilityVisibleValueConverter`

**String Converters** (WPF, WinUI & Avalonia):

- `StringNullOrEmptyToBoolValueConverter`
- `StringNullOrEmptyToInverseBoolValueConverter`
- `StringNullOrEmptyToVisibilityVisibleValueConverter`
- `StringNullOrEmptyToVisibilityCollapsedValueConverter`
- `ToLowerValueConverter`
- `ToUpperValueConverter`

**Null Converters** (WPF, WinUI & Avalonia):

- `NullToVisibilityCollapsedValueConverter`
- `NullToVisibilityVisibleValueConverter`

**Number Converters** (WPF, WinUI & Avalonia):

- `NullableIntToStringValueConverter`

On WinUI, `MultiBoolToBoolValueConverter` and `MultiBoolToVisibilityVisibleValueConverter` can only be used from code, because WinUI has no `MultiBinding`.

### Performance Optimizations

| Optimization | Benefit |
|--------------|---------|
| `BooleanBoxes` | Zero-allocation boolean boxing |
| `WeakAction` | Memory leak prevention |
| `WeakFunc<T>` | Memory leak prevention with return values |
| `PropertyDefaultValueConstants` | Shared default values |

### Utilities

| Utility | Purpose |
|---------|---------|
| `DesignModeHelper` | Detect design-time vs runtime |
| `ValueConverterBase<TInput, TOutput>` | Base class for custom converters |
| `MultiValueConverterBase<TInput, TOutput>` | Base class for multi-value converters |
| `IErrorHandler` | Centralized error handling for the async commands |

### XAML Styling Engine

| Component | Description |
|-----------|-------------|
| `XamlFileFormatter` | Format a file or text with the settings that apply to it; returns `XamlFormatResult` (unchanged, changed or error with line and column) |
| `XamlStylerSettingsResolver` | Settings for a file: nearest `Settings.XamlStyler` (up to the solution or repository folder), then `.editorconfig`, then defaults; tells where each value came from |
| `XamlStylerService` | Format XAML text with the options given |
| `XamlStylerOptions` | The formatting rules; `Parse` reads the text of a `Settings.XamlStyler` |
| `EditorConfigResolver` | `.editorconfig` properties for a file |
| `XamlContentGuard` | Detects a formatting result that lost or changed an element, attribute, text or comment, or a space shown between inline elements |
| `XamlStylerConfigFile` | Writes a `Settings.XamlStyler` with the upstream key names |

```csharp
using Atc.XamlToolkit.XamlStyler.Processing;

var formatter = new XamlFileFormatter(new XamlStylerSettingsResolver());

// Writes the file when it changes (write: false only reports). It keeps its line endings and byte order mark
// unless .editorconfig says otherwise.
var result = formatter.FormatFile("Views/MainWindow.xaml", write: true);

if (result.Status == XamlFormatStatus.Error)
{
    Console.WriteLine($"({result.ErrorLine},{result.ErrorColumn}) {result.ErrorMessage}");
}
```

The [atc-auto-formatter](https://github.com/atc-net/atc-auto-formatter) CLI is built on it: `format`, `check`, `--json` and `--stdin`.

The engine is compatible with existing `Settings.XamlStyler` configuration files from [Xavalon/XamlStyler](https://github.com/Xavalon/XamlStyler). Place a `Settings.XamlStyler` file in your project or solution root to customize formatting rules.

## 🌟 Why Choose Atc.XamlToolkit?

- ✅ **Modern** - Built for .NET 10 with latest C# features
- ✅ **Cross-platform** - Supports WPF, WinUI 3, and Avalonia
- ✅ **High Performance** - Optimized for minimal allocations
- ✅ **Source Generators** - Eliminate boilerplate code
- ✅ **Well Documented** - Comprehensive documentation and examples
- ✅ **Battle Tested** - Used in production applications
- ✅ **Open Source** - MIT licensed and community-driven

## How to contribute

[Contribution Guidelines](https://atc-net.github.io/introduction/about-atc#how-to-contribute)

[Coding Guidelines](https://atc-net.github.io/introduction/about-atc#coding-guidelines)
