# 🔔 Messaging System

The Atc.XamlToolkit provides a powerful **Messenger** pattern implementation for decoupled communication between ViewModels and other components.

The messenger and the message types are in the `Atc.XamlToolkit.Messaging` namespace. `ViewModelBase` is in `Atc.XamlToolkit.Mvvm`.

## Why Use Messaging?

- ✅ **Loose Coupling** - Components don't need direct references to each other
- ✅ **Scalability** - Easy to add new message handlers without modifying existing code
- ✅ **Testability** - Mock message sending/receiving in unit tests
- ✅ **Clean Architecture** - Follows SOLID principles and separation of concerns

## Getting Started

### Basic Message Sending

```csharp
// Send a simple notification
Messenger.Default.Send(new NotificationMessage("RefreshData"));

// Send typed data
Messenger.Default.Send(new GenericMessage<User>(currentUser));
```

### Registering for Messages

```csharp
using Atc.XamlToolkit.Messaging;
using Atc.XamlToolkit.Mvvm;

public class MainViewModel : ViewModelBase
{
    public MainViewModel()
    {
        // Register for messages
        Messenger.Default.Register<NotificationMessage>(this, HandleNotification);
        Messenger.Default.Register<GenericMessage<User>>(this, HandleUserMessage);
    }

    private void HandleNotification(NotificationMessage msg)
    {
        if (msg.Notification == "RefreshData")
        {
            // Refresh your data...
        }
    }

    private void HandleUserMessage(GenericMessage<User> msg)
    {
        var user = msg.Content;
        // Handle user data...
    }

    public override void Cleanup()
    {
        // Don't forget to unregister!
        Messenger.Default.UnRegister(this);
        base.Cleanup();
    }
}
```

