# Migrating from CommunityToolkit.Mvvm

This page is for a project that uses CommunityToolkit.Mvvm (the MVVM Toolkit) and moves to Atc.XamlToolkit, all at once or one class at a time. It maps the types, attributes and members of CommunityToolkit.Mvvm **8.4.2** to the toolkit, lists what has no equivalent, and lists the changes that still compile after the move but behave differently: those are the ones to look for.

The two libraries share many type names in different namespaces: `ObservableObject`, `ObservableValidator`, `ObservablePropertyAttribute`, `RelayCommandAttribute`, `INotifyPropertyChangedAttribute`, the `Notify...For` attributes, `IRelayCommand`, `IRelayCommand<T>`, `RelayCommand`, `RelayCommand<T>`, `IMessenger`, `IRecipient<T>` and `PropertyChangedMessage<T>`.

The toolkit is two packages: `Atc.XamlToolkit`, and the one for the UI framework, `Atc.XamlToolkit.Wpf`, `Atc.XamlToolkit.WinUI` or `Atc.XamlToolkit.Avalonia`, which has the commands, behaviors and value converters. A library of view models without a UI framework references `Atc.XamlToolkit` alone (see [View models in a library without a platform package](Command/Readme.md#view-models-in-a-library-without-a-platform-package)).

## Changes that still compile

These compile once the namespaces and base classes are changed, at most with a warning, and then fail at run time or do something else.

| CommunityToolkit.Mvvm | Atc.XamlToolkit | What to change |
|---|---|---|
| `[RelayCommand] Task LoadAsync()` gives `LoadCommand`: `Async` is removed | `LoadAsyncCommand`: `Async` is kept | Write `[RelayCommand("Load")]`, or rename the method. Otherwise `{Binding LoadCommand}` finds nothing: the button does nothing, and the only sign is a binding error in the debug output |
| `[RelayCommand] void OnSave()` gives `SaveCommand`: `On` is removed | `OnSaveCommand`: `On` is kept | `[RelayCommand("Save")]`, or rename the method |
| `IAsyncRelayCommand.IsRunning` | `IRelayCommandAsync.IsExecuting` | Change the bindings: `{Binding SaveCommand.IsRunning}` is a binding error, not a compile error |
| `ObservableRecipient.Broadcast(oldValue, newValue, propertyName)` | `ViewModelBase.Broadcast(propertyName, oldValue, newValue)` | Put the name first. On a `string` property the old order compiles and sends the wrong values |
| `[property: JsonIgnore]` on an `[ObservableProperty]` field | The attribute reaches the property, but the field gets warning CS0657, an error in a build that treats warnings as errors | Leave out `property:`. Every attribute on the field that is valid on a property is copied to the property |
| The toolkit's `[ObservableProperty]` in a class that still derives from CommunityToolkit's `ObservableObject` | No property is generated; warning `AtcXamlToolkit0014` | Change the base class with the attributes (see [Using both in one project](#using-both-in-one-project)) |
| A message sent through `WeakReferenceMessenger.Default` | Not received by the recipients of the toolkit's `Messenger.Default`, nor the other way | While both are in use, send through the messenger the recipients registered with |

On WinUI, `{x:Bind}` is compiled, so a command or property that is not found is a build error there; `{Binding}` reports it only in the debug output. The generated command names are described in [Generated command names](SourceGenerators/ViewModel.md#-generated-command-names).

## Before and after

A view model with an observable property, its hook, its dependants, a broadcast and an async command with cancellation:

```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

public sealed record CustomerSaved(string Name);

public partial class CustomerViewModel : ObservableRecipient
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Greeting))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyPropertyChangedRecipients]
    private string name = string.Empty;

    [ObservableProperty]
    private string status = string.Empty;

    public string Greeting => $"Hello {Name}";

    partial void OnNameChanged(string value) => Status = "Edited";

    [RelayCommand(CanExecute = nameof(CanSave), IncludeCancelCommand = true)]
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(100, cancellationToken);
        Messenger.Send(new CustomerSaved(Name));
    }

    private bool CanSave() => Name.Length > 0;
}
```

The same view model with the toolkit:

```csharp
using Atc.XamlToolkit.Mvvm;

public sealed record CustomerSaved(string Name);

public partial class CustomerViewModel : ViewModelBase
{
    [ObservableProperty(GeneratePartialHooks = true, BroadcastOnChange = true)]
    [NotifyPropertyChangedFor(nameof(Greeting))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string name = string.Empty;

    [ObservableProperty]
    private string status = string.Empty;

    public string Greeting => $"Hello {Name}";

    partial void OnNameChanged(string value) => Status = "Edited";

    [RelayCommand("Save", CanExecute = nameof(CanSave), SupportsCancellation = true)]
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(100, cancellationToken);
        MessengerInstance.Send(new CustomerSaved(Name));
    }

    private bool CanSave() => Name.Length > 0;
}
```

What changed: the base class, `GeneratePartialHooks = true` for the hook, `BroadcastOnChange = true` instead of `[NotifyPropertyChangedRecipients]`, `"Save"` to keep the command's name `SaveCommand`, `SupportsCancellation` instead of `IncludeCancelCommand` (the cancel command keeps its name, `SaveCancelCommand`, and `CancelSave()` is added), and `MessengerInstance` instead of `Messenger`.

## Namespaces

| CommunityToolkit.Mvvm | Atc.XamlToolkit |
|---|---|
| `CommunityToolkit.Mvvm.ComponentModel` | `Atc.XamlToolkit.Mvvm`: the base classes and the attributes, `[RelayCommand]` included |
| `CommunityToolkit.Mvvm.Input` | `Atc.XamlToolkit.Command` for the command types; `[RelayCommand]` is in `Atc.XamlToolkit.Mvvm` |
| `CommunityToolkit.Mvvm.Messaging`, `CommunityToolkit.Mvvm.Messaging.Messages` | `Atc.XamlToolkit.Messaging` |
| `CommunityToolkit.Mvvm.DependencyInjection` | No equivalent |
| `CommunityToolkit.Mvvm.Collections` | No equivalent |

## Base classes

| CommunityToolkit.Mvvm | Atc.XamlToolkit |
|---|---|
| `ObservableObject` | `ObservableObject` |
| `ObservableValidator` | `ObservableValidator` |
| `ObservableRecipient` | `ViewModelBase`, which is also an `ObservableValidator` and has `IsBusy`, `IsDirty`, `IsEnabled`, `IsVisible` and `IsSelected` (see [MVVM](Mvvm/Readme.md)) |
| `[ObservableObject]` on a class that has another base class | `[INotifyPropertyChanged]` |
| `[INotifyPropertyChanged]` | `[INotifyPropertyChanged]` |
| `[ObservableRecipient]` | No equivalent: derive from `ViewModelBase` |

### Members

| CommunityToolkit.Mvvm | Atc.XamlToolkit |
|---|---|
| `SetProperty(ref field, value)` | `Set(ref field, value)` |
| `SetProperty` with a comparer, a callback or a model | No equivalent: compare, assign and call `RaisePropertyChanged()` |
| `OnPropertyChanged(propertyName)` | `RaisePropertyChanged(propertyName)` (public) or `OnPropertyChanged(propertyName)` (protected) |
| Overriding `OnPropertyChanged(PropertyChangedEventArgs)` | No equivalent: it is not virtual. Subscribe to `PropertyChanged`, or use the hooks and callbacks of `[ObservableProperty]` |
| `PropertyChanging`, `OnPropertyChanging` (`INotifyPropertyChanging`) | No equivalent |
| `SetPropertyAndNotifyOnCompletion`, `TaskNotifier` | No equivalent |
| `ObservableRecipient(IMessenger)` | `ViewModelBase(IMessenger)` |
| `ObservableRecipient.Messenger` | `ViewModelBase.MessengerInstance` (protected). Without a messenger given, it is `Messenger.Default` |
| `IsActive`, `OnActivated()`, `OnDeactivated()` | No equivalent. Register in the constructor; `Cleanup()` unregisters the view model from its messenger |
| `Broadcast(oldValue, newValue, propertyName)` | `Broadcast(propertyName, oldValue, newValue)` |
| `ValidateProperty(value, propertyName)`, `ValidateAllProperties()`, `ClearErrors(propertyName)`, `ClearAllErrors()`, `GetErrors(propertyName)`, `HasErrors`, `ErrorsChanged` | The same |
| `SetProperty(ref field, value, validate: true)` | `Set(ref field, value)`, then `ValidateProperty(value)`; or `InitializeValidation()` in the constructor, which validates every property when it changes |
| `TrySetProperty` | No equivalent |

## Observable properties

These are the same in both: `[ObservableProperty]` on a field (`name`, `_name` or `m_name` gives `Name`) or on a partial property (`public partial string Name { get; set; }`, C# 14), and `[NotifyPropertyChangedFor]`, `[NotifyCanExecuteChangedFor]` and `[NotifyDataErrorInfo]` beside it. The toolkit also has `[ObservableProperty]` options for the same things (`DependentPropertyNames`, `DependentCommandNames`). To move a field to the partial-property form, the light bulb on the field offers **Convert to partial property**.

| CommunityToolkit.Mvvm | Atc.XamlToolkit |
|---|---|
| `partial void On{Name}Changing(value)` and `On{Name}Changed(value)`, always declared | `[ObservableProperty(GeneratePartialHooks = true)]` declares them. Without it, a hook you implement is error CS0759, so none is missed (see [Partial-method hooks](SourceGenerators/ViewModel.md#-partial-method-hooks)) |
| `On{Name}Changing(oldValue, newValue)` and `On{Name}Changed(oldValue, newValue)` | The same with `GeneratePartialHooks = true`, called in the same order, with the same signatures: the old value of a reference type is `T?` |
| `[NotifyDataErrorInfo]` on the class, also a base class | The same for the members with a validation attribute. A member without one is left out, where CommunityToolkit.Mvvm reports an error on it; on a class that is not an `ObservableValidator` the attribute is error `AtcXamlToolkit0009` (see [On the class](SourceGenerators/ViewModel.md#on-the-class)) |
| `[NotifyPropertyChangedRecipients]` | `[ObservableProperty(BroadcastOnChange = true)]`, in a class with `Broadcast`, such as a `ViewModelBase` |
| `[property: SomeAttribute]` on the field | `[SomeAttribute]` on the field: every attribute valid on a property is copied to it, not only the validation attributes |
| Using the field instead of the property: warning `MVVMTK0034`, also on a read | Warning `AtcXamlToolkit0033`, on a write only: reading the field gives what the property returns. Its code fix sets the property |

## Commands

| CommunityToolkit.Mvvm | Atc.XamlToolkit |
|---|---|
| `[RelayCommand]` | `[RelayCommand]`, or `[RelayCommand("Name")]` for another name. A method can have more than one, with different `ParameterValue` |
| `CanExecute = nameof(CanSave)` | The same; `InvertCanExecute = true` negates it |
| `IncludeCancelCommand = true` | `SupportsCancellation = true`: `{Name}CancelCommand`, which can execute while `CanBeCanceled` as in CommunityToolkit.Mvvm, and a `Cancel{Name}()` method (see [Commands with Cancellation Support](SourceGenerators/ViewModel.md#-commands-with-cancellation-support)) |
| `AllowConcurrentExecutions = true` | No equivalent: an async command cannot be executed while it runs |
| `FlowExceptionsToTaskScheduler = true` | No equivalent. An exception goes to the command's `IErrorHandler`, and from a generated command to `CommandErrorHandler.Default`; with neither, it escapes `Execute`, as by default in CommunityToolkit.Mvvm (see [Error handling](Command/ErrorHandling.md)) |
| `[property: SomeAttribute]` on the method | No equivalent |
| Error `MVVMTK0009` or `MVVMTK0011` for a `CanExecute` that names no usable member | Error `AtcXamlToolkit0034` at the argument, and the command is generated without it. `AtcXamlToolkit0035` reports `ParameterValue(s)` that do not fit the method, `AtcXamlToolkit0036` a name that gives no identifier or that the class declares |
| Warning `MVVMTK0039` for an `async void` method | Warning `AtcXamlToolkit0037` |
| `RelayCommand`, `RelayCommand<T>` | `RelayCommand`, `RelayCommand<T>` |
| `AsyncRelayCommand`, `AsyncRelayCommand<T>` | `RelayCommandAsync`, `RelayCommandAsync<T>` |
| `IRelayCommand`, `IRelayCommand<T>` | `IRelayCommand`, `IRelayCommand<T>` |
| `IAsyncRelayCommand`, `IAsyncRelayCommand<T>` | `IRelayCommandAsync`, `IRelayCommandAsync<T>` |
| `NotifyCanExecuteChanged()` | `RaiseCanExecuteChanged()` |
| `IsRunning` | `IsExecuting` |
| `ExecuteAsync(parameter)`, `Cancel()` | The same |
| `CanBeCanceled` | The same |
| `IsCancellationRequested` | The same while the cancelled run winds down, but false again once it ends; CommunityToolkit.Mvvm keeps it true until the next run |
| `command.CreateCancelCommand()` | `command.CancelCommand`, the same instance every time |
| `ExecutionTask` | No equivalent |

## Messenger

| CommunityToolkit.Mvvm | Atc.XamlToolkit |
|---|---|
| `WeakReferenceMessenger.Default` | `Messenger.Default`, which holds the recipients through weak references |
| `StrongReferenceMessenger.Default` | `Messenger.Default`, registering with `keepTargetAlive: true` |
| `Register<TMessage>(recipient)` for an `IRecipient<TMessage>` | The same |
| `Register<TMessage, TToken>(recipient, token)` for an `IRecipient<TMessage>` | `Register<TMessage>(recipient, token)` |
| `Register<TRecipient, TMessage>(recipient, (r, m) => ...)` | `Register<TMessage>(recipient, m => ...)`: the handler can use `this` |
| `Register<TRecipient, TMessage, TToken>(recipient, token, (r, m) => ...)` | `Register<TMessage>(recipient, token, m => ...)` |
| `RegisterAll(recipient)` | No equivalent: a `Register<TMessage>(this)` for each `IRecipient<TMessage>` |
| `Unregister<TMessage>(recipient)` | `UnRegister<TMessage>(recipient)` |
| `Unregister<TMessage, TToken>(recipient, token)` | `UnRegister<TMessage>(recipient, token)` |
| `UnregisterAll(recipient)` | `UnRegister(recipient)` |
| `Send(message)`, which returns the message | `Send(message)`, which returns nothing. For a request message, `Request(message)` returns it, and throws when nobody replied |
| `Send(message, token)` | The same |
| `IsRegistered<TMessage>(recipient)` | No equivalent |
| `ValueChangedMessage<T>` and its `Value` | `GenericMessage<T>` and its `Content` |
| `PropertyChangedMessage<T>`: `Sender`, `PropertyName`, `OldValue`, `NewValue` | The same |
| `RequestMessage<T>` and `AsyncRequestMessage<T>`: `Reply`, `Response`, `HasReceivedResponse`, the conversion to `T`, `await` | The same, also the `InvalidOperationException` for a second reply or a `Response` nobody gave. Send one with `Request(message)` instead of `Send`: `User user = messenger.Request(new CurrentUserRequest());`. `Request` throws when nobody replied; for a question that may go unanswered, `Send` it and check `HasReceivedResponse` (see [RequestMessage\<TResponse\>](Messaging/Readme.md#requestmessagetresponse)) |
| `Send<TMessage>()` and `Send<TMessage, TToken>(token)`, which create the message | `Send(new TMessage())` and `Send(new TMessage(), token)`; for a request message, `Request(new TMessage())` and `Request(new TMessage(), token)` |
| `CollectionRequestMessage<T>`, `AsyncCollectionRequestMessage<T>` | No equivalent |

A recipient, before:

```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using CommunityToolkit.Mvvm.Messaging.Messages;

public sealed class UserChanged(string user) : ValueChangedMessage<string>(user);

public sealed class StatusChanged(string status) : ValueChangedMessage<string>(status);

public partial class StatusViewModel : ObservableRecipient, IRecipient<UserChanged>
{
    [ObservableProperty]
    private string user = string.Empty;

    [ObservableProperty]
    private string status = string.Empty;

    protected override void OnActivated()
    {
        Messenger.RegisterAll(this);
        Messenger.Register<StatusViewModel, StatusChanged>(this, static (r, m) => r.Status = m.Value);
    }

    public void Receive(UserChanged message) => User = message.Value;
}
```

And after:

```csharp
using Atc.XamlToolkit.Messaging;
using Atc.XamlToolkit.Mvvm;

public sealed class UserChanged(string user) : GenericMessage<string>(user);

public sealed class StatusChanged(string status) : GenericMessage<string>(status);

public partial class StatusViewModel : ViewModelBase, IRecipient<UserChanged>
{
    [ObservableProperty]
    private string user = string.Empty;

    [ObservableProperty]
    private string status = string.Empty;

    public StatusViewModel()
    {
        MessengerInstance.Register<UserChanged>(this);
        MessengerInstance.Register<StatusChanged>(this, m => Status = m.Content);
    }

    public void Receive(UserChanged message) => User = message.Content;
}
```

Call `Cleanup()` when the view model is no longer used, to unregister it. See [Messaging](Messaging/Readme.md) for the rest: tokens, derived messages, sending to one type of recipient.

## Other

| CommunityToolkit.Mvvm | Atc.XamlToolkit |
|---|---|
| `Ioc.Default` | No equivalent. `Ioc` wraps an `IServiceProvider`: use the one of `Microsoft.Extensions.DependencyInjection` or the host |
| `ObservableGroupedCollection<TKey, TElement>` and the other grouped collections | No equivalent |
| `IMessenger.CreateObservable<TMessage>()` | No equivalent |

## Using both in one project

A project can reference both packages and move one class at a time. Checked with CommunityToolkit.Mvvm 8.4.2:

- **Each generator reads only its own attributes.** CommunityToolkit's `[ObservableProperty]` and `[RelayCommand]` are generated by CommunityToolkit, the toolkit's by the toolkit, in the same project.
- **A class uses one library**: its base class and its attributes come from the same one. CommunityToolkit's `[ObservableProperty]` in a class that derives from `ViewModelBase` is error `MVVMTK0019`; the toolkit's in a class that derives from CommunityToolkit's `ObservableObject` is warning `AtcXamlToolkit0014`, and no property is generated.
- **A file imports the namespaces of one library.** With both `using CommunityToolkit.Mvvm.ComponentModel;` and `using Atc.XamlToolkit.Mvvm;`, `ObservableObject` and `[ObservableProperty]` are ambiguous (error CS0104). In a file that needs both, write the full name of one, or give it an alias (`using CtkObservableObject = CommunityToolkit.Mvvm.ComponentModel.ObservableObject;`).
- **The two messengers are separate.** A message reaches the recipients registered with the messenger it is sent through.
- **The command names differ.** A view bound to both kinds of view models finds `LoadCommand` on one and `LoadAsyncCommand` on the other, unless the toolkit's command is given the name (`[RelayCommand("Load")]`).

Moving a class: change its `using` directives and base class, fix what the compiler reports, then go through [Changes that still compile](#changes-that-still-compile).

## What the toolkit adds

- `[ComputedProperty]`: a property computed from others, with its dependencies found by the generator (see [Computed Properties](SourceGenerators/ViewModel.md#-computed-properties-with-automatic-dependency-detection)).
- `[ObservableProperty]` options: `UseIsDirty`, `BeforeChangedCallback` / `AfterChangedCallback`, `IsRequired`, `SetterAccessModifier` and `GenerateDocumentation`.
- `[RelayCommand]` options: `AutoSetIsBusy` (see [Commands with auto set on IsBusy](SourceGenerators/ViewModel.md#-commands-with-auto-set-on-isbusy)), `ExecuteOnBackgroundThread`, `ParameterValue` / `ParameterValues` and `InvertCanExecute`.
- `[ObservableDtoViewModel]`: a view model that wraps a DTO, with `IsDirty` and validation (see [ViewModel](SourceGenerators/ViewModel.md#-wrapping-dtos-with-observabledtoviewmodel)).
- `[NotifyOnCultureChange]`: view models that follow a language switch.
- `IUiDispatcher`: run work on the UI thread from a view model (see [Threading](Threading/Readme.md)).
- Generators for controls: `[DependencyProperty]`, `[StyledProperty]`, `[AttachedProperty]`, `[RoutedEvent]` and more (see [Source generators](SourceGenerators/Readme.md)).
- Behaviors and value converters for WPF, WinUI and Avalonia (see [Behaviors](Behaviors/Readme.md) and [Value converters](ValueConverters/Readme.md)).