`ViewModelBase.Cleanup()` also unregisters the view model from its `MessengerInstance` (see [Always Unregister](#1-always-unregister)).

### Registering with `IRecipient<T>`

A class can implement `IRecipient<TMessage>` instead of passing a method. The `MessengerExtensions` methods register and unregister it:

```csharp
using Atc.XamlToolkit.Messaging;
using Atc.XamlToolkit.Mvvm;

public sealed class UserPanelViewModel : ViewModelBase, IRecipient<GenericMessage<User>>
{
    public UserPanelViewModel()
    {
        // Calls Receive for every GenericMessage<User>
        MessengerInstance.Register(this);
    }

    public void Receive(GenericMessage<User> message)
    {
        var user = message.Content;
        // Handle user data...
    }
}
```

| Extension method | What it does |
|------------------|--------------|
| `Register<TMessage>(recipient, keepTargetAlive = false)` | Registers `recipient.Receive` for `TMessage`. |
| `Register<TMessage>(recipient, token, keepTargetAlive = false)` | The same, for messages sent with `token`. |
| `RegisterDerived<TMessage>(recipient, keepTargetAlive = false)` | Registers `recipient.Receive` for `TMessage` and the types derived from it. |
| `RegisterDerived<TMessage>(recipient, token, keepTargetAlive = false)` | The same, for messages sent with `token`. |
| `UnRegister<TMessage>(recipient)` | Removes the registration for `TMessage`. |

> **A `bool` after the recipient means `keepTargetAlive`.** `Register<BaseMessage>(this, true)` keeps the recipient alive and does not deliver derived messages. To receive derived messages, call `RegisterDerived<BaseMessage>(this)`.
>
> **Upgrading from 4.2.0 or earlier:** the overload `Register<TMessage>(recipient, receiveDerivedMessagesToo, keepTargetAlive = false)` is removed, because a single `true` never reached it. Replace a call to it with `RegisterDerived<TMessage>(recipient, keepTargetAlive)`. A call with the argument named no longer compiles. A call with two `bool` values, such as `Register<BaseMessage>(this, true, false)`, still compiles, but now as the token overload with the token `true`, so it gets no messages sent without a token: replace it too.

A class that implements `IRecipient<T>` for more than one message type must name the type: `MessengerInstance.Register<GenericMessage<User>>(this)`.

## Message Types

### GenericMessage\<T\>

Send typed data between components:

```csharp
// Send a string message
Messenger.Default.Send(new GenericMessage<string>("Hello World"));

// Send an integer
Messenger.Default.Send(new GenericMessage<int>(42));

// Send a complex object
Messenger.Default.Send(
    new GenericMessage<User>(
        new User
        {
            Id = 1,
            Name = "John Doe"
        }));
```

### NotificationMessage

Simple string-based notifications for triggering actions:

```csharp
// Send a notification
Messenger.Default.Send(new NotificationMessage("UserLoggedOut"));

// Receive and handle
Messenger.Default.Register<NotificationMessage>(this, msg =>
{
    switch (msg.Notification)
    {
        case "UserLoggedOut":
            // Handle logout...
            break;
        case "RefreshData":
            // Refresh data...
            break;
    }
});
```

### NotificationMessageAction

Messages with callback actions that receivers can execute:

```csharp
// Sender side
var message = new NotificationMessageAction(
    "ConfirmDelete",
    () => Console.WriteLine("Delete confirmed!"));

Messenger.Default.Send(message);

// Receiver side
Messenger.Default.Register<NotificationMessageAction>(this, msg =>
{
    if (msg.Notification == "ConfirmDelete")
    {
        // Show confirmation dialog...
        if (userConfirmed)
        {
            msg.Execute(); // Execute the callback
        }
    }
});
```

### NotificationMessageAction\<TCallbackParameter\>

Messages with parameterized callbacks:

```csharp
// Sender side
var message = new NotificationMessageAction<bool>(
    "ConfirmDelete",
    confirmed =>
    {
        if (confirmed)
        {
            DeleteItem();
        }
    });

Messenger.Default.Send(message);

// Receiver side
Messenger.Default.Register<NotificationMessageAction<bool>>(this, msg =>
{
    if (msg.Notification == "ConfirmDelete")
    {
        var result = ShowConfirmationDialog();
        msg.Execute(result); // Pass result to callback
    }
});
```

### PropertyChangedMessage\<T\>

Broadcast property value changes across the application:

```csharp
// Send property change notification
Messenger.Default.Send(new PropertyChangedMessage<string>(
    sender: this,
    oldValue: "John",
    newValue: "Jane",
    propertyName: "UserName"));

// Receive and react to property changes
Messenger.Default.Register<PropertyChangedMessage<string>>(this, msg =>
{
    if (msg.PropertyName == "UserName")
    {
        Console.WriteLine($"UserName changed from {msg.OldValue} to {msg.NewValue}");
    }
});
```

### NotificationMessageWithCallback

Generic notification with callback support:

```csharp
// Sender side
var message = new NotificationMessageWithCallback(
    "RequestData",
    () =>
    {
        // Callback when data is ready
        ProcessData();
    });

Messenger.Default.Send(message);

// Receiver side
Messenger.Default.Register<NotificationMessageWithCallback>(this, msg =>
{
    if (msg.Notification == "RequestData")
    {
        // Prepare data...
        msg.Execute(); // Notify sender that data is ready
    }
});
```

### RequestMessage\<TResponse\>

Ask a question and get a typed answer. Derive a message type of your own, which a recipient (typically a service) registers for and answers with `Reply`. The sender sends it with `Request`, which returns the message with the answer: assigned to the answer's type, it converts to the answer.

```csharp
public sealed class CurrentUserRequest : RequestMessage<User>;

// The recipient answers
Messenger.Default.Register<CurrentUserRequest>(this, m => m.Reply(session.CurrentUser));

// The sender gets the answer
User user = Messenger.Default.Request(new CurrentUserRequest());
```

- **`var` gives the message, not the answer.** `var request = Messenger.Default.Request(...)` is the `CurrentUserRequest`; read the answer from `request.Response`, or write the answer's type as above.
- **Nobody replied.** `Request` throws an `InvalidOperationException` that names the message. For a question that may go unanswered, send it with `Send` and check `HasReceivedResponse`:

  ```csharp
  var request = new CurrentUserRequest();
  Messenger.Default.Send(request);
  var user = request.HasReceivedResponse ? request.Response : null;
  ```

- **One recipient replies.** A second `Reply` throws, and the exception stops the delivery to the remaining recipients and reaches the sender. A recipient that should only answer when no other did checks `HasReceivedResponse` first. So let a service answer, which lives once; a view model that answers unregisters when it is no longer used (`Cleanup()`, see [Always Unregister](#1-always-unregister)), as the messenger holds it weakly and an old instance that is not yet collected answers too.
- **Tokens and derived messages** work as for any message: `Request(message, token)` reaches the recipients registered with the token, and a recipient registered with `RegisterDerived` or `receiveDerivedMessagesToo` for `RequestMessage<User>` answers every request of a type derived from it.

### AsyncRequestMessage\<TResponse\>

The same for an answer that takes time: the recipient replies with a value or a task, and the sender awaits the message.

```csharp
public sealed class CustomersRequest : AsyncRequestMessage<IReadOnlyList<Customer>>;

// The recipient answers with a task
Messenger.Default.Register<CustomersRequest>(this, m => m.Reply(repository.GetAllAsync()));

// The sender awaits the answer
IReadOnlyList<Customer> customers = await Messenger.Default.Request(new CustomersRequest());
```

When nobody replied, `Request` throws before anything is awaited.

## Registration and Sending Options

`IMessenger` has these members:

| Member | What it does |
|--------|--------------|
| `Register<TMessage>(recipient, action, keepTargetAlive = false)` | Calls `action` for every `TMessage` sent without a token. |
| `Register<TMessage>(recipient, token, action, keepTargetAlive = false)` | Calls `action` for every `TMessage` sent with an equal token. |
| `Register<TMessage>(recipient, receiveDerivedMessagesToo, action, keepTargetAlive = false)` | Also calls `action` for message types derived from `TMessage`. |
| `Register<TMessage>(recipient, token, receiveDerivedMessagesToo, action, keepTargetAlive = false)` | Both of the above. |
| `Send<TMessage>(message)` | Sends to the recipients registered without a token. |
| `Send<TMessage>(message, token)` | Sends to the recipients registered with an equal token. |
| `Send<TMessage, TTarget>(message)` | Sends only to recipients of type `TTarget` (or derived from it). |
| `UnRegister(recipient)` | Removes all registrations of the recipient. |
| `UnRegister<TMessage>(recipient)` | Removes the recipient's registrations for `TMessage`. |
| `UnRegister<TMessage>(recipient, token)` | The same, for one token. |
| `UnRegister<TMessage>(recipient, action)` / `UnRegister<TMessage>(recipient, token, action)` | Removes one handler. |

### Lambdas that capture variables

The messenger holds the recipient through a weak reference. A handler that is a method of the recipient, or a lambda that only uses `this`, lives as long as the recipient.

A lambda that captures a local variable or a parameter works the same way. The compiler moves the captured variables to a hidden object that only the handler refers to. The messenger keeps that object alive for as long as the recipient lives, and lets it go with the recipient or when you unregister. It does not keep the recipient alive, also when the lambda uses `this`:

```csharp
using Atc.XamlToolkit.Messaging;
using Atc.XamlToolkit.Mvvm;

public sealed class StatusBarViewModel : ViewModelBase
{
    public void ListenFor(string notification)
    {
        // The lambda captures 'notification'; the handler works for as long as this view model lives.
        MessengerInstance.Register<NotificationMessage>(
            this,
            msg =>
            {
                if (msg.Notification == notification)
                {
                    StatusText = notification;
                }
            });
    }

    public string StatusText { get; private set; } = string.Empty;
}
```

Versions up to 4.2.0 held that hidden object weakly, so such a handler stopped being called after a garbage collection, with no error. There, pass `keepTargetAlive: true` for a lambda that captures variables.

### Holding the handler strongly (`keepTargetAlive`)

`keepTargetAlive: true` makes the messenger hold the handler's target strongly until you unregister it. You only need it for a handler that is a method of an object other than the recipient, when nothing else keeps that object alive. When the target is the recipient, the recipient stays alive too. Unregister when you are done, for example with `Cleanup()`.

The command classes keep a lambda's hidden object alive too, for as long as the command lives. Their `keepTargetAlive` parameter only matters for a method of another object: it applies to the `execute` and `canExecute` delegates of `RelayCommand` and to the `canExecute` delegate of `RelayCommandAsync`.

### Receiving derived messages

By default a recipient gets only messages of exactly the registered type. Pass `receiveDerivedMessagesToo: true` to also get messages of derived types, or of types that implement the registered interface:

```csharp
// Called for NotificationMessage, NotificationMessageAction, GenericMessage<T>, ...
Messenger.Default.Register<MessageBase>(
    this,
    receiveDerivedMessagesToo: true,
    msg => Console.WriteLine($"Message from {msg.Sender}"));
```

The messenger routes a message by the type argument of `Send`, not by the type of the object. `Send<MessageBase>(notification)` does not reach a recipient registered for exactly `NotificationMessage`.

### Sending to one type of recipient

`Send<TMessage, TTarget>` delivers the message only to recipients of type `TTarget`, or of a type derived from it or implementing it:

```csharp
// Only InventoryViewModel instances receive this message
Messenger.Default.Send<NotificationMessage, InventoryViewModel>(
    new NotificationMessage("Refresh"));
```

## Best Practices

### 1. Always Unregister

The messenger holds a recipient through a weak reference, so a recipient is not kept alive by default. But a recipient you no longer use still receives messages until the garbage collector removes it. A recipient registered with `keepTargetAlive: true` stays alive until you unregister it.

`ViewModelBase.Cleanup()` unregisters the view model from its `MessengerInstance`. Call `Cleanup()` when the view model is no longer used. Override it to release other resources:

```csharp
public class MyViewModel : ViewModelBase
{
    public MyViewModel()
    {
        MessengerInstance.Register<NotificationMessage>(this, HandleMessage);
    }

    public override void Cleanup()
    {
        // Release other resources here
        base.Cleanup(); // Unregisters this view model from MessengerInstance
    }

    private void HandleMessage(NotificationMessage msg)
    {
        // Handle message...
    }
}
```

A class that does not derive from `ViewModelBase` unregisters itself, for example with `Messenger.Default.UnRegister(this)`.

> **Listening to non-Messenger events?** When the source is something *outside* the Messenger system — a model's `INotifyCollectionChanged` or `INotifyPropertyChanged`, a third-party event you don't own — see [Weak event listening](../Mvvm/Readme.md#-weak-event-listening) for the `WeakCollectionChangedListener` / `WeakPropertyChangedListener` sugar helpers (and the underlying `WeakEventListener<TSubscriber, TEventArgs>` primitive).

### 2. Use Typed Messages

Prefer `GenericMessage<T>` over string-based messages for type safety:

```csharp
// ❌ Avoid: Stringly-typed
Messenger.Default.Send(new NotificationMessage("User:John:Age:30"));

// ✅ Better: Strongly-typed
Messenger.Default.Send(
    new GenericMessage<User>(
        new User
        {
            Name = "John",
            Age = 30
        }));
```

### 3. Define Message Constants

Create a central location for all message identifiers:

```csharp
public static class MessageConstants
{
    public const string RefreshData = nameof(RefreshData);
    public const string UserLoggedIn = nameof(UserLoggedIn);
    public const string UserLoggedOut = nameof(UserLoggedOut);
    public const string NavigateToSettings = nameof(NavigateToSettings);
}

// Usage
Messenger.Default.Send(new NotificationMessage(MessageConstants.RefreshData));
```

### 4. Use Message Tokens for Scoping

Target messages to specific recipients using tokens:

```csharp
// Send with token
Messenger.Default.Send(
    new GenericMessage<string>("Data"),
    token: "ViewGroup1");

// Only recipients registered with "ViewGroup1" token will receive it
Messenger.Default.Register<GenericMessage<string>>(
    this,
    "ViewGroup1", // Token
    HandleMessage);
```

Tokens are compared with `Equals`. A recipient registered without a token does not receive a message sent with a token, and a recipient registered with a token does not receive a message sent without one.

### 5. Keep Messages Simple

Messages should be simple Data Transfer Objects (DTOs):

```csharp
// ✅ Good: Simple DTO
public class UserLoggedInMessage
{
    public int UserId { get; set; }

    public string UserName { get; set; }

    public DateTime LoginTime { get; set; }
}

// ❌ Avoid: Complex objects with behavior
public class UserLoggedInMessage
{
    public User User { get; set; }

    public IUserRepository Repository { get; set; } // Don't pass services

    public void SaveToDatabase() { } // Don't add behavior
}
```

### 6. Document Your Message Contracts

Create documentation for all messages used in your application:

```csharp
/// <summary>
/// Messages used throughout the application.
/// </summary>
public static class AppMessages
{
    /// <summary>
    /// Sent when user authentication is successful.
    /// Payload: GenericMessage&lt;User&gt;
    /// </summary>
    public const string UserAuthenticated = nameof(UserAuthenticated);

    /// <summary>
    /// Sent to request navigation to a specific view.
    /// Payload: GenericMessage&lt;string&gt; (view name)
    /// </summary>
    public const string NavigateToView = nameof(NavigateToView);
}
```

## Advanced Scenarios

### Cross-Module Communication

Ideal for plugin architectures or modular applications:

```csharp
// Module A (Order Module)
public class OrderViewModel : ViewModelBase
{
    private void OnOrderCompleted()
    {
        Messenger.Default.Send(new GenericMessage<Order>(currentOrder));
    }
}

// Module B (Inventory Module)
public class InventoryViewModel : ViewModelBase
{
    public InventoryViewModel()
    {
        Messenger.Default.Register<GenericMessage<Order>>(this, OnOrderReceived);
    }

    private void OnOrderReceived(GenericMessage<Order> msg)
    {
        // Update inventory based on order
        UpdateInventory(msg.Content);
    }
}
```

### Broadcast Events

Notify multiple ViewModels of system-wide events:

```csharp
// Central service
public class ApplicationService
{
    public void NotifyThemeChanged(string newTheme)
    {
        Messenger.Default.Send(new GenericMessage<string>(newTheme));
    }
}

// Multiple ViewModels can listen
public class MainViewModel : ViewModelBase
{
    public MainViewModel()
    {
        Messenger.Default.Register<GenericMessage<string>>(this, OnThemeChanged);
    }

    private void OnThemeChanged(GenericMessage<string> msg)
    {
        ApplyTheme(msg.Content);
    }
}
```

### Request-Response Pattern

Use a request message: a type of its own for each question, so no string has to match, and an exception when nobody answers. See [RequestMessage\<TResponse\>](#requestmessagetresponse) and [AsyncRequestMessage\<TResponse\>](#asyncrequestmessagetresponse).

```csharp
public sealed class CustomersRequest : AsyncRequestMessage<IReadOnlyList<Customer>>;

// Provider, such as a service
Messenger.Default.Register<CustomersRequest>(this, m => m.Reply(repository.GetAllAsync()));

// Requester
IReadOnlyList<Customer> customers = await Messenger.Default.Request(new CustomersRequest());
DisplayCustomers(customers);
```

A request message is answered by any recipient of its type, typically a service. To ask the view of one view model, use an `Interaction<TInput, TOutput>` instead (see [Asking the view](../Mvvm/Readme.md#-asking-the-view-interactiontinput-toutput)): it belongs to the view model, and its view answers it.

## Testing with Messenger

### Injecting a messenger

`ViewModelBase` has a protected constructor that takes an `IMessenger`. The view model uses it through the protected `MessengerInstance` property. Without one, `MessengerInstance` is `Messenger.Default`, read when the view model first uses it (see [Replacing `Messenger.Default`](#replacing-messengerdefault)).

```csharp
using Atc.XamlToolkit.Messaging;
using Atc.XamlToolkit.Mvvm;

public class MyViewModel : ViewModelBase
{
    public MyViewModel()
    {
    }

    public MyViewModel(IMessenger messenger)
        : base(messenger)
    {
    }

    public void ExecuteAction()
    {
        // ...
        MessengerInstance.Send(new NotificationMessage("ActionCompleted"));
    }
}
```

A test then gives each view model its own `new Messenger()`, and tests do not share messages. With dependency injection, register one `IMessenger` (for example `Messenger.Default`) and take it in the constructor.

### Unit Testing Message Sending

```csharp
[Fact]
public void Should_Send_Message_When_Action_Executed()
{
    // Arrange
    var messenger = new Messenger();
    var viewModel = new MyViewModel(messenger);
    var messageReceived = false;

    // The lambda captures a local variable; the messenger keeps it alive as long as the recipient.
    messenger.Register<NotificationMessage>(
        this,
        msg =>
        {
            if (msg.Notification == "ActionCompleted")
            {
                messageReceived = true;
            }
        });

    // Act
    viewModel.ExecuteAction();

    // Assert
    Assert.True(messageReceived);
}
```

### Replacing `Messenger.Default`

Code that uses `Messenger.Default` directly can be tested with these static methods:

- `Messenger.OverrideDefault(messenger)` makes `Messenger.Default` return the given messenger.
- `Messenger.Reset()` clears the default. The next read of `Messenger.Default` creates a new `Messenger`. The instance method `ResetAll()` does the same.

```csharp
public sealed class OrderTests : IDisposable
{
    private readonly Messenger messenger = new();

    public OrderTests()
        => Messenger.OverrideDefault(messenger);

    public void Dispose()
        => Messenger.Reset();
}
```

A view model without a messenger of its own reads `Messenger.Default` when it first uses `MessengerInstance`, and keeps that messenger, so its `Cleanup()` unregisters it from the messenger it registered with. A view model that registers in its constructor uses the default as it is then, so override the default before you create it. `Messenger.Default` is shared by the whole process: do not run tests that replace it in parallel.

When `Send` comes across a registration whose recipient was collected, the messenger removes such registrations. `RequestCleanup()` asks for that cleanup; `Cleanup()` runs it at once. `Register` and `UnRegister` ask for one too. With a `SynchronizationContext` (a UI thread) it is posted, and one cleanup serves every request made before it runs. Without one (a host, a test, a background thread) it runs inline, once the registrations and unregistrations since the last cleanup reach the number of recipients that cleanup kept, at least 64, so registering many recipients does not scan them all each time. An unregistered recipient gets no message while it waits to be removed.

### Mocking Message Reception

```csharp
[Fact]
public void Should_Handle_Message_Correctly()
{
    // Arrange
    var viewModel = new MyViewModel();
    var testUser = new User { Name = "Test" };

    // Act
    Messenger.Default.Send(new GenericMessage<User>(testUser));

    // Assert
    Assert.Equal("Test", viewModel.CurrentUser.Name);
}
```

## Common Patterns

### Navigation Message Pattern

```csharp
public class NavigationMessage
{
    public string ViewName { get; set; }
    public object Parameter { get; set; }
}

// Send
Messenger.Default.Send(
    new GenericMessage<NavigationMessage>(
        new NavigationMessage
        {
            ViewName = "DetailView",
            Parameter = userId
        }));
```

### Status Update Pattern

```csharp
public class StatusMessage
{
    public string Message { get; set; }
    public StatusLevel Level { get; set; }
}

// Send status updates
Messenger.Default.Send(
    new GenericMessage<StatusMessage>(
        new StatusMessage
        {
            Message = "Processing...",
            Level = StatusLevel.Info
        }));
```

### Dialog Request Pattern

```csharp
var dialogMessage = new NotificationMessageAction<bool>(
    "ShowConfirmDialog",
    confirmed =>
    {
        if (confirmed)
        {
            // Proceed with action
        }
    });

Messenger.Default.Send(dialogMessage);
```

To ask the view of one view model, and await its answer, prefer an `Interaction<TInput, TOutput>` (see
[Asking the view](../Mvvm/Readme.md#-asking-the-view-interactiontinput-toutput)). It belongs to the view model
rather than to every recipient of the message type, and a question nobody answers throws an exception
instead of being silently ignored.

## Summary

The Messenger system in Atc.XamlToolkit provides:

- ✅ Loose coupling between components
- ✅ Type-safe message passing
- ✅ Request messages that return a typed answer, and messages with callbacks
- ✅ Token-based message scoping
- ✅ Easy to test and maintain

Use it to create clean, maintainable MVVM applications with minimal dependencies between ViewModels.
