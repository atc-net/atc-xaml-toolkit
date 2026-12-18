# ⚙️ ViewModel with Source Generation

The **Atc.XamlToolkit Source Generators** simplify ViewModel development by reducing boilerplate code for properties and commands. With attributes like `ObservableProperty` and `RelayCommand`, you can focus on business logic while automatically handling property change notifications and command implementations.

---

## 🚀 Setting Up Your First ViewModel

### ✨ Creating a Simple ViewModel

Let's start by defining a ViewModel using source generators.

> **Tip:** We recommend moving toolkit usings (e.g. `using Atc.XamlToolkit.Mvvm;`) into your `GlobalUsings.cs` file so they don't need to be repeated in every file.

```csharp
using Atc.XamlToolkit.Mvvm;

public partial class TestViewModel : ViewModelBase
{
    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string greeting = string.Empty;

    [RelayCommand]
    private void SayHello()
        => Greeting = $"Hello, {Name}!";
}
```

### 🔍 What's Happening Here?

- `ObservablePropertyAttribute` automatically generates the `Name` and `Greeting` properties, including `INotifyPropertyChanged` support.
- `RelayCommand` generates a `SayHelloCommand` from the `SayHello` method, which can be bound to a button in the UI.
- The properties can also be declared as C# 14 partial properties, `[ObservableProperty] public partial string Name { get; set; } = string.Empty;`, and the generator writes their implementation (see [Partial properties](#-partial-properties)).
- Set the property (`Greeting = ...`), not the field: writing the field skips the change notification, and is reported as `AtcXamlToolkit0033`.

### 🖥️ XAML Binding Example

```xml
<UserControl xmlns:local="clr-namespace:MyApp.MyUserControl">
    <UserControl.DataContext>
        <local:TestViewModel/>
    </UserControl.DataContext>

    <StackPanel>

        <TextBox Text="{Binding Path=Name, UpdateSourceTrigger=PropertyChanged}" />

        <Button Content="Say Hello" Command="{Binding Path=SayHelloCommand}" />

        <TextBlock Text="{Binding Path=Greeting}" />

    </StackPanel>
</UserControl>
```

This setup allows the UI to dynamically update when the Name property changes.

---

## 📌 Attributes for Property Source Generation

The `ObservableProperty` attribute automatically generates properties from private fields, or implements partial properties (see [Partial properties](#-partial-properties)), including `INotifyPropertyChanged` support.

- **The class must be able to raise `PropertyChanged`.** The generated setter calls `RaisePropertyChanged`, so the `partial` class has to derive from `ObservableObject` or `ViewModelBase`, or carry `[INotifyPropertyChanged]`, itself or on a base class. In a class that does neither, for example one that implements `INotifyPropertyChanged` by hand, no property is generated and the field or partial property is reported as `AtcXamlToolkit0014`.
- **The generated setter always has an equality guard.** It starts with `if (field == value) { return; }`, so setting a property to the value it already has does nothing: no `PropertyChanged`, no callbacks, no `IsDirty`. A hand-written setter that raises `PropertyChanged` on every assignment behaves differently and cannot be converted one to one.
- **Set the property, not the field.** Writing the field of an `[ObservableProperty]` (`name = value;`, `count++`, `ref count`, or `margin.Left = 4` on a struct field) skips the generated setter: no `PropertyChanged`, no callbacks, no `IsDirty`, no broadcast, no validation, so a binding keeps the old value. Outside a constructor or an object initializer, where nothing sees the object yet, a write is reported as `AtcXamlToolkit0033`, and the light bulb's **Set the property** puts the property in place of the field where the property can take the write (not a `ref` or `out` argument or a member of a struct field). Reading the field is fine, and a partial property has no field to write.

**ObservableProperty options:**

- `PropertyName` for customization (a field only: a partial property has the name it is declared with).
- `DependentPropertyNames` for 1 to many other properties to be notified.
- `DependentCommandNames` for 1 to many other commands to be notified.
- `BeforeChangedCallback` is executed before the property value changes.
- `AfterChangedCallback` is executed after the property value changes.
- `BroadcastOnChange` broadcasts a `PropertyChangedMessage<T>` via the messenger when the property changes. It calls `Broadcast(nameof(Property), oldValue, value)`, a method of `ViewModelBase`: in a class without a `Broadcast` method it can call (its own, or a base class's that is not private, taking a `string` name and two values of the property's type, `object` or a type parameter) the option has no effect and is reported as `AtcXamlToolkit0013`.
- `UseIsDirty` automatically sets `IsDirty = true` when the property changes.
- `SetterAccessModifier` gives the generated setter another accessibility than `public` (see [Non-public setters](#-non-public-setters)). A field only: a partial property declares its accessors.
- `IsRequired` emits the C# 11+ `required` modifier on the generated property — forces callers to set it via an object initializer (see [Required properties](#-required-properties)). A field only: a partial property is declared `required`.
- `GeneratePartialHooks` emits `partial void On{PropertyName}Changing/Changed({Type} value)` and `On{PropertyName}Changing/Changed({Type} oldValue, {Type} newValue)` declarations and calls — a compile-time-safe alternative to the string-named callbacks (see [Partial-method hooks](#-partial-method-hooks)).
- `GenerateDocumentation` emits a default `/// <summary>Gets or sets the {PropertyName}.</summary>` block above the generated property when the field or partial property has no XML doc comments of its own (see [XML documentation generation](#-xml-documentation-generation)).

### 🛠 Quick Start: Using `ObservableProperty`

```csharp
// Generates a property named "Name"
[ObservableProperty()]
private string name;

// Generates a property named "MyName"
[ObservableProperty("MyName")]
private string name;

// Generates a property named "MyName" and notifies FullName and Age
[ObservableProperty(nameof(MyName), DependentPropertyNames = [nameof(FullName), nameof(Age)])]
private string name;

// Generates a property named "MyName" and notifies ApplyCommand and SaveCommand
[ObservableProperty(nameof(MyName), DependentCommandNames = [nameof(ApplyCommand), nameof(SaveCommand)])]
private string name;

// Implements the partial property "Name" (C# 14, see Partial properties below)
[ObservableProperty]
public partial string Name { get; set; } = string.Empty;
```

### 🧩 Partial properties

`[ObservableProperty]` also goes on a C# 14 partial property. You declare the property as it should look to the rest of the code, and the generator writes its implementation, which keeps the value in the property's own backing field (the `field` keyword):

```csharp
public partial class CustomerViewModel : ViewModelBase
{
    [ObservableProperty]
    [Required]
    public partial string Name { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Total))]
    public partial int Count { get; private set; }

    public int Total => Count * 2;
}
```

Generated for `Name`:

```csharp
public partial string Name
{
    get => field;
    set
    {
        if (field == value)
        {
            return;
        }

        field = value;
        OnPropertyChanged(NameChangedArgs);
    }
}
```

> 📝 `NameChangedArgs` is a `PropertyChangedEventArgs` the generated code keeps in a `private static readonly` field of the class, one per name it raises, so a raise looks nothing up. The other examples on this page show the raise as `RaisePropertyChanged(nameof(Name))` to keep them readable. A class that declares its own `RaisePropertyChanged(string)`, or has a base class that does, keeps the by-name call. See [Raising `PropertyChanged`](../Mvvm/Readme.md#-raising-propertychanged).

The declaration says what a field needs options for:

| With a field | With a partial property |
|---|---|
| `[ObservableProperty("Total")]` (`PropertyName`) | The name of the property |
| `SetterAccessModifier = PropertyAccessModifier.Private` | `{ get; private set; }`; also `private get`, and every accessibility |
| `IsRequired = true` | `public required partial ...` |
| The property is always `public` | Any accessibility, and `virtual`, `override`, `sealed` or `new` |
| A field initializer | A property initializer |
| Attributes and XML doc comments copied from the field | The property's own attributes and doc comments: nothing is copied |

`PropertyName`, `SetterAccessModifier` and `IsRequired` have no effect on a partial property, and are reported as `AtcXamlToolkit0013` there. The other options (`DependentPropertyNames`, `DependentCommandNames`, the callbacks, `BroadcastOnChange`, `UseIsDirty`, `GeneratePartialHooks`, `GenerateDocumentation`) and `[NotifyPropertyChangedFor]`, `[NotifyCanExecuteChangedFor]`, `[NotifyDataErrorInfo]` and `[NotifyOnCultureChange]` work as on a field. So does a `[ComputedProperty]` that reads the property, and a `[RelayCommand]` whose `CanExecute` names it.

What the generator can implement:

- **C# 14.** `field` is a C# 14 keyword, the default of a .NET 10 project. In a file compiled with an earlier `LangVersion`, the property gets no implementation and is reported as `AtcXamlToolkit0031`, an error.
- **A partial instance property with a `get` and a `set` accessor, without bodies.** A property that is not `partial`, already has its implementation, is `static`, is an indexer, returns a reference, has only one accessor or an `init` accessor gets nothing and is reported as `AtcXamlToolkit0030`, with the reason. A property that only the class changes has a `private set`.

Both forms can be used in the same class, and neither is going away: a field is shorter, a partial property shows the property where it is declared, so Go to Definition, a search for its name and the attributes that act on the property (validation, serialization, `[Obsolete]`) all find it there.

To move a field to the partial form, put the caret on it and pick **Convert to partial property** in the light bulb. The documentation, attributes and initializer stay; `PropertyName`, `SetterAccessModifier` and `IsRequired` become the declaration's name, `set` accessor and `required`; an attribute not valid on a property moves to the backing field (`[field: NonSerialized]`); and the field's references become the property. Every write of the field then sets the property, so the refactoring is not offered where that would not compile or would do something else, such as a `ref` to the field, or a write in the constructor of a property with `UseIsDirty` (see [Code fixes](Readme.md#code-fixes)).

#### Converting a project to partial properties

To convert every field of a project or solution at once, turn on `AtcXamlToolkit0041` in `.editorconfig` and run its fix with `dotnet format`:

```ini
[*.cs]
dotnet_diagnostic.AtcXamlToolkit0041.severity = suggestion
```

```bash
dotnet format analyzers MyApp.sln --diagnostics AtcXamlToolkit0041 --severity info
```

The rule is off by default, and `dotnet format` fixes only a rule that is on: without the `.editorconfig` line the command changes nothing. Add `AtcXamlToolkit0042` to both to convert the `[DependencyProperty]` and `[StyledProperty]` fields in the same run (see [Converting a project to partial properties](DependencyProperty.md#converting-a-project-to-partial-properties)). The fix is the refactoring above, so the same fields are converted the same way.

- **Clear `AtcXamlToolkit0033` first.** The conversion makes every write of the field a set of the property, as the fix of `AtcXamlToolkit0033` does, so the setter then runs where it did not. Where a write skips the setter on purpose, keep the field: suppress `AtcXamlToolkit0041` on it (`#pragma warning disable AtcXamlToolkit0041`), and `dotnet format` leaves it alone.
- **What stays a field.** A field the refactoring is not offered for, such as a `ref` to it or a callback string that names it, is left as it is and stays reported: what is reported after the run is what to convert by hand, or keep as a field.
- **Seeing what is left.** A build does not print an info message. To list the fields left on the command line, set the rule to `warning` and build (`warning AtcXamlToolkit0041: 'count' can be the partial property 'Count'`); the IDE shows them at `suggestion` too. Remove the line when the project is done.
- **Analyzers see the properties.** A property the generator made was generated code, which analyzers skip; the declaration is the project's own code, so rules that never saw the property can report it after the run, and a project that treats warnings as errors stops there: a `string` property named `...Url` (CA1056), a `List<T>` property (CA1002), an initializer the constructors also set (S3604, SonarAnalyzer). A `using Atc.XamlToolkit;` that only `PropertyAccessModifier` needed can become unused (IDE0005), also a `global using` in a file the run did not change, such as `GlobalUsings.cs`.
- **Build first.** `dotnet format` loads the solution in its default configuration, Debug. Build that first: where a WPF project's Debug output is missing, the XAML pass of the load cannot find the referenced assemblies, and `dotnet format` prints `Msbuild failed when processing the file ...` lines.

### 🔔 Notifying Other Properties

```csharp
// Generates a property named "Name" and notifies FullName and Age
[ObservableProperty(DependentPropertyNames = [nameof(FullName), nameof(Age)])]

// Notifies the property "Email"
[NotifyPropertyChangedFor(nameof(Email))]

// Notifies multiple properties
[NotifyPropertyChangedFor(nameof(FullName), nameof(Age))]
```

**Note:**

- `NotifyPropertyChangedFor` ensures that when the annotated property changes, specified dependent properties also get notified.

### 🧮 Computed Properties with Automatic Dependency Detection

The `ComputedProperty` attribute automatically detects which properties a computed property depends on and ensures those dependencies trigger property change notifications. This eliminates the need to manually specify `NotifyPropertyChangedFor` on multiple properties.

**What is a Computed Property?**

A computed property is a property whose value is calculated from other properties. Common examples include:

- `FullName` derived from `FirstName` and `LastName`
- `TotalPrice` calculated from `UnitPrice` and `Quantity`
- `DisplayText` formatted from multiple data fields
- `IsValid` based on validation of other properties

**How It Works:**

```csharp
public partial class PersonViewModel : ViewModelBase
{
    [ObservableProperty]
    private string firstName = string.Empty;

    [ObservableProperty]
    private string? lastName;

    // Mark computed properties with [ComputedProperty]
    [ComputedProperty]
    public string FullName => $"{FirstName} {LastName}";
}
```

**Generated Code:**

The source generator automatically analyzes `FullName` and detects it depends on `FirstName` and `LastName`. It then generates setters that notify `FullName` when either dependency changes:

```csharp
public partial class PersonViewModel
{
    public string FirstName
    {
        get => firstName;
        set
        {
            if (firstName == value) return;
            firstName = value;
            RaisePropertyChanged(nameof(FirstName));
            RaisePropertyChanged(nameof(FullName));  // Automatically added!
        }
    }

    public string? LastName
    {
        get => lastName;
        set
        {
            if (lastName == value) return;
            lastName = value;
            RaisePropertyChanged(nameof(LastName));
            RaisePropertyChanged(nameof(FullName));  // Automatically added!
        }
    }
}
```

> 📝 As on the rest of this page, the raise is shown as `RaisePropertyChanged(nameof(...))`; the generated code raises with a cached `PropertyChangedEventArgs` (`OnPropertyChanged(FullNameChangedArgs)`), see [Partial properties](#-partial-properties).

**Benefits of ComputedProperty:**

✅ **Automatic dependency detection** - No need to manually track which properties depend on each other  
✅ **Less boilerplate** - No repetitive `[NotifyPropertyChangedFor]` attributes on multiple properties  
✅ **Maintainable** - When you change the computed property implementation, dependencies are automatically updated  
✅ **Type-safe** - The generator analyzes your code, so typos in property names are impossible  
✅ **Works with expressions** - Supports expression-bodied properties, string interpolation, method calls, etc.

**Before (manual approach):**

```csharp
public partial class PersonViewModel : ViewModelBase
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FullName))]  // Manual
    private string firstName;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FullName))]  // Manual
    private string? lastName;

    public string FullName => $"{FirstName} {LastName}";
}
```

**After (with ComputedProperty):**

```csharp
public partial class PersonViewModel : ViewModelBase
{
    [ObservableProperty]
    private string firstName;

    [ObservableProperty]
    private string? lastName;

    [ComputedProperty]  // Dependencies detected automatically!
    public string FullName => $"{FirstName} {LastName}";
}
```

**Advanced Examples:**

**Multiple computed properties:**

```csharp
public partial class OrderViewModel : ViewModelBase
{
    [ObservableProperty]
    private decimal unitPrice;

    [ObservableProperty]
    private int quantity;

    [ObservableProperty]
    private decimal taxRate;

    [ComputedProperty]
    public decimal Subtotal => UnitPrice * Quantity;

    [ComputedProperty]
    public decimal Tax => Subtotal * TaxRate;

    [ComputedProperty]
    public decimal Total => Subtotal + Tax;
}
```

When `UnitPrice` or `Quantity` changes, `Subtotal`, `Tax`, and `Total` all get notified automatically!

**Complex expressions:**

```csharp
public partial class UserViewModel : ViewModelBase
{
    [ObservableProperty]
    private string? email;

    [ObservableProperty]
    private string? phoneNumber;

    [ObservableProperty]
    private bool termsAccepted;

    [ComputedProperty]
    public bool CanRegister =>
        !string.IsNullOrWhiteSpace(Email) &&
        !string.IsNullOrWhiteSpace(PhoneNumber) &&
        TermsAccepted;
}
```

**Using with ObservableDtoViewModel:**

ComputedProperty also works seamlessly with `ObservableDtoViewModel` for wrapping DTOs:

```csharp
public class PersonDto
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public DateTime? BirthDate { get; set; }
}

[ObservableDtoViewModel(typeof(PersonDto))]
public partial class PersonViewModel : ViewModelBase
{
    [ComputedProperty]
    public string FullName => $"{FirstName} {LastName}".Trim();

    [ComputedProperty]
    public int? Age => BirthDate.HasValue
        ? (int?)((DateTime.Now - BirthDate.Value).TotalDays / 365.25)
        : null;
}
```

**Best Practices:**

✅ **Use expression-bodied properties** - Keep computed properties simple and readable
✅ **Mark all computed properties** - Consistently use `[ComputedProperty]` for all derived properties
✅ **Keep logic simple** - Computed properties should be fast calculations, not heavy processing
✅ **Combine with validation** - Use computed properties to derive `IsValid` or `CanSave` states

**What's Analyzed:**

The source generator automatically detects dependencies in:

- String interpolation: `$"{FirstName} {LastName}"`
- Property access: `FirstName + " " + LastName`
- Method calls with property arguments: `string.Join(" ", FirstName, LastName)`
- Conditional expressions: `FirstName ?? "Unknown"`
- Complex expressions: `(FirstName?.Length ?? 0) + (LastName?.Length ?? 0)`

**Note:** The generator only analyzes properties defined in the same class. External method calls or properties from other objects are not tracked as dependencies. A property generated from an `[ObservableProperty]` field of a base class is not either: its setter is generated in the base class, which does not know the computed property. Reading one is reported as `AtcXamlToolkit0021`. Declare the field in the class of the computed property; otherwise raise `PropertyChanged` for the computed property yourself, for example from a `PropertyChanged` handler, and remove `[ComputedProperty]`, or keep it for the properties of the class itself and suppress the warning on the property with `#pragma warning disable AtcXamlToolkit0021`.

### 🔮 Callbacks

```csharp
// Calls DoStuff before the property changes
[ObservableProperty(BeforeChangedCallback = nameof(DoStuff))]

// Calls DoStuff after the property changes
[ObservableProperty(AfterChangedCallback = nameof(DoStuff))]

// Calls DoStuffA before and DoStuffB after the property changes
[ObservableProperty(
    BeforeChangedCallback = nameof(DoStuffA),
    AfterChangedCallback = nameof(DoStuffB))]

// Executes inline code before and after the property changes
// - Executes DoStuffA before the change
// - Executes event and DoStuffB after the change
[ObservableProperty(
    BeforeChangedCallback = "DoStuffA();",
    AfterChangedCallback = "EntrySelected?.Invoke(this, selectedEntry); DoStuffB();")]
```

The inline code is copied into the generated setter as written, so its names resolve as in the field's file. When it names something the generated file does not see otherwise (a member of the class, also one the generator adds such as `SaveCommand`, a namespace that encloses the class, a namespace the generated file imports, a global using), or calls an extension method that only the field's file brings in, the generated file also imports the `using` directives of the field's file, `using static` and aliases included. A name relative to an enclosing namespace, such as `Support.Journal` for `Consumer.Support.Journal` in `namespace Consumer`, is not found that way: write the name in full, or add a `using`.

### ❗ Required properties

`IsRequired = true` decorates the generated property with the C# 11+ `required` modifier. Callers must set the property via an object initializer (or via a constructor annotated with `[SetsRequiredMembers]`); omitting it produces compile error `CS9035`.

**When to use:** ViewModels that depend on values supplied at construction time — common for record-style ViewModels, ViewModels that wrap an `Id` or aggregate-root key, or ViewModels created via factory + initializer.

**Example:**

```csharp
public partial class CustomerViewModel : ViewModelBase
{
    [ObservableProperty(IsRequired = true)]
    private string firstName = string.Empty;
}

// OK — required member is set via object initializer
var vm = new CustomerViewModel { FirstName = "Ada" };

// CS9035 — required member 'FirstName' must be set in the object initializer
// or attribute constructor
var vm = new CustomerViewModel();
```

`IsRequired` composes freely with the other `[ObservableProperty]` options (callbacks, partial hooks, broadcasting, etc.) — they sit in different parts of the generated output.

A partial property is declared `required` instead (`public required partial string FirstName { get; set; }`); `IsRequired` on a partial property has no effect and is reported as `AtcXamlToolkit0013`.

The field of a required property needs no initializer: the compiler's CS8618 on it (a non-nullable field without a value after the constructor) is suppressed, as the required property sets it. On an `[ObservableProperty]` field without `IsRequired`, CS8618 stays: the property would return `null`, so initialize the field or make its type nullable.

### 🔒 Non-public setters

By default the generated property has a public setter. For a property that others may read but only the class, or the assembly, may change, give the setter another accessibility. A partial property declares it (see [Partial properties](#-partial-properties)):

```csharp
public partial class DeviceInfo : ObservableObject
{
    [ObservableProperty]
    public partial string Name { get; internal set; } = string.Empty;
}
```

On a field, set `SetterAccessModifier`:

```csharp
public partial class DeviceInfo : ObservableObject
{
    [ObservableProperty(SetterAccessModifier = PropertyAccessModifier.Internal)]
    private string name = string.Empty;
}
```

Generated for the field:

```csharp
public string Name
{
    get => name;
    internal set
    {
        if (name == value)
        {
            return;
        }

        name = value;
        RaisePropertyChanged(nameof(Name));
    }
}
```

The partial property gets the same setter, with `field` for `name`.

`PropertyAccessModifier` (namespace `Atc.XamlToolkit`) has the values `Public` (default), `Internal`, `Protected`, `ProtectedInternal`, `PrivateProtected` and `Private`. Change notification works the same whoever calls the setter. The option also applies to `[ObservableProperty]` fields in an `[ObservableDtoViewModel]` class. On a partial property it has no effect, as the declaration gives the accessibility, and is reported as `AtcXamlToolkit0013`.

### 🪝 Partial-method hooks

`GeneratePartialHooks = true` emits compile-time-safe partial-method declarations for change notifications instead of the string-named `BeforeChangedCallback` / `AfterChangedCallback`. The generator emits **declarations** of four partial methods plus unconditional calls to them in the setter:

| Hook | Called |
|---|---|
| `partial void On{PropertyName}Changing({Type} value)` | Before the property takes the new value |
| `partial void On{PropertyName}Changing({Type} oldValue, {Type} newValue)` | Right after it, with the value the property still has |
| `partial void On{PropertyName}Changed({Type} value)` | After the property has the new value, before `PropertyChanged` |
| `partial void On{PropertyName}Changed({Type} oldValue, {Type} newValue)` | Right after it, with the value the property had |

The old value of a reference type is nullable (`{Type}?`) where nullable annotations are on, as the backing field may not be set yet; a value type keeps its type. These are the same signatures as in CommunityToolkit.Mvvm, so hooks written for it compile as they are. Implementing the partial methods is optional — when no implementation exists, the C# compiler **elides the call entirely**, so the feature has zero runtime cost when unused.

**Why use this over `BeforeChangedCallback` / `AfterChangedCallback`?**

| Aspect | String-named callbacks | Partial-method hooks |
|---|---|---|
| Type-safety on parameters | ❌ — callbacks take no args | ✅ — receives the new value, or the old and the new value |
| Refactor-safe rename | ❌ — string lookup | ✅ — IDE rename works |
| Catches typos at compile time | ❌ | ✅ |
| Unused calls are free | n/a | ✅ — compiler elides |
| Inline expressions (e.g., `"DoStuff();"`) | ✅ | ❌ — must declare a method |

**Example:**

```csharp
public partial class CustomerViewModel : ViewModelBase
{
    [ObservableProperty(GeneratePartialHooks = true)]
    private string firstName = string.Empty;

    // Optional — implement only the hooks you need.
    partial void OnFirstNameChanging(string value)
    {
        // Fires before the field assignment.
    }

    partial void OnFirstNameChanged(string value)
    {
        System.Diagnostics.Debug.WriteLine($"FirstName -> {value}");
    }
}
```

**With the old value:** the common use is a child object that the view model listens to, and has to stop listening to when it is replaced:

```csharp
public partial class OrderViewModel : ViewModelBase
{
    [ObservableProperty(GeneratePartialHooks = true)]
    [NotifyPropertyChangedFor(nameof(Summary))]
    private CustomerViewModel? customer;

    public string Summary => Customer is null ? "No customer" : $"Order for {Customer.Name}";

    partial void OnCustomerChanged(CustomerViewModel? oldValue, CustomerViewModel? newValue)
    {
        if (oldValue is not null)
        {
            oldValue.PropertyChanged -= OnCustomerPropertyChanged;
        }

        if (newValue is not null)
        {
            newValue.PropertyChanged += OnCustomerPropertyChanged;
        }
    }

    private void OnCustomerPropertyChanged(object? sender, PropertyChangedEventArgs e)
        => RaisePropertyChanged(nameof(Summary));
}
```

**Composing with the string-named callbacks** (both can be used together):

```csharp
[ObservableProperty(
    GeneratePartialHooks = true,
    BeforeChangedCallback = nameof(LogIncoming),
    AfterChangedCallback = nameof(LogOutgoing))]
private string name;
```

The setter fires partial-method calls **first**, then the string-named callbacks — so partial hooks always see the change before any string-named callback runs.

### 📝 XML Documentation Comments Support

The source generator automatically preserves XML documentation comments (like `<summary>` and `<remarks>`) from your backing fields and copies them to the generated properties. This ensures your generated code maintains the same documentation as your source code. A partial property needs nothing copied: its doc comments are on its declaration, which the compiler joins with the generated implementation.

**Example with documentation comments:**

```csharp
public partial class PersonViewModel : ViewModelBase
{
    /// <summary>
    /// Gets or sets the person's first name.
    /// </summary>
    /// <remarks>
    /// The first name must be between 2 and 50 characters.
    /// </remarks>
    [ObservableProperty]
    [Required(ErrorMessage = "First name is required")]
    [MinLength(2, ErrorMessage = "First name must be at least 2 characters")]
    [MaxLength(50, ErrorMessage = "First name cannot exceed 50 characters")]
    private string firstName;
}
```

**Generated code includes the documentation:**

```csharp
public partial class PersonViewModel
{
    /// <summary>
    /// Gets or sets the person's first name.
    /// </summary>
    /// <remarks>
    /// The first name must be between 2 and 50 characters.
    /// </remarks>
    [Required(ErrorMessage = "First name is required")]
    [MinLength(2, ErrorMessage = "First name must be at least 2 characters")]
    [MaxLength(50, ErrorMessage = "First name cannot exceed 50 characters")]
    public string FirstName
    {
        get => firstName;
        set
        {
            if (firstName == value)
            {
                return;
            }

            firstName = value;
            RaisePropertyChanged(nameof(FirstName));
        }
    }
}
```

**Benefits:**

- ✅ **IntelliSense support** - Documentation appears in Visual Studio/Rider tooltips
- ✅ **API documentation** - Generated XML docs can be exported to documentation sites
- ✅ **Maintainability** - Keep documentation synchronized with implementation
- ✅ **Code clarity** - Make it clear what each property is for and how it should be used
- ✅ **Validation context** - Explain validation rules and constraints

**Best practices:**

- ✅ Document all public-facing properties that will be bound in XAML
- ✅ Use `<summary>` for a brief description
- ✅ Use `<remarks>` for additional details, validation rules, or usage notes
- ✅ Keep documentation concise and focused on the property's purpose
- ✅ Update documentation when validation attributes or business rules change

### 📚 XML documentation generation

When the backing field already carries XML doc comments, those are propagated to the generated property automatically (see the section above). For a field or partial property **without** any docs, you can opt into a default summary by setting `GenerateDocumentation = true`:

```csharp
[ObservableProperty(GenerateDocumentation = true)]
private string firstName = string.Empty;
```

**Generates:**

```csharp
/// <summary>
/// Gets or sets the FirstName.
/// </summary>
public string FirstName
{
    get => firstName;
    set { /* ... */ }
}
```

**Notes:**

- Off by default: turn it on per attribute, or for the whole assembly (below).
- When the field or partial property has its own XML doc comments, those win — `GenerateDocumentation` is a *fallback*, not a replacement.
- The default summary uses the **property** name (the partial property's name, or for a field the `PropertyName` argument or PascalCase-of-field), not the backing field name.

**Project-level default.** To flip the default for an entire assembly, add `[assembly: GenerateDocumentationDefault]` (anywhere in the project — `AssemblyInfo.cs` is conventional but not required):

```csharp
using Atc.XamlToolkit.Mvvm;

[assembly: GenerateDocumentationDefault]
```

After this, every plain `[ObservableProperty]` in the assembly emits the default summary without writing the flag on every field. Per-field `[ObservableProperty(GenerateDocumentation = false)]` still wins as an explicit opt-out for individual properties.

### 🔄 Change Tracking with `UseIsDirty`

You can enable automatic change tracking for individual properties by setting `UseIsDirty = true`. When enabled, the generated property setter will automatically set `IsDirty = true` whenever the property value changes.

```csharp
// Automatically sets IsDirty = true when the name changes
[ObservableProperty(UseIsDirty = true)]
private string name;

// Combine with other options
[ObservableProperty(
    UseIsDirty = true,
    DependentPropertyNames = [nameof(FullName)])]
private string firstName;
```

**Generated code includes IsDirty tracking:**

```csharp
public string Name
{
    get => name;
    set
    {
        if (name == value)
        {
            return;
        }

        name = value;
        RaisePropertyChanged(nameof(Name));
        IsDirty = true;  // Automatically added!
    }
}
```

`IsDirty` is set **after** `PropertyChanged` is raised for the property. A handler of that `PropertyChanged` event therefore still sees the old `IsDirty` value; listen for the change of `IsDirty` itself to react to the view model becoming dirty.

**Use cases for UseIsDirty on individual properties:**

- **Form tracking** - Know when specific fields have been modified
- **Selective tracking** - Only track changes on certain properties
- **Validation triggers** - Trigger validation when key fields change
- **Save indicators** - Show visual indicators for modified fields
- **Undo/Redo** - Track which specific properties have changed

**Example with selective tracking:**

```csharp
public partial class CustomerEditViewModel : ViewModelBase
{
    private readonly ICustomerRepository repository;

    public CustomerEditViewModel(ICustomerRepository repository)
    {
        this.repository = repository;

        // CanSave reads IsDirty. WinUI and Avalonia read CanExecute again only when the
        // command raises CanExecuteChanged, so raise it when IsDirty changes.
        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(IsDirty))
            {
                SaveAsyncCommand.RaiseCanExecuteChanged();
            }
        };
    }

    // Tracked property - important data
    [ObservableProperty(UseIsDirty = true)]
    private string email;

    // Tracked property - important data
    [ObservableProperty(UseIsDirty = true)]
    private string phoneNumber;

    // Not tracked - UI state only
    [ObservableProperty]
    private bool isExpanded;

    // Not tracked - temporary filter
    [ObservableProperty]
    private string searchText;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        await repository.UpdateAsync(new CustomerDto
        {
            Email = Email,
            PhoneNumber = PhoneNumber
        });

        IsDirty = false;  // Reset after save
    }

    private bool CanSave() => IsDirty;
}
```

**Note:** Your ViewModel must have an `IsDirty` property for this feature to work. `ViewModelBase` includes this property by default.

The generated setter sets `IsDirty` right after the field, before it raises `PropertyChanged` or `CanExecuteChanged`, so `[NotifyCanExecuteChangedFor(nameof(SaveCommand))]` on a `UseIsDirty` field refreshes `CanSave` with the new value. Listening for the change of `IsDirty` itself, as above, also works. Up to version 4.2.0 the setter set `IsDirty` last, and `CanSave` read the old value.

### ✅ Inline Validation with `[NotifyDataErrorInfo]`

`[NotifyDataErrorInfo]` is a **companion attribute** for `[ObservableProperty]`, on the same field or partial property, or [on the class](#on-the-class); on a member without `[ObservableProperty]` it has no effect and is reported as `AtcXamlToolkit0032`, as are `[NotifyPropertyChangedFor]` and `[NotifyCanExecuteChangedFor]` there. When present, the generator emits a call to `ValidateProperty(value, nameof(PropertyName))` inside the setter, **right after the field assignment and before `RaisePropertyChanged` fires**. The result: any listener that reacts to the property-changed event sees `HasErrors` already updated.

```csharp
using System.ComponentModel.DataAnnotations;
using Atc.XamlToolkit.Mvvm;

public partial class CustomerViewModel : ViewModelBase
{
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "First name is required")]
    [MinLength(2, ErrorMessage = "First name must be at least 2 characters long")]
    private string firstName = string.Empty;
}
```

**Generated setter:**

```csharp
public string FirstName
{
    get => firstName;
    set
    {
        if (firstName == value)
        {
            return;
        }

        firstName = value;
        ValidateProperty(value, nameof(FirstName));
        RaisePropertyChanged(nameof(FirstName));
    }
}
```

**Inheritance requirement.** The class must transitively derive from `ObservableValidator` — typically through `ViewModelBase`, but any direct `ObservableValidator` subclass works. If the requirement isn't met, the generator surfaces diagnostic [`AtcXamlToolkit0009`](Readme.md#diagnostics) instead of producing code that fails to compile.

**No `InitializeValidation()` call required.** The validation metadata cache lazy-builds on the first call to `ValidateProperty`. You only need to call `InitializeValidation()` when you want auto-validation on every `PropertyChanged` event (regardless of `[NotifyDataErrorInfo]`) or to validate everything at construction time.

**Combining with `InitializeValidation(validateOnPropertyChanged: true)`.** Supported, but each setter validates twice (once inline from `[NotifyDataErrorInfo]`, once from the `PropertyChanged` handler). The behaviour is correct; the cost is negligible (cached metadata lookup). Pick one or the other if you prefer minimal work per setter.

**Why the inline call.** Without `[NotifyDataErrorInfo]`, code that listens to `PropertyChanged` and immediately reads `HasErrors` may see *stale* error state — the validator hasn't seen the new value yet. With `[NotifyDataErrorInfo]`, the validation runs *before* the change notification, so listeners always see the post-change error state.

#### On the class

On a class, `[NotifyDataErrorInfo]` validates every `[ObservableProperty]` field or partial property of the class, and of the classes derived from it, that has a validation attribute (one derived from `ValidationAttribute`, your own included):

```csharp
using System.ComponentModel.DataAnnotations;
using Atc.XamlToolkit.Mvvm;

[NotifyDataErrorInfo]
public partial class SignUpViewModel : ViewModelBase
{
    [ObservableProperty]
    [Required]
    [EmailAddress]
    private string email = string.Empty;   // validates

    [ObservableProperty]
    [Required]
    [MinLength(8)]
    public partial string Password { get; set; }   // validates

    [ObservableProperty]
    private string notes = string.Empty;   // has no validation attribute: does not validate
}
```

- **A member without a validation attribute is left out.** It has nothing to check, and `ValidateProperty` would clear the errors your code set on it with `AddError`, for example from a server check. `[NotifyDataErrorInfo]` on such a member still validates it, as before.
- **Derived classes.** The attribute on a base class, also one in another assembly, applies to the members of every class derived from it. A base class that has the attribute and no generated member need not be `partial`.
- **Compared with `InitializeValidation(validateOnPropertyChanged: true)`.** For its `[ObservableProperty]` members, the attribute on the class runs the same check, but in the setter, before `PropertyChanged`. A hand-written property with a validation attribute is not covered by it.
- **A class that cannot validate.** On a class that does not derive from `ObservableValidator`, the attribute is [`AtcXamlToolkit0009`](Readme.md#diagnostics) at the attribute, and no setter validates.
- **DTO view models.** In an `[ObservableDtoViewModel]` class, the attribute applies to its own `[ObservableProperty]` members; the properties it wraps validate with `EnableValidationOnPropertyChanged`.

### 🌍 Texts that follow the culture with `[NotifyOnCultureChange]`

`[NotifyOnCultureChange]` marks a property whose value depends on the culture. When the app calls `CultureChange.NotifyChanged()` after a language or format switch, the property is raised, in every view model that is alive. The wiring in the app is shown in [Texts that follow a language switch](../Mvvm/Readme.md#-texts-that-follow-a-language-switch).

| On | What is raised |
|----|----------------|
| An `[ObservableProperty]` field | The generated property (its `PropertyName` when set) |
| An `[ObservableProperty]` partial property | That property |
| A property declared in the class (a getter, or a `[ComputedProperty]`) | That property |
| The class | Nothing more: the class follows the culture, so its `OnCultureChanged()` runs |

The class gets a `partial void OnCultureChanged()` declaration. Implement it to make again the texts the view model keeps in fields; it is optional. For

```csharp
public partial class CustomerViewModel : ViewModelBase
{
    [NotifyOnCultureChange]
    public string Title => Resources.Customer_Title;
}
```

the generator writes

```csharp
public partial class CustomerViewModel : global::Atc.XamlToolkit.Mvvm.ICultureChangeListener
{
    partial void OnCultureChanged();

    void global::Atc.XamlToolkit.Mvvm.ICultureChangeListener.RefreshCultureDependentState()
        => RefreshCultureDependentStateCore();

    void global::Atc.XamlToolkit.Mvvm.ICultureChangeListener.RaiseCultureDependentProperties()
        => RaiseCultureDependentPropertiesCore();

    protected virtual void RefreshCultureDependentStateCore()
        => OnCultureChanged();

    protected virtual void RaiseCultureDependentPropertiesCore()
    {
        RaisePropertyChanged(nameof(Title));
    }
}
```

- **Two phases.** `NotifyChanged()` first runs the hooks of every registered view model, then raises the marked properties of every one of them. No marked property is raised before every hook has run, so a getter can read a text another view model makes in its hook. (A hook that sets an `[ObservableProperty]` raises that property at once, as any setter does.)
- **Base class first.** A class derived from one that follows the culture overrides the two methods and calls the base class first, in both phases. In a sealed class the methods are private.
- **Registration.** A class derived from `ObservableObject` registers in `ObservableObject`'s constructor. A class with `[INotifyPropertyChanged]` registers when its `PropertyChanged` event gets its first subscriber: its event gets `add` and `remove` accessors, and it runs its hooks once at that moment when the culture changed after it was created. The registry holds the view models weakly.
- **Errors.** A hook or a property that throws does not stop the others. When all have run, one exception is rethrown; several are thrown as an `AggregateException`.
- **Diagnostics.** The attribute on a field without `[ObservableProperty]`, a static member, a property without a getter or an indexer is reported as `AtcXamlToolkit0022`. A class that cannot follow the culture is reported as `AtcXamlToolkit0023`, and gets no culture code: one that neither derives from `ObservableObject` nor has `[INotifyPropertyChanged]`, an `[ObservableDtoViewModel]` class, a class whose `PropertyChanged` comes from an `[INotifyPropertyChanged]` base class that does not follow the culture (put the class attribute on that base class), and a class whose base class implements `ICultureChangeListener` by hand. A class that is not `partial` is reported as `AtcXamlToolkit0002`.

## ⚡ Attributes for `RelayCommand` Source-Generation

The `RelayCommand` attribute generates `IRelayCommand` properties, eliminating manual command setup. The commands are those of the platform package, or in a library without one, the portable commands of the core package: see [View models in a library without a platform package](../Command/Readme.md#view-models-in-a-library-without-a-platform-package).

**RelayCommand options:**

- `CommandName` (the constructor argument, `[RelayCommand("MySave")]`) for customization. See [Generated command names](#-generated-command-names).
- `CanExecute` a `bool` property or field, or a method that returns `bool`, to control when the command is executable. The method takes what the command passes: its parameters (or types they convert to, such as `long` for an `int` parameter), its `ParameterValue(s)`, or no parameters at all. It can be a member the generators add: the property of an `[ObservableProperty]`, or a property or method of the DTO an `[ObservableDtoViewModel]` wraps. A member of a base class must be one the class can use: a `CanExecute` that names only private members of base classes is reported as `AtcXamlToolkit0013` and the command is generated without it. A name of anything else (no member, a `bool?` property, a method that returns `int` or takes other parameters) is the error `AtcXamlToolkit0034` at the argument, and the command is generated without `CanExecute`, instead of an error in the generated file. The toolkit's generators do not see what other source generators add, so for such a member name one declared by hand that reads it.
- `InvertCanExecute` negates `CanExecute`: with `CanExecute = nameof(IsConnected), InvertCanExecute = true` the generated command gets `() => !IsConnected`, so it can run while `IsConnected` is `false`. Without a `CanExecute` it has no effect, and is reported as `AtcXamlToolkit0013`.
- `ParameterValue` or `ParameterValues` for 1 or many parameter values. The values fill the method's parameters, in order; a `CancellationToken` parameter after them is still passed, so a method with one needs a value for each parameter before it. Each parameter without a default value needs a value, and each value must convert to the type of its parameter, as the generated code writes it: `ParameterValue = (byte)1` is the constant `1`, which a `sbyte` parameter takes. Values that do not fit are the error `AtcXamlToolkit0035` at the argument, and the command is generated as if they were not given.

**The method:** it can take parameters, and a `CancellationToken` as its last parameter. A generic method, a method with a `ref`, `out` or `in` parameter, and a method whose `CancellationToken` parameter is not the last, or that has more than one, cannot be called by a command: the generator reports `AtcXamlToolkit0016` and generates no command for it. An `async void` method gets a synchronous command, which cannot await it, see its exceptions or set `IsExecuting`: `AtcXamlToolkit0037` warns, and the fix is to return `Task`.
- `GenerateDocumentation` emits a default `/// <summary>Gets the {CommandName}.</summary>` block above the generated command property (and matching summaries on the cancel command property and `Cancel{Name}()` method when `SupportsCancellation = true`). Off by default. Honors the same `[assembly: GenerateDocumentationDefault]` opt-in as `[ObservableProperty]` — set the assembly attribute and every plain `[RelayCommand]` gets its docs without per-attribute flags. Per-attribute `GenerateDocumentation = false` always wins as an explicit opt-out.
- XML doc comments on the method are copied to the generated command property and take precedence over `GenerateDocumentation`. Method-only elements (`<param>`, `<typeparam>`, `<returns>`) are left out, since they don't apply to a property.
- When any command in the class is documented (copied docs or `GenerateDocumentation`), the generated `DisposeCommands()` method also gets a summary, so it doesn't trigger CS1591.

### 🛠 Quick Start Tips for RelayCommands

```csharp
// Generates a RelayCommand named "SaveCommand"
[RelayCommand()]
public void Save();

// Generates a RelayCommand named "MySaveCommand"
[RelayCommand("MySave")]
public void Save();
```

### 🔤 Generated command names

The name of the generated command property comes from the method:

- The name is the method name, or the name given in `[RelayCommand("Name")]`, with the first letter in upper case.
- A `Handler` suffix is removed: `SaveHandler` gives `SaveCommand`.
- `Command` is added, unless the name already ends with `Command`.
- `Async` is kept: `LoadAsync` gives `LoadAsyncCommand`. To get `LoadCommand`, write `[RelayCommand("Load")]`.
- If the result is the method name itself, `X` is added, because a property and a method cannot have the same name: `RunCommand` gives `RunCommandX`.
- With `SupportsCancellation = true`, the cancel command is `{Name}CancelCommand` and the cancel method is `Cancel{Name}()`, where `{Name}` is the command name without its `Command` suffix. The cancel command is the async command's own `CancelCommand`: it can execute only while a run can be cancelled (`CanBeCanceled`). A `Command` inside the name stays: `SendCommandsAsync` gives `SendCommandsAsyncCancelCommand` and `CancelSendCommandsAsync()`.

| Method | Attribute | Command | Cancel command | Cancel method |
|---|---|---|---|---|
| `Save()` | `[RelayCommand]` | `SaveCommand` | — | — |
| `SaveHandler()` | `[RelayCommand]` | `SaveCommand` | — | — |
| `LoadAsync(CancellationToken)` | `[RelayCommand(SupportsCancellation = true)]` | `LoadAsyncCommand` | `LoadAsyncCancelCommand` | `CancelLoadAsync()` |
| `LoadAsync(CancellationToken)` | `[RelayCommand("Load", SupportsCancellation = true)]` | `LoadCommand` | `LoadCancelCommand` | `CancelLoad()` |
| `RunCommand()` | `[RelayCommand]` | `RunCommandX` | — | — |

A name that gives no C# identifier, such as `[RelayCommand("Save item")]`, is not used: the command is named after the method, and the error `AtcXamlToolkit0036` points at the name. So does a name the class already has: when the class declares a member named like the command, no command is generated; when it declares one named like the cancel command, or one named like the cancel method that is not an overload of it (a method with parameters or type parameters is), the command is generated without cancellation. The generated backing fields (`saveCommand`) and the adapters of `ValueTask` methods (`SaveAsTask`) are private, so where the class has a member of that name, or can use one of a base class, they get a number instead (`saveCommand2`).

A base class can have a member with the name of the command, its cancel command or its cancel method: one it declares, or one a `[RelayCommand]` of its own generates, in the same project or in a referenced assembly. The generated member is then declared with `new`, and the warning `AtcXamlToolkit0038` points at the attribute: a binding to the class finds the new member, but code that uses the base class gets the base class's one. Two cases generate no command at all, with the same warning:

- The method overrides a method whose `[RelayCommand]` makes a command of the same name. That command calls the method, so the override runs; a second command would split `IsExecuting` and `CanExecute` between two instances. Remove `[RelayCommand]` from the override.
- The base class's member is abstract. A generated member cannot implement it, so implement it by hand.

### 🏷️ Commands with CanExecute Logic

```csharp
// Generates a RelayCommand that takes a string parameter
[RelayCommand()]
public void Save(string text);

// Generates a RelayCommand with CanExecute function
[RelayCommand(CanExecute = nameof(CanSave))]
public void Save();

// Generates a RelayCommand that can execute only while IsConnected is false: () => !IsConnected
[RelayCommand(CanExecute = nameof(IsConnected), InvertCanExecute = true)]
public void Connect();
```

**Note:**

- The `RelayCommand` attribute generates an `IRelayCommand` property linked to the annotated method.
- `CanExecute` logic can be specified to control when the command is executable. `InvertCanExecute = true` negates it.
- The generator does not look inside `CanExecute`. A button reads it again only when the command raises `CanExecuteChanged`: put `[NotifyCanExecuteChangedFor(nameof(SaveCommand))]` or `DependentCommandNames` on the fields it reads, or call `SaveCommand.RaiseCanExecuteChanged()`. WinUI and Avalonia do not re-read it by themselves. See [When `CanExecute` is re-read](../Command/Readme.md#when-canexecute-is-re-read).

### 🔄 Asynchronous Commands

```csharp
// Generates an asynchronous RelayCommand
[RelayCommand()]
public Task Save();

// Generates an asynchronous RelayCommand with async keyword
[RelayCommand()]
public async Task Save();

// Generates an asynchronous RelayCommand named "MySaveCommand"
[RelayCommand("MySave")]
public Task Save();

// Generates an asynchronous RelayCommand named "MySaveCommand" with async keyword
[RelayCommand("MySave")]
public async Task Save();

// Generates an asynchronous RelayCommand that takes a string parameter
[RelayCommand()]
public Task Save(string text);

// Generates an asynchronous RelayCommand with async keyword and string parameter
[RelayCommand()]
public async Task Save(string text);

// Generates an asynchronous RelayCommand with CanExecute function
[RelayCommand(CanExecute = nameof(CanSave))]
public Task Save();

// Generates an asynchronous RelayCommand with async keyword and CanExecute function
[RelayCommand(CanExecute = nameof(CanSave))]
public async Task Save();
```

A command is asynchronous when its method returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` of `System.Threading.Tasks`; a type of your own with one of those names does not make it asynchronous. A command that is not asynchronous ignores any value its method returns.

### 🔁 Commands with Multi-Parameter

```csharp
// Generates multi asynchronous RelayCommand with async keyword with multiple parameters
[RelayCommand("MyTestLeft", ParameterValues = [LeftTopRightBottomType.Left, 1])]
[RelayCommand("MyTestTop", ParameterValues = [LeftTopRightBottomType.Top, 1])]
[RelayCommand("MyTestRight", ParameterValues = [LeftTopRightBottomType.Right, 1])]
[RelayCommand("MyTestBottom", ParameterValues = [LeftTopRightBottomType.Bottom, 1])]
public Task TestDirection(LeftTopRightBottomType leftTopRightBottomType, int steps)

// Generates multi asynchronous RelayCommand with async keyword and CanExecute function with multiple parameters
[RelayCommand("MyTestLeft", CanExecute = nameof(CanTestDirection), ParameterValues = [LeftTopRightBottomType.Left, 1])]
[RelayCommand("MyTestTop", CanExecute = nameof(CanTestDirection), ParameterValues = [LeftTopRightBottomType.Top, 1])]
[RelayCommand("MyTestRight", CanExecute = nameof(CanTestDirection), ParameterValues = [LeftTopRightBottomType.Right, 1])]
[RelayCommand("MyTestBottom", CanExecute = nameof(CanTestDirection), ParameterValues = [LeftTopRightBottomType.Bottom, 1])]
public Task TestDirection(LeftTopRightBottomType leftTopRightBottomType, int steps)
```

### 🔀 Commands executed on a background thread

```csharp
// Generates an RelayCommand with and CanExecute function and will be executed on a background thread
[RelayCommand(CanExecute = nameof(CanSave), ExecuteOnBackgroundThread = true)]
public void Save();

// Generates an asynchronous RelayCommand with async keyword and CanExecute function and will be executed on a background thread
[RelayCommand(CanExecute = nameof(CanSave), ExecuteOnBackgroundThread = true)]
public async Task Save();
```

### 🛑 Commands with Cancellation Support

The `SupportsCancellation` property enables automatic cancellation token support for asynchronous commands, allowing users to cancel long-running operations.

**Key features:**

- ✅ **Automatic Cancel method generation** - Generates a `Cancel{Name}()` method and a `{Name}CancelCommand` for each cancellable command (see [Generated command names](#-generated-command-names))
- ✅ **Automatic DisposeCommands() generation** - Generates a helper method to dispose all async commands
- ✅ **Works with or without CancellationToken parameter** - Adapts based on your method signature
- ✅ **Combines with other features** - Works with `CanExecute`, `ExecuteOnBackgroundThread`, and `AutoSetIsBusy`

Only a method that returns a `Task` or `ValueTask` can be cancelled. On any other method `SupportsCancellation` has no effect: the generator reports `AtcXamlToolkit0013` and generates the command without it.

**Basic usage with CancellationToken parameter:**

```csharp
// Method has CancellationToken parameter - passed directly to command
[RelayCommand(SupportsCancellation = true)]
private async Task ProcessAsync(CancellationToken cancellationToken)
{
    await Task.Delay(1000, cancellationToken);
}

// Generated code:
// - ProcessAsyncCommand (IRelayCommandAsync)
// - ProcessAsyncCancelCommand (IRelayCommand)
// - CancelProcessAsync() method
```

Without `SupportsCancellation = true`, the generated command calls the method with `CancellationToken.None`, and there is no cancel command or cancel method. The info diagnostic `AtcXamlToolkit0027` points this out at the attribute.

**Usage without CancellationToken parameter:**

```csharp
// Method doesn't have CancellationToken - wrapper lambda generated
[RelayCommand(SupportsCancellation = true)]
private async Task ProcessAsync()
{
    await Task.Delay(1000);
}

// Generated: ProcessAsyncCommand => new RelayCommandAsync(async (ct) => await ProcessAsync());
// Also generated: CancelProcessAsync() method
```

**With generic parameter:**

```csharp
[RelayCommand(SupportsCancellation = true)]
private async Task SearchAsync(string query, CancellationToken cancellationToken)
{
    await Task.Delay(1000, cancellationToken);
}

// Generated: SearchAsyncCommand (IRelayCommandAsync<string>)
// Also generated: CancelSearchAsync() method
```

**Combining with CanExecute:**

```csharp
[RelayCommand(CanExecute = nameof(CanProcess), SupportsCancellation = true)]
private async Task ProcessAsync(CancellationToken cancellationToken)
{
    await Task.Delay(1000, cancellationToken);
}

private bool CanProcess() => !string.IsNullOrEmpty(InputData);

// Generated command with both CanExecute and cancellation support
```

**Combining with ExecuteOnBackgroundThread:**

```csharp
[RelayCommand(ExecuteOnBackgroundThread = true, SupportsCancellation = true)]
private async Task ProcessAsync(CancellationToken cancellationToken)
{
    await Task.Delay(1000, cancellationToken);
}

// Generated: ProcessAsyncCommand with background thread execution and cancellation
```

**Using the generated Cancel method:**

```xml
<StackPanel>
    <Button Content="Start Process" Command="{Binding ProcessAsyncCommand}" />
    <Button Content="Cancel" Click="CancelButton_Click" />
</StackPanel>
```

```csharp
private void CancelButton_Click(object sender, RoutedEventArgs e)
{
    viewModel.CancelProcessAsync();
}
```

**Best practices:**

- ✅ Use `SupportsCancellation = true` for long-running operations
- ✅ Always pass the `CancellationToken` to async operations inside your method
- ✅ Provide a Cancel button in your UI for better user experience
- ✅ Handle `OperationCanceledException` gracefully if needed
- ✅ Call `DisposeCommands()` from your ViewModel's `Dispose()` method to clean up resources

📖 For detailed information about cancellation token support, see the [Async Command Cancellation](../Command/AsyncCommandCancellation.md) guide.

### 🧹 DisposeCommands() Helper Method

When using async commands (those returning `Task`), the source generator automatically creates a `DisposeCommands()` helper method that disposes all async commands. This provides a clean and consistent way to manage command lifecycle.

**Key features:**

- ✅ **Automatically generated** - Created when at least one async command is present
- ✅ **Disposes all async commands** - Calls `Dispose()` on every async command (both with and without cancellation support)
- ✅ **Clean API** - No casting required: `command.Dispose()` instead of `(command as IDisposable)?.Dispose()`
- ✅ **Automatically updated** - Adding/removing async commands updates the method automatically

**Basic usage:**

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
        DisposeCommands(); // Automatically disposes LoadAsyncCommand
    }
}
```

**Generated code:**

```csharp
public partial class MyViewModel
{
    private IRelayCommandAsync? loadAsyncCommand;

    public IRelayCommandAsync LoadAsyncCommand => loadAsyncCommand ??= new RelayCommandAsync(/*...*/);

    public virtual void DisposeCommands()
    {
        LoadAsyncCommand.Dispose();
    }
}
```

With `SupportsCancellation = true` the generator also adds `LoadAsyncCancelCommand` and `CancelLoadAsync()`.

**Multiple commands example:**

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
        DisposeCommands(); // Disposes all three async commands
    }
}
```

**Generated `DisposeCommands()` method:**

```csharp
public virtual void DisposeCommands()
{
    LoadUsersAsyncCommand.Dispose();
    LoadOrdersAsyncCommand.Dispose();
    LoadReportsAsyncCommand.Dispose();
}
```

**In a derived view model:**

`DisposeCommands()` is `virtual`, or `public void` in a sealed class. A view model whose base class has one overrides it and calls it, so disposing through the base class disposes the commands of both:

```csharp
public partial class EditorViewModelBase : ViewModelBase
{
    [RelayCommand]
    private Task LoadAsync() => Task.CompletedTask;
}

public sealed partial class DocumentViewModel : EditorViewModelBase
{
    [RelayCommand]
    private Task ExportAsync() => Task.CompletedTask;
}
```

Generated for `DocumentViewModel`:

```csharp
public override void DisposeCommands()
{
    ExportAsyncCommand.Dispose();
    base.DisposeCommands();
}
```

- The base class can be in the same project or in a referenced assembly, and can declare its `DisposeCommands()` by hand. The override has the accessibility of the method it overrides.
- A base class's `DisposeCommands()` that cannot be overridden, such as one generated by a toolkit version before 5, is hidden with `new` and still called. The generated one is then `new virtual`, so classes derived from this one override it. Called through that base class, it does not dispose the commands of the derived class.
- A class that declares a `DisposeCommands()` without parameters, or another member of that name, gets none generated: its own disposes the commands. An overload with parameters does not count.

**Why dispose commands?**

All async commands (`IRelayCommandAsync` and `IRelayCommandAsync<T>`) implement `IDisposable` and use a `CancellationTokenSource` internally. While the source is created and disposed for each execution, properly disposing the command ensures:

- ✅ Any pending cancellation tokens are properly cleaned up
- ✅ Resources are released when the ViewModel is no longer needed
- ✅ Consistent disposal pattern across your application
- ✅ Better memory management in long-running applications

**Note:** The `DisposeCommands()` method is automatically generated when your ViewModel has at least one async command (those returning `Task`). All async commands implement `IDisposable` and are included in the disposal method, regardless of whether they support cancellation or not. Synchronous commands (non-async) are not included as they don't require disposal.

### ♿ Commands with auto set on IsBusy

The `AutoSetIsBusy` property automatically manages the `IsBusy` property during command execution, providing visual feedback to users.

**Basic usage:**

```csharp
// Generates an RelayCommand and toggles IsBusy around a synchronous command execution
[RelayCommand(CanExecute = nameof(CanSave), AutoSetIsBusy = true)]
public void Save();

// Generates an RelayCommand and toggles IsBusy around a synchronous, background‑thread command execution
[RelayCommand(CanExecute = nameof(CanSave), ExecuteOnBackgroundThread = true, AutoSetIsBusy = true)]
public void Save();

// Generates an asynchronous RelayCommand and toggles IsBusy around an asynchronous command execution
[RelayCommand(CanExecute = nameof(CanSave), AutoSetIsBusy = true)]
public async Task Save();

// Generates an asynchronous RelayCommand and toggles IsBusy around an asynchronous, background‑thread command execution
[RelayCommand(CanExecute = nameof(CanSave), ExecuteOnBackgroundThread = true, AutoSetIsBusy = true)]
public async Task Save();
```

The generated code sets an `IsBusy` property of the class. `ViewModelBase` has one. In another class, such as an `ObservableObject` view model or a behavior, declare one with a setter, or generate one with `[ObservableProperty] private bool isBusy;` (`[DependencyProperty]` or `[StyledProperty]` in a control). Without one the command is generated without the `IsBusy` code, and `AtcXamlToolkit0013` is reported at `AutoSetIsBusy = true`.

### 🔥 Combining AutoSetIsBusy with SupportsCancellation

The most powerful feature combination is `AutoSetIsBusy + SupportsCancellation`, which provides:

- ✅ **Automatic IsBusy management** - Sets `IsBusy = true` during execution, `false` when complete
- ✅ **Thread-safe UI updates** - Uses `Dispatcher.InvokeAsyncIfRequired()` ([dispatcher extensions](../Threading/Readme.md#-dispatcher-extensions)) for cross-thread property updates. In a library without a platform package `IsBusy` is set on the thread the command started on: see [View models in a library without a platform package](../Command/Readme.md#view-models-in-a-library-without-a-platform-package)
- ✅ **Cancel command property** - Generates `{CommandName}CancelCommand` for easy XAML binding, enabled only while a run can be cancelled
- ✅ **Cancel method** - Generates `Cancel{CommandName}()` method for programmatic cancellation
- ✅ **Proper exception handling** - `OperationCanceledException` is caught and handled silently

#### Example 1: Download with Progress and Cancellation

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

    // Generated:
    // - DownloadAsyncCommand (IRelayCommandAsync) with AutoSetIsBusy wrapper
    // - DownloadAsyncCancelCommand (IRelayCommand) for easy binding
    // - CancelDownloadAsync() method
}
```

**XAML binding:**

```xml
<StackPanel>
    <Button Content="Start Download" Command="{Binding DownloadAsyncCommand}" />
    <Button Content="Cancel" Command="{Binding DownloadAsyncCancelCommand}" />

    <TextBlock Text="{Binding StatusMessage}" Margin="0,10,0,0" />
    <ProgressBar Value="{Binding Progress}" Maximum="100" />

    <TextBlock Text="Processing..."
               Visibility="{Binding IsBusy, Converter={x:Static atcToolkitValueConverters:BoolToVisibilityVisibleValueConverter.Instance}}" />
</StackPanel>
```

`BoolToVisibilityVisibleValueConverter` is one of the toolkit's value converters; the `atcToolkitValueConverters` XML namespace is declared as shown in [Value Converters](../ValueConverters/Readme.md). WinUI has no `x:Static`: declare the converter as a resource there, for example `<atcToolkitValueConverters:BoolToVisibilityVisibleValueConverter x:Key="BoolToVisibilityVisibleValueConverter" />` in `App.xaml`. Avalonia has no `Visibility`: bind `IsVisible` to the bool, with no converter.

#### Example 2: Search with Parameters and Cancellation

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

            await Task.Delay(2000, cancellationToken);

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

    // Generated:
    // - SearchAsyncCommand (IRelayCommandAsync<string>)
    // - SearchAsyncCancelCommand (IRelayCommand)
    // - CancelSearchAsync() method
}
```

**XAML binding with parameters:**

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

#### Example 3: Full Combination - CanExecute + AutoSetIsBusy + SupportsCancellation

All three features work together seamlessly:

```csharp
public partial class DataProcessingViewModel : ViewModelBase
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ProcessAsyncCommand))]
    private bool hasData;

    [ObservableProperty]
    private string statusMessage = "Ready";

    [RelayCommand(
        CanExecute = nameof(CanProcess),
        AutoSetIsBusy = true,
        SupportsCancellation = true)]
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

    // Generated:
    // - ProcessAsyncCommand (IRelayCommandAsync<string>) with CanExecute and AutoSetIsBusy
    // - ProcessAsyncCancelCommand (IRelayCommand)
    // - CancelProcessAsync() method
}
```

#### What Gets Generated?

For a command with `AutoSetIsBusy = true, SupportsCancellation = true`:

**Input:**
```csharp
[RelayCommand(AutoSetIsBusy = true, SupportsCancellation = true)]
private async Task ProcessAsync(CancellationToken cancellationToken)
{
    await Task.Delay(1000, cancellationToken);
}
```

**Generated output:**
```csharp
private IRelayCommandAsync? processAsyncCommand;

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
            await ProcessAsync(cancellationToken).ConfigureAwait(false);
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

public IRelayCommand ProcessAsyncCancelCommand => ProcessAsyncCommand.CancelCommand;

public void CancelProcessAsync()
{
    ProcessAsyncCommand.Cancel();
}
```

**Key Benefits:**

- ✅ **Single attribute** - No manual command creation, IsBusy management, or cancel method
- ✅ **Type-safe** - Compiler-verified command parameters and cancellation token
- ✅ **Thread-safe** - Dispatcher marshalling for UI property updates
- ✅ **Testable** - Can call methods directly or through commands in unit tests
- ✅ **XAML-friendly** - Cancel command property for easy button binding

📖 For more detailed information and advanced scenarios, see the [Async Command Cancellation](../Command/AsyncCommandCancellation.md) guide.

---

## 📊 Binding to IsExecuting Property

All async commands generated with `[RelayCommand]` expose an `IsExecuting` property that indicates whether the command is currently executing. This property automatically implements `INotifyPropertyChanged` and updates the UI in real-time across all platforms (WPF, WinUI, Avalonia).

### Basic Usage (WPF/Avalonia)

```xml
<!-- WPF / Avalonia - uses {Binding} -->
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

### WinUI Usage with x:Bind

WinUI requires `x:Bind` for compiled bindings. The source generator automatically handles the complexity of nested property path bindings (not for commands generated in a view-model library without a platform package: see [View models in a library without a platform package](../Command/Readme.md#view-models-in-a-library-without-a-platform-package)):

```xml
<!-- WinUI - uses {x:Bind} -->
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

### ViewModel Example

```csharp
public partial class MyViewModel : ViewModelBase
{
    [RelayCommand(SupportsCancellation = true)]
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
}
```

### Show/Hide Cancel Button Based on Execution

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

### How It Works

**WPF & Avalonia:**
- Standard `{Binding}` automatically subscribes to `INotifyPropertyChanged` on intermediate objects
- When `IsExecuting` changes, the UI updates automatically
- No special handling required

**WinUI:**
- `x:Bind` compiled bindings only subscribe to PropertyChanged on the root ViewModel
- The source generator creates full command properties (not expression-bodied) that wire up PropertyChanged subscriptions
- When `IsExecuting` changes on the command, the ViewModel raises PropertyChanged for the command property name
- This triggers x:Bind to re-evaluate the entire property path `ViewModel.DoStuffAsyncCommand.IsExecuting`
- PropertyChanged events are automatically marshaled to the UI thread using `DispatcherQueue.TryEnqueue()`

**Generated code for WinUI:**

```csharp
public IRelayCommandAsync DoStuffAsyncCommand
{
    get
    {
        if (doStuffAsyncCommand == null)
        {
            doStuffAsyncCommand = new RelayCommandAsync(...);

            // Wire up PropertyChanged for x:Bind
            if (doStuffAsyncCommand is INotifyPropertyChanged inpc)
            {
                inpc.PropertyChanged += (s, e) =>
                {
                    if (e.PropertyName == "IsExecuting")
                    {
                        OnPropertyChanged(nameof(DoStuffAsyncCommand));
                    }
                };
            }
        }
        return doStuffAsyncCommand;
    }
}
```

This ensures consistent `IsExecuting` binding behavior across all XAML platforms while optimizing for each platform's binding system.

📖 For more examples and platform-specific details, see the [Async Command Cancellation](../Command/AsyncCommandCancellation.md#binding-to-isexecuting-property) guide.

---

## 🎁 Wrapping DTOs with `ObservableDtoViewModel`

The `ObservableDtoViewModel` attribute generates ViewModels that wrap Data Transfer Objects (DTOs) or POCOs, automatically creating properties that forward to the underlying DTO while implementing `INotifyPropertyChanged`.

This is particularly useful when you want to:

- Wrap API response objects with change notification support
- Add ViewModel functionality to existing data models
- Create editable views of immutable data structures
- Track changes in your ViewModels with automatic `IsDirty` support

### 🛠 Quick Start: Wrapping a DTO

Given a simple DTO class or record:

```csharp
// Using a class
public class Person
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public int? Age { get; set; }
}

// Or using a record
public record Person(
    string? FirstName,
    string? LastName,
    int? Age);
```

You can create a ViewModel wrapper with just an attribute:

```csharp
[ObservableDtoViewModel(typeof(Person))]
public partial class PersonViewModel : ViewModelBase
{
}
```

### ✨ Generated Code

The source generator automatically creates:

```csharp
public partial class PersonViewModel
{
    private readonly Person dto;

    public PersonViewModel(Person dto)
    {
        this.dto = dto;
    }

    public Person InnerModel => dto;

    public string? FirstName
    {
        get => dto.FirstName;
        set
        {
            if (dto.FirstName == value)
            {
                return;
            }

            dto.FirstName = value;
            RaisePropertyChanged(nameof(FirstName));
        }
    }

    public string? LastName
    {
        get => dto.LastName;
        set
        {
            if (dto.LastName == value)
            {
                return;
            }

            dto.LastName = value;
            RaisePropertyChanged(nameof(LastName));
        }
    }

    public int? Age
    {
        get => dto.Age;
        set
        {
            if (dto.Age == value)
            {
                return;
            }

            dto.Age = value;
            RaisePropertyChanged(nameof(Age));
        }
    }

    public override string ToString()
        => $"{nameof(FirstName)}: {FirstName}, {nameof(LastName)}: {LastName}, {nameof(Age)}: {Age}";
}
```

### 🔍 How It Works

- All public properties with a setter from the DTO are wrapped
- Each property getter returns the value from the underlying DTO
- Each property setter updates the DTO and raises `PropertyChanged`
- The DTO is injected through the constructor
- An `InnerModel` property provides access to the underlying DTO instance
- Nullable annotations are preserved
- **Supports both classes and records** – works seamlessly with modern C# record types

### 🐆 Record Support with Immutability

When wrapping C# records, the generator intelligently handles immutability using `with` expressions for primary constructor parameters:

```csharp
// Record with primary constructor parameters
public record Person(
    string? FirstName,
    string? LastName)
{
    // Regular property (mutable)
    public int? Age { get; set; }
}

[ObservableDtoViewModel(typeof(Person))]
public partial class PersonViewModel : ViewModelBase
{
}
```

**Generated code for records:**

```csharp
public partial class PersonViewModel
{
    private Person dto;  // Note: NOT readonly for records with primary constructor parameters

    public PersonViewModel(Person dto)
    {
        this.dto = dto;
    }

    // Primary constructor parameter: uses 'with' expression
    public string? FirstName
    {
        get => dto.FirstName;
        set
        {
            if (dto.FirstName == value) return;
            dto = dto with { FirstName = value };  // Immutable update
            RaisePropertyChanged(nameof(FirstName));
        }
    }

    // Primary constructor parameter: uses 'with' expression
    public string? LastName
    {
        get => dto.LastName;
        set
        {
            if (dto.LastName == value) return;
            dto = dto with { LastName = value };  // Immutable update
            RaisePropertyChanged(nameof(LastName));
        }
    }

    // Regular property: uses direct assignment
    public int? Age
    {
        get => dto.Age;
        set
        {
            if (dto.Age == value) return;
            dto.Age = value;  // Direct assignment
            RaisePropertyChanged(nameof(Age));
        }
    }
}
```

**Key differences for records:**

- **Primary constructor parameters** are immutable, so the generator uses `with` expressions to create a new record instance
- **Regular properties** on records can be mutated directly, so they use standard assignment
- The `dto` field is **not readonly** when the record has primary constructor parameters, allowing reassignment with `with` expressions
- The `dto` field **is readonly** for regular classes or records with only regular properties
- The `dto` field is **never readonly** for a struct or a record struct, so that its setters change the view model's copy
- A record from another project or a NuGet package (a Contracts project, say) gets the same view model as a record in the view model's own project

### 🖨️ ToString Generation

The generator automatically creates a `ToString()` override based on the DTO's implementation:

**When the DTO has a custom ToString:**

```csharp
public class Person
{
    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    public override string ToString()
        => $"Person: {FirstName} {LastName}";
}
```

**Generated ViewModel ToString delegates to the DTO:**

```csharp
public override string ToString()
    => dto?.ToString() ?? base.ToString() ?? string.Empty;
```

**When the DTO doesn't have a custom ToString:**

```csharp
public class Person
{
    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    public int? Age { get; set; }
}
```

**Generated ViewModel ToString lists all properties:**

```csharp
public override string ToString()
    => $"{nameof(FirstName)}: {FirstName}, {nameof(LastName)}: {LastName}, {nameof(Age)}: {Age}";
```

**Note:** Records have a compiler-generated `ToString()`, which is **not** considered a custom implementation. The generator will create a property-listing `ToString()` for records unless you explicitly override it.

### 🎯 Real-World Example: API Response Wrapper

```csharp
// API response DTO
public class UserDto
{
    public string Username { get; set; }

    public string Email { get; set; }

    public bool IsActive { get; set; }
}

// ViewModel wrapper
[ObservableDtoViewModel(typeof(UserDto))]
public partial class UserViewModel : ViewModelBase
{
    // Add custom commands or additional properties here
    [RelayCommand]
    private async Task SaveChanges()
    {
        // Save the modified dto to the API
        await userService.UpdateUserAsync(dto);
    }
}
```

An `[ObservableProperty]` field in the class gets the same property as in a view model, with every option: callbacks, `GeneratePartialHooks`, `[NotifyDataErrorInfo]`, `IsRequired`, copied attributes and XML doc comments, `GenerateDocumentation`. With `UseIsDirty` on, the default, its setter also sets `IsDirty`, like the DTO's properties.

### 📝 Usage in XAML

```xml
<UserControl>
    <StackPanel>
        <TextBox Text="{Binding Username, UpdateSourceTrigger=PropertyChanged}" />
        <TextBox Text="{Binding Email, UpdateSourceTrigger=PropertyChanged}" />
        <CheckBox IsChecked="{Binding IsActive}" Content="Active" />
        <Button Command="{Binding SaveChangesCommand}" Content="Save" />
    </StackPanel>
</UserControl>
```

**Note:** The `ObservableDtoViewModel` attribute requires that your ViewModel inherits from `ViewModelBase`, `ObservableObject`, or implements `INotifyPropertyChanged` with a `RaisePropertyChanged` method.

### 🔒 Readonly Properties Support

The generator automatically handles readonly properties (properties without setters) from your DTO, generating them as pass-through readonly properties in the ViewModel:

**DTO with readonly property:**

```csharp
public record Person(
    string? FirstName,
    string? LastName)
{
    // Readonly property (no setter)
    public int? Age { get; }
}
```

**Generated ViewModel:**

```csharp
public partial class PersonViewModel
{
    private Person dto;

    // Regular properties with setters (writable)
    public string? FirstName
    {
        get => dto.FirstName;
        set
        {
            if (dto.FirstName == value) return;
            dto = dto with { FirstName = value };
            RaisePropertyChanged(nameof(FirstName));
            IsDirty = true;
        }
    }

    public string? LastName
    {
        get => dto.LastName;
        set
        {
            if (dto.LastName == value) return;
            dto = dto with { LastName = value };
            RaisePropertyChanged(nameof(LastName));
            IsDirty = true;
        }
    }

    // Readonly property (no setter generated)
    public int? Age => dto.Age;
}
```

**Key points:**

- ✅ Readonly properties are generated as expression-bodied properties
- ✅ No setter is generated, maintaining immutability
- ✅ Properties with an `init` accessor or a non-public setter (`private set`, `protected set`, `internal set`) are treated as readonly too; `init` properties from a record's primary constructor stay writable
- ✅ The property is still accessible in the ViewModel and can be bound in XAML
- ✅ Useful for calculated properties, timestamps, IDs, or other immutable data
- ✅ Works with both classes and records

**Common use cases for readonly properties:**

- **Identifiers** - Database IDs, GUIDs that shouldn't be changed
- **Timestamps** - Created date, last modified date
- **Calculated values** - Full names, total amounts, computed status
- **Metadata** - Version numbers, entity types

### 🔧 Method Proxies Support

The generator automatically creates proxy methods for public methods in your DTO, allowing you to call DTO methods through the ViewModel:

**DTO with methods:**

```csharp
public class Person
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }

    public string GetFullName()
    {
        return $"{FirstName} {LastName}";
    }

    public string FormatAddress(string street, int zipCode)
    {
        return $"{street}, {zipCode}";
    }
}
```

**Generated ViewModel with method proxies:**

```csharp
public partial class PersonViewModel
{
    private readonly Person dto;

    // Properties...

    // Proxy method without parameters
    public string GetFullName()
        => dto.GetFullName();

    // Proxy method with parameters
    public string FormatAddress(string street, int zipCode)
        => dto.FormatAddress(street, zipCode);
}
```

**Using proxy methods:**

```csharp
var viewModel = new PersonViewModel(new Person
{
    FirstName = "John",
    LastName = "Doe"
});

// Call methods on the ViewModel, which delegates to the DTO
string fullName = viewModel.GetFullName();
string address = viewModel.FormatAddress("Main St", 12345);
```

**Method proxy features:**

- ✅ All public instance methods are proxied
- ✅ Parameters are preserved with correct types, including `ref`, `out`, `in`, `params` and default values
- ✅ Return types are maintained
- ✅ Methods are generated as expression-bodied members for clarity
- ✅ `ToString()` method is **excluded** (handled separately by the generator)
- ✅ Works with methods that return `void`, values, or objects

**Common use cases for method proxies:**

- **Business logic** - Calculations, validations, formatting
- **Helper methods** - Utility functions on the DTO
- **State checks** - IsValid(), CanProcess(), etc.
- **Data formatting** - GetDisplayName(), FormatCurrency(), etc.

**Note:** Static methods, generic methods, `Equals(object)` / `GetHashCode()` overrides, property accessors, and compiler-generated methods are not proxied. The generator focuses on explicit public instance methods you've defined.

### 🚫 Selective Generation with IgnorePropertyNames and IgnoreMethodNames

Sometimes you don't want to generate ViewModels for all properties or methods in your DTO. The `IgnorePropertyNames` and `IgnoreMethodNames` options let you exclude specific members from generation:

#### Ignoring Properties

Use `IgnorePropertyNames` to exclude specific properties from the generated ViewModel:

**DTO with multiple properties:**

```csharp
public class Person
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public int? Age { get; set; }
    public string? InternalId { get; set; }  // Internal use only
}
```

**Exclude properties using IgnorePropertyNames:**

```csharp
[ObservableDtoViewModel(
    typeof(Person),
    IgnorePropertyNames = [nameof(Person.Age), nameof(Person.InternalId)])]
public partial class PersonViewModel : ViewModelBase
{
}
```

**Generated code (Age and InternalId excluded):**

```csharp
public partial class PersonViewModel
{
    private readonly Person dto;

    // Only FirstName and LastName are generated
    public string? FirstName
    {
        get => dto.FirstName;
        set
        {
            if (dto.FirstName == value) return;
            dto.FirstName = value;
            RaisePropertyChanged(nameof(FirstName));
            IsDirty = true;
        }
    }

    public string? LastName
    {
        get => dto.LastName;
        set
        {
            if (dto.LastName == value) return;
            dto.LastName = value;
            RaisePropertyChanged(nameof(LastName));
            IsDirty = true;
        }
    }

    // Age and InternalId are NOT generated
    // ToString also excludes ignored properties
    public override string ToString()
        => $"{nameof(FirstName)}: {FirstName}, {nameof(LastName)}: {LastName}";
}
```

#### Ignoring Methods

Use `IgnoreMethodNames` to exclude specific methods from being proxied:

**DTO with multiple methods:**

```csharp
public class Person
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }

    public string GetFullName()
    {
        return $"{FirstName} {LastName}";
    }

    public void InternalCalculation()
    {
        // Complex internal logic that shouldn't be exposed
    }
}
```

**Exclude methods using IgnoreMethodNames:**

```csharp
[ObservableDtoViewModel(
    typeof(Person),
    IgnoreMethodNames = [nameof(Person.InternalCalculation)])]
public partial class PersonViewModel : ViewModelBase
{
}
```

**Generated code (InternalCalculation excluded):**

```csharp
public partial class PersonViewModel
{
    // All properties are generated...

    // GetFullName IS generated
    public string GetFullName()
        => dto.GetFullName();

    // InternalCalculation is NOT generated
}
```

#### Combining Both Options

You can use both `IgnorePropertyNames` and `IgnoreMethodNames` together:

```csharp
[ObservableDtoViewModel(
    typeof(Person),
    IgnorePropertyNames = [nameof(Person.Age), nameof(Person.InternalId)],
    IgnoreMethodNames = [nameof(Person.InternalCalculation), nameof(Person.Debug)])]
public partial class PersonViewModel : ViewModelBase
{
}
```

**Common use cases for ignoring members:**

- **Internal properties** - Database IDs, internal state that shouldn't be editable
- **Calculated properties** - Properties you'll override with custom logic
- **Sensitive data** - Properties that require special handling or encryption
- **Internal methods** - Debug methods, internal calculations, private business logic
- **Complex methods** - Methods requiring special error handling or orchestration
- **Legacy methods** - Methods kept for backward compatibility but not exposed in UI

**Benefits:**

- ✅ Reduces generated code size
- ✅ Prevents exposing internal implementation details
- ✅ Gives you control over the ViewModel surface area
- ✅ Allows custom implementations for specific properties/methods
- ✅ Automatically updates `ToString()` to exclude ignored properties
- ✅ Works with both classes and records

**Note:** Property and method names are matched using **case-sensitive** comparison. Use `nameof()` expressions to avoid typos.

### 🧩 Inherited DTO Members

The properties and methods a DTO inherits from its base classes are wrapped as its own, together with the `with` expressions for the primary constructor parameters of a base record. Only base classes in the DTO's own assembly count: a DTO that derives from `List<T>`, `Exception` or a class in another package does not get their members. A member of a more derived class wins: an `override` or a `new` member is wrapped once, and a base method with other parameters is wrapped as an overload.

```csharp
public class EntityDto
{
    public int Id { get; set; }
}

public class PersonDto : EntityDto
{
    public string? Name { get; set; }
}

[ObservableDtoViewModel(typeof(PersonDto))]
public partial class PersonViewModel : ViewModelBase
{
    // Generated: Name and Id, and ToString lists both.
}
```

An inherited member the view model cannot wrap (see below) is left out without a warning. List it in `IgnorePropertyNames` or `IgnoreMethodNames` to leave it out on purpose. A DTO that declares no property of its own gets no view model, as before.

### 🧩 DTO Members That Are Not Wrapped

Each public instance property and method of the DTO gets a member of the same name in the view model. Some cannot:

- **An indexer** has no name to bind to, so it is left out.
- **A property without a get accessor the view model can call**, such as a write-only property or one with a `private get`, is left out and reported as `AtcXamlToolkit0018`.
- **A member whose name the view model already declares** is left out, without a warning: a member you wrote in the view model, or one generated from its own `[ObservableProperty]` fields and `[RelayCommand]` methods. Your member wins.
- **A member whose name the view model already has otherwise** is left out and reported as `AtcXamlToolkit0018`: `InnerModel`, the `dto` field, the class name, or a member of a base class, such as `IsDirty` or `IsBusy` of `ViewModelBase`. A wrapper would not compile, or would hide the base class member.

A DTO method is only left out for a member that is not a method, or for a method with the same parameters; otherwise it is wrapped as an overload. List a reported member in `IgnorePropertyNames` or `IgnoreMethodNames` to leave it out without the warning.

An `[Obsolete]` DTO member stays obsolete in the view model, and the generated `ToString()` does not read an obsolete property. A struct DTO is held in a field that is not `readonly`, so that its setters and methods change the view model's copy.

### Accessing the Underlying DTO

The generated ViewModel automatically includes an `InnerModel` property that provides direct access to the wrapped DTO instance:

```csharp
[ObservableDtoViewModel(typeof(Person))]
public partial class PersonViewModel : ViewModelBase
{
}

// Usage:
var viewModel = new PersonViewModel(new Person
{
    FirstName = "John",
    LastName = "Doe"
});

// Access the underlying DTO
Person dto = viewModel.InnerModel;

// Pass to a service or repository
await personRepository.SaveAsync(viewModel.InnerModel);

// Send via API
var response = await httpClient.PostAsJsonAsync("/api/persons", viewModel.InnerModel);
```

**Common use cases:**

- **Persistence** - Save the DTO to a database or file
- **API calls** - Send the DTO to a REST API or gRPC service
- **Serialization** - Convert the DTO to JSON, XML, or other formats
- **Business logic** - Pass the DTO to domain services or validators
- **Unit testing** - Verify the ViewModel correctly updates the underlying data

**Why `InnerModel`?**

The property is named `InnerModel` to:

- ✅ Clearly indicate it's the internal/wrapped model
- ✅ Minimize naming conflicts with DTO properties
- ✅ Follow common wrapper/decorator pattern conventions
- ✅ Maintain consistency across your codebase

**Example with repository pattern:**

```csharp
// A nested view model is generated inside its containing types, so they must be partial too.
public partial class PersonEditViewModel : ViewModelBase
{
    private readonly IPersonRepository repository;
    private readonly PersonViewModel person;

    public PersonEditViewModel(IPersonRepository repository, PersonDto dto)
    {
        this.repository = repository;
        person = new PersonViewModel(dto);
    }

    [ObservableDtoViewModel(typeof(PersonDto))]
    public partial class PersonViewModel : ViewModelBase
    {
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (person.HasErrors)
        {
            return;
        }

        // Get the DTO and save it
        await repository.UpdateAsync(person.InnerModel);

        MessageBox.Show("Person saved successfully!");
        person.IsDirty = false;
    }
}
```

### ✅ Validation Support with Data Annotations

The `ObservableDtoViewModel` generator automatically copies validation attributes from your DTO properties to the generated ViewModel properties. This enables seamless validation using Data Annotations without duplicating attribute definitions.

**Key features:**

- ✅ **Automatic attribute copying** - Validation attributes from DTO are applied to ViewModel properties
- ✅ **Validation on property change** - Enable real-time validation as users type
- ✅ **Validation on initialization** - Optionally validate all properties when the ViewModel is created
- ✅ **Full attribute preservation** - All attribute parameters and error messages are maintained
- ✅ **Works with all validation attributes** - `Required`, `Range`, `MinLength`, `MaxLength`, `EmailAddress`, etc.

#### Basic Validation Example

**DTO with validation attributes:**

```csharp
using System.ComponentModel.DataAnnotations;

public class Person
{
    [Required(ErrorMessage = "First name is required")]
    [MinLength(2, ErrorMessage = "First name must be at least 2 characters long")]
    [MaxLength(50, ErrorMessage = "First name cannot exceed 50 characters")]
    public string? FirstName { get; set; }

    [Required(ErrorMessage = "Last name is required")]
    [MinLength(2, ErrorMessage = "Last name must be at least 2 characters long")]
    [MaxLength(50, ErrorMessage = "Last name cannot exceed 50 characters")]
    public string? LastName { get; set; }

    [Required(ErrorMessage = "Age is required")]
    [Range(18, 120, ErrorMessage = "Age must be between 18 and 120")]
    public int? Age { get; set; }

    [EmailAddress(ErrorMessage = "Please enter a valid email address")]
    public string? Email { get; set; }
}
```

**ViewModel with validation enabled:**

```csharp
[ObservableDtoViewModel(
    typeof(Person),
    EnableValidationOnPropertyChanged = true,
    EnableValidationOnInit = false)]
public partial class PersonViewModel : ViewModelBase
{
}
```

**Generated code includes copied attributes:**

```csharp
public partial class PersonViewModel
{
    private readonly Person dto;

    public PersonViewModel(Person dto)
    {
        this.dto = dto;

        InitializeValidation(
            validateOnPropertyChanged: true,
            validateAllPropertiesOnInit: false);
    }

    public Person InnerModel => dto;

    [Required(ErrorMessage = "First name is required")]
    [MinLength(2, ErrorMessage = "First name must be at least 2 characters long")]
    [MaxLength(50, ErrorMessage = "First name cannot exceed 50 characters")]
    public string? FirstName
    {
        get => dto.FirstName;
        set
        {
            if (dto.FirstName == value)
            {
                return;
            }

            dto.FirstName = value;
            RaisePropertyChanged(nameof(FirstName));
            IsDirty = true;
        }
    }

    [Required(ErrorMessage = "Last name is required")]
    [MinLength(2, ErrorMessage = "Last name must be at least 2 characters long")]
    [MaxLength(50, ErrorMessage = "Last name cannot exceed 50 characters")]
    public string? LastName
    {
        get => dto.LastName;
        set
        {
            if (dto.LastName == value)
            {
                return;
            }

            dto.LastName = value;
            RaisePropertyChanged(nameof(LastName));
            IsDirty = true;
        }
    }

    [Required(ErrorMessage = "Age is required")]
    [Range(18, 120, ErrorMessage = "Age must be between 18 and 120")]
    public int? Age
    {
        get => dto.Age;
        set
        {
            if (dto.Age == value)
            {
                return;
            }

            dto.Age = value;
            RaisePropertyChanged(nameof(Age));
            IsDirty = true;
        }
    }

    [EmailAddress(ErrorMessage = "Please enter a valid email address")]
    public string? Email
    {
        get => dto.Email;
        set
        {
            if (dto.Email == value)
            {
                return;
            }

            dto.Email = value;
            RaisePropertyChanged(nameof(Email));
            IsDirty = true;
        }
    }

    // ... other properties and methods
}
```

#### How Attributes Are Copied

The attributes of a DTO property, and of an `[ObservableProperty]` field, are put on the generated property, which is in another file and maybe another namespace:

- An attribute whose arguments are all literals, written with its own name, is copied as written, and the generated file imports its namespace: `[Required]`, `[MinLength(2, ErrorMessage = "...")]`, `[Range(-1, 100)]`. For a DTO property, the view model's scope must not give that name another type, as the name would find it before the `using` directives: a type nested in the view model, the classes that contain it or their base classes, or a type in the view model's namespace or an enclosing one. Otherwise the attribute is written as below.
- Any other is written from its values, with `global::` names, so that it does not depend on the `using` directives, the namespace or the aliases of the file it was written in. A constant, `nameof`, `typeof`, an enum member, `using static` and a `using` alias all work:

```csharp
// In the DTO
[MaxLength(Limits.NameLength)]
[Display(Name = nameof(Labels.Name))]
public string? Name { get; set; }

// Generated
[global::System.ComponentModel.DataAnnotations.MaxLengthAttribute(20)]
[global::System.ComponentModel.DataAnnotations.DisplayAttribute(Name = "Name")]
public string? Name
```

- An attribute that cannot be put on a property, such as `[NonSerialized]`, stays on the field. On a DTO auto-property, an attribute in a `[field: ...]` list is for its backing field and is not copied either.

#### Validation Configuration Options

Both options need a class that derives from `ObservableValidator`, as `ViewModelBase` does: `InitializeValidation` is one of its methods. In a class that does not, the options are ignored and reported as `AtcXamlToolkit0013`.

**`EnableValidationOnPropertyChanged`**

When `true`, the generator adds an `InitializeValidation` call that validates each property as it changes:

```csharp
[ObservableDtoViewModel(
    typeof(Person),
    EnableValidationOnPropertyChanged = true)]
public partial class PersonViewModel : ViewModelBase
{
}
```

This provides **real-time validation** as users type, with immediate feedback.

**`EnableValidationOnInit`**

When `true`, all properties are validated immediately when the ViewModel is created:

```csharp
[ObservableDtoViewModel(
    typeof(Person),
    EnableValidationOnPropertyChanged = true,
    EnableValidationOnInit = true)]
public partial class PersonViewModel : ViewModelBase
{
}
```

**When to use `EnableValidationOnInit`:**

- ✅ **Edit forms** - When loading existing data that should be pre-validated
- ✅ **Required field indicators** - Show which fields need attention before submission
- ❌ **New/empty forms** - Don't use for empty forms (poor UX to show errors immediately)

#### Complete Form Example with Validation

**DTO:**

```csharp
public class CustomerDto
{
    [Required(ErrorMessage = "Customer name is required")]
    [MinLength(3, ErrorMessage = "Name must be at least 3 characters")]
    [MaxLength(100, ErrorMessage = "Name cannot exceed 100 characters")]
    public string? Name { get; set; }

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Phone number is required")]
    [Phone(ErrorMessage = "Please enter a valid phone number")]
    public string? Phone { get; set; }

    [Range(18, 150, ErrorMessage = "Age must be between 18 and 150")]
    public int? Age { get; set; }
}
```

**ViewModel:**

```csharp
[ObservableDtoViewModel(
    typeof(CustomerDto),
    EnableValidationOnPropertyChanged = true,
    EnableValidationOnInit = false)]
public partial class CustomerEditViewModel : ViewModelBase
{
    private readonly ICustomerRepository customerRepository;

    // The generator writes the constructor that takes the DTO; this one calls it.
    public CustomerEditViewModel(CustomerDto dto, ICustomerRepository customerRepository)
        : this(dto)
    {
        this.customerRepository = customerRepository;

        // CanSave reads HasErrors and IsDirty. WinUI and Avalonia read CanExecute again
        // only when the command raises CanExecuteChanged, so raise it when they change.
        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(HasErrors) or nameof(IsDirty))
            {
                SaveAsyncCommand.RaiseCanExecuteChanged();
            }
        };
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        if (!ValidateAllProperties())
        {
            MessageBox.Show("Please fix all validation errors before saving.", "Validation Error");
            return;
        }

        // Save the customer
        await customerRepository.SaveAsync(InnerModel);

        MessageBox.Show("Customer saved successfully!", "Success");
        IsDirty = false;
    }

    private bool CanSave() => !HasErrors && IsDirty;
}
```

**XAML (WPF example):**

```xml
<UserControl>
    <StackPanel Margin="10">
        <TextBlock Text="Customer Name *" />
        <TextBox Text="{Binding Name,
                               UpdateSourceTrigger=PropertyChanged,
                               ValidatesOnNotifyDataErrors=True}" />

        <TextBlock Text="Email *" Margin="0,10,0,0" />
        <TextBox Text="{Binding Email,
                               UpdateSourceTrigger=PropertyChanged,
                               ValidatesOnNotifyDataErrors=True}" />

        <TextBlock Text="Phone *" Margin="0,10,0,0" />
        <TextBox Text="{Binding Phone,
                               UpdateSourceTrigger=PropertyChanged,
                               ValidatesOnNotifyDataErrors=True}" />

        <TextBlock Text="Age" Margin="0,10,0,0" />
        <TextBox Text="{Binding Age,
                               UpdateSourceTrigger=PropertyChanged,
                               ValidatesOnNotifyDataErrors=True}" />

        <StackPanel Orientation="Horizontal" Margin="0,20,0,0">
            <Button Content="Save"
                    Command="{Binding SaveAsyncCommand}"
                    Padding="20,5" />
            <TextBlock Text="{Binding HasErrors}"
                       Margin="10,0,0,0"
                       VerticalAlignment="Center" />
        </StackPanel>
    </StackPanel>
</UserControl>
```

#### Benefits of Attribute Copying

**Before (manual duplication):**

```csharp
// DTO
public class Person
{
    [Required(ErrorMessage = "Name is required")]
    [MinLength(2)]
    public string? Name { get; set; }
}

// ViewModel - manually duplicating attributes
public class PersonViewModel : ViewModelBase
{
    private Person dto;

    [Required(ErrorMessage = "Name is required")]  // Duplicated!
    [MinLength(2)]                                  // Duplicated!
    public string? Name
    {
        get => dto.Name;
        set
        {
            dto.Name = value;
            RaisePropertyChanged();
        }
    }
}
```

**After (automatic with generator):**

```csharp
// DTO - single source of truth
public class Person
{
    [Required(ErrorMessage = "Name is required")]
    [MinLength(2)]
    public string? Name { get; set; }
}

// ViewModel - attributes automatically copied
[ObservableDtoViewModel(
    typeof(Person),
    EnableValidationOnPropertyChanged = true)]
public partial class PersonViewModel : ViewModelBase
{
    // Attributes automatically copied from DTO!
}
```

**Advantages:**

- ✅ **No duplication** - Validation rules defined once in the DTO
- ✅ **Consistency** - ViewModel and DTO always have matching validation
- ✅ **Maintainability** - Change validation in one place, it updates everywhere
- ✅ **Type safety** - Generator ensures attribute syntax is preserved correctly
- ✅ **Less code** - No manual attribute copying needed

#### Validation Best Practices with ObservableDtoViewModel

**✅ Do's:**

- ✅ Define validation attributes in your DTO (single source of truth)
- ✅ Use `EnableValidationOnPropertyChanged = true` for real-time validation
- ✅ Check `HasErrors` before saving data
- ✅ Use `ValidateAllProperties()` before form submission
- ✅ Disable save buttons with `CanExecute = nameof(CanSave)` and `!HasErrors`

**❌ Don'ts:**

- ❌ Don't set `EnableValidationOnInit = true` for empty/new forms
- ❌ Don't duplicate validation attributes in both DTO and ViewModel
- ❌ Don't ignore validation errors when saving
- ❌ Don't forget to set `UpdateSourceTrigger=PropertyChanged` in XAML bindings

---

### 📝 XML Documentation Comments Preservation

The `ObservableDtoViewModel` generator automatically preserves XML documentation comments from your DTO properties and copies them to the generated ViewModel properties. This ensures your documentation is maintained across the wrapper layer.

**DTO with documentation:**

```csharp
public class Person
{
    /// <summary>
    /// Gets or sets the person's first name.
    /// </summary>
    /// <remarks>
    /// The first name is used as the primary identifier in the system.
    /// </remarks>
    [Required(ErrorMessage = "First name is required")]
    [MinLength(2, ErrorMessage = "First name must be at least 2 characters")]
    [MaxLength(50, ErrorMessage = "First name cannot exceed 50 characters")]
    public string? FirstName { get; set; }

    /// <summary>
    /// Gets or sets the person's last name.
    /// </summary>
    /// <remarks>
    /// The last name is optional but recommended for proper identification.
    /// </remarks>
    [Required(ErrorMessage = "Last name is required")]
    public string? LastName { get; set; }

    [Range(18, 120, ErrorMessage = "Age must be between 18 and 120")]
    public int? Age { get; set; }
}
```

**ViewModel with preserved documentation:**

```csharp
[ObservableDtoViewModel(
    typeof(Person),
    EnableValidationOnPropertyChanged = true)]
public partial class PersonViewModel : ViewModelBase
{
}
```

**Generated code includes documentation from DTO:**

```csharp
public partial class PersonViewModel
{
    private readonly Person dto;

    public PersonViewModel(Person dto)
    {
        this.dto = dto;
        InitializeValidation(validateOnPropertyChanged: true, validateAllPropertiesOnInit: false);
    }

    public Person InnerModel => dto;

    /// <summary>
    /// Gets or sets the person's first name.
    /// </summary>
    /// <remarks>
    /// The first name is used as the primary identifier in the system.
    /// </remarks>
    [Required(ErrorMessage = "First name is required")]
    [MinLength(2, ErrorMessage = "First name must be at least 2 characters")]
    [MaxLength(50, ErrorMessage = "First name cannot exceed 50 characters")]
    public string? FirstName
    {
        get => dto.FirstName;
        set
        {
            if (dto.FirstName == value)
            {
                return;
            }

            dto.FirstName = value;
            RaisePropertyChanged(nameof(FirstName));
            IsDirty = true;
        }
    }

    /// <summary>
    /// Gets or sets the person's last name.
    /// </summary>
    /// <remarks>
    /// The last name is optional but recommended for proper identification.
    /// </remarks>
    [Required(ErrorMessage = "Last name is required")]
    public string? LastName
    {
        get => dto.LastName;
        set
        {
            if (dto.LastName == value)
            {
                return;
            }

            dto.LastName = value;
            RaisePropertyChanged(nameof(LastName));
            IsDirty = true;
        }
    }

    [Range(18, 120, ErrorMessage = "Age must be between 18 and 120")]
    public int? Age
    {
        get => dto.Age;
        set
        {
            if (dto.Age == value)
            {
                return;
            }

            dto.Age = value;
            RaisePropertyChanged(nameof(Age));
            IsDirty = true;
        }
    }
}
```

**Documentation preservation features:**

- ✅ **All XML tags preserved** - `<summary>`, `<remarks>`, `<param>`, `<returns>`, etc.
- ✅ **Formatting maintained** - Original indentation and line breaks are kept
- ✅ **IntelliSense support** - Documentation appears in IDE tooltips when using the ViewModel
- ✅ **Combined with attributes** - Documentation appears before validation attributes
- ✅ **Works with all properties** - Regular properties, readonly properties, and record parameters

**Benefits:**

- ✅ **Single source of truth** - Document your DTO once, documentation flows to ViewModels
- ✅ **Better IntelliSense** - XAML developers see documentation when binding to ViewModel properties
- ✅ **API consistency** - ViewModels maintain the same documentation as DTOs
- ✅ **Reduced duplication** - No need to manually copy documentation to ViewModels
- ✅ **Maintainability** - Update documentation in one place (DTO) and it propagates automatically

**Best practices:**

- ✅ Document your DTO properties thoroughly with `<summary>` and `<remarks>` tags
- ✅ Include business rules, constraints, and usage guidance in documentation
- ✅ Use meaningful descriptions that help UI developers understand property purposes
- ✅ Update DTO documentation when business rules change
- ✅ Combine documentation with validation attributes for complete property context

**Example with comprehensive documentation:**

```csharp
public class CustomerDto
{
    /// <summary>
    /// Gets or sets the customer's email address.
    /// </summary>
    /// <remarks>
    /// This email is used for:
    /// - Account verification
    /// - Password reset
    /// - Order confirmations
    /// - Marketing communications (if opted in)
    ///
    /// Must be a valid email format and unique in the system.
    /// </remarks>
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address")]
    public string? Email { get; set; }

    /// <summary>
    /// Gets or sets the customer's phone number.
    /// </summary>
    /// <remarks>
    /// Used for SMS notifications and account recovery.
    /// Format: +1-XXX-XXX-XXXX or (XXX) XXX-XXXX
    /// </remarks>
    [Phone(ErrorMessage = "Please enter a valid phone number")]
    public string? PhoneNumber { get; set; }
}
```

When wrapped with `[ObservableDtoViewModel(typeof(CustomerDto))]`, the generated ViewModel properties will include all this documentation, making your ViewModels self-documenting and easy to use in XAML.

---

### 🔄 Change Tracking with `IsDirty`

The `ObservableDtoViewModel` generator automatically adds `IsDirty = true;` to all property setters when your ViewModel inherits from `ViewModelBase`. This provides automatic change tracking without any additional code.

**Default Behavior (IsDirty enabled):**

```csharp
// DTO
public class Person
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
}

// ViewModel with automatic IsDirty tracking
[ObservableDtoViewModel(typeof(Person))]
public partial class PersonViewModel : ViewModelBase
{
}
```

**Generated code includes IsDirty tracking:**

```csharp
public partial class PersonViewModel
{
    private readonly Person dto;

    public PersonViewModel(Person dto)
    {
        this.dto = dto;
    }

    public string? FirstName
    {
        get => dto.FirstName;
        set
        {
            if (dto.FirstName == value)
            {
                return;
            }

            dto.FirstName = value;
            RaisePropertyChanged(nameof(FirstName));
            IsDirty = true;  // Automatically added!
        }
    }

    public string? LastName
    {
        get => dto.LastName;
        set
        {
            if (dto.LastName == value)
            {
                return;
            }

            dto.LastName = value;
            RaisePropertyChanged(nameof(LastName));
            IsDirty = true;  // Automatically added!
        }
    }
}
```

**Disabling IsDirty tracking:**

If you don't want automatic `IsDirty` tracking, you can disable it:

```csharp
[ObservableDtoViewModel(typeof(Person), UseIsDirty = false)]
public partial class PersonViewModel : ViewModelBase
{
}
```

**When is UseIsDirty available?**

- ✅ **Enabled by default** when your ViewModel inherits from `ViewModelBase`
- ❌ **Not available** in a class that does not inherit `ViewModelBase`, such as one on `ObservableObject`, even when it declares an `IsDirty` property of its own; `UseIsDirty = true` written there has no effect and is reported as `AtcXamlToolkit0013`, on `[ObservableDtoViewModel]` and on `[ObservableProperty]`
- 🔧 **Can be disabled** by setting `UseIsDirty = false` in the attribute

**Use cases for IsDirty:**

- **Form tracking** - Know when the user has modified any field
- **Save prompts** - Ask "Do you want to save changes?" before closing
- **Validation triggers** - Only validate when changes have been made
- **Change indicators** - Show visual indicators (e.g., asterisk) when data is modified
- **Undo/Redo** - Track whether there are unsaved changes to enable/disable buttons

**Example with form tracking:**

```csharp
[ObservableDtoViewModel(typeof(CustomerDto))]
public partial class CustomerEditViewModel : ViewModelBase
{
    private readonly ICustomerRepository repository;

    public CustomerEditViewModel(CustomerDto dto, ICustomerRepository repository)
        : this(dto)
    {
        this.repository = repository;

        // Needed on WinUI and Avalonia: read CanSave again when IsDirty changes.
        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(IsDirty))
            {
                SaveAsyncCommand.RaiseCanExecuteChanged();
            }
        };
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        // Save changes
        await repository.UpdateAsync(dto);
        IsDirty = false;  // Reset after save
    }

    private bool CanSave() => IsDirty;
}
```

In XAML:

```xml
<TextBlock Text="*" Foreground="Red"
           Visibility="{Binding IsDirty,
                               Converter={x:Static atcToolkitValueConverters:BoolToVisibilityVisibleValueConverter.Instance}}" />
<Button Content="Save" Command="{Binding SaveAsyncCommand}" />
```

---

## 🎯 Real-World Use Cases

### 📅 Scenario 1: A User Profile Form

```csharp
public partial class UserProfileViewModel : ViewModelBase
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FullName))]
    private string firstName;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FullName))]
    private string lastName;

    public string FullName => $"{FirstName} {LastName}";

    [RelayCommand]
    private void SaveProfile()
    {
        MessageBox.Show($"Profile Saved: {FullName}");
    }
}
```

#### 🔗 XAML Binding where Context is UserProfileViewModel

```xml
<TextBox Text="{Binding FirstName, UpdateSourceTrigger=PropertyChanged}" />
<TextBox Text="{Binding LastName, UpdateSourceTrigger=PropertyChanged}" />
<TextBlock Text="{Binding FullName}" />
<Button Content="Save" Command="{Binding SaveProfileCommand}" />
```

#### 🔥 Result for UserProfileViewModel binding

The FullName property updates automatically when FirstName or LastName changes

### 📑 Scenario 2: Fetching Data from an API

A ViewModel that fetches data asynchronously and enables/disables a button based on loading state.

```csharp
public partial class DataViewModel : ViewModelBase
{
    [ObservableProperty]
    private string? data;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchDataCommand))]
    private bool isLoading;

    [RelayCommand(CanExecute = nameof(CanFetchData))]
    private async Task FetchData()
    {
        IsLoading = true;

        try
        {
            // No ConfigureAwait(false): the code after the await sets bound properties,
            // so it runs on the UI thread (WinUI's x:Bind requires it).
            await Task.Delay(2000); // Simulate API call
            Data = "Fetched Data from API";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private bool CanFetchData() => !IsLoading;
}
```

#### 🔗 XAML Binding where Context is DataViewModel

```xml
<Button Command="{Binding Path=FetchDataCommand}" Content="Fetch Data" />

<TextBlock Text="{Binding Path=Data}" />
```

#### 🔥 Result for DataViewModel binding

The button is disabled while data is being fetched, preventing multiple API calls.

## 🛠 Troubleshooting

### 🚧 Properties Are Not Updating in UI?

✅ Ensure your ViewModel inherits from ViewModelBase, which includes INotifyPropertyChanged.

```csharp
public partial class MyViewModel : ViewModelBase { }
```

### 🚧 Commands Are Not Executing?

✅ Check if your command has a valid CanExecute method, and that the command raises `CanExecuteChanged` when the values it reads change. WinUI and Avalonia do not re-read `CanExecute` by themselves (see [When `CanExecute` is re-read](../Command/Readme.md#when-canexecute-is-re-read)).

```csharp
[ObservableProperty]
[NotifyCanExecuteChangedFor(nameof(SaveCommand))]
private string? name;

[RelayCommand(CanExecute = nameof(CanSave))]
private void Save() { /* ... */ }

private bool CanSave() => !string.IsNullOrEmpty(Name);
```

---

## 📌 Summary

- ✔️ **Use** `ObservableProperty` to eliminate manual property creation.
- ✔️ **Use** `NotifyPropertyChangedFor` to notify dependent properties.
- ✔️ **Use** `RelayCommand` for automatic command generation.
- ✔️ **Use async commands** for better UI responsiveness.
- ✔️ **Improve performance** by leveraging `CanExecute` for commands.

### 🚀 Why Use Atc.XamlToolkit Source Generators?

- ✅ **Reduces boilerplate** – Write less code, get more done.
- ✅ **Improves maintainability** – Focus on business logic instead of plumbing.
- ✅ **Enhances MVVM architecture** – Ensures best practices in XAML development.

---

## 🔎 Behind the scenes

### 📝 Human-Written Code - for simple example

```csharp
public partial class TestViewModel : ViewModelBase
{
    [ObservableProperty]
    private string name;
}
```

### ⚙️ Auto-Generated Code - for simple example

```csharp
public partial class TestViewModel
{
    public string Name
    {
        get => name;
        set
        {
            if (name == value)
            {
                return;
            }

            name = value;
            RaisePropertyChanged(nameof(Name));
        }
    }
}
```

### 📝 Human-Written Code - for advanced example

```csharp
public partial class PersonViewModel : ViewModelBase
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FullName))]
    [Required]
    [MinLength(2)]
    private string firstName = "John";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FullName), nameof(Age))]
    [NotifyPropertyChangedFor(nameof(Email))]
    [NotifyPropertyChangedFor(nameof(TheProperty))]
    private string? lastName = "Doe";

    [ObservableProperty]
    private int age = 27;

    [ObservableProperty]
    private string? email;

    [ObservableProperty(nameof(TheProperty), nameof(FullName), nameof(Age))]
    private string? myTestProperty;

    public string FullName => $"{FirstName} {LastName}";

    [RelayCommand]
    public void ShowData()
    {
        // TODO: Implement ShowData - it could be a dialog box
    }

    [RelayCommand(CanExecute = nameof(CanSaveHandler))]
    public void SaveHandler()
    {
        var dialogBox = new InfoDialogBox(
            Application.Current.MainWindow!,
            new DialogBoxSettings(DialogBoxType.Ok),
            "Hello to SaveHandler method");

        dialogBox.Show();
    }

    public bool CanSaveHandler()
    {
        // TODO: Implement validation
        return true;
    }
}
```

### ⚙️ Auto-Generated Code - for advanced example

```csharp
public partial class PersonViewModel
{
    public IRelayCommand ShowDataCommand => new RelayCommand(ShowData);

    public IRelayCommand SaveHandlerCommand => new RelayCommand(SaveHandler, CanSaveHandler);

    public string FirstName
    {
        get => firstName;
        set
        {
            if (firstName == value)
            {
                return;
            }

            firstName = value;
            RaisePropertyChanged(nameof(FirstName));
            RaisePropertyChanged(nameof(FullName));
        }
    }

    public string? LastName
    {
        get => lastName;
        set
        {
            if (lastName == value)
            {
                return;
            }

            lastName = value;
            RaisePropertyChanged(nameof(LastName));
            RaisePropertyChanged(nameof(FullName));
            RaisePropertyChanged(nameof(Age));
            RaisePropertyChanged(nameof(Email));
            RaisePropertyChanged(nameof(TheProperty));
        }
    }

    public int Age
    {
        get => age;
        set
        {
            if (age == value)
            {
                return;
            }

            age = value;
            RaisePropertyChanged(nameof(Age));
        }
    }

    public string? Email
    {
        get => email;
        set
        {
            if (email == value)
            {
                return;
            }

            email = value;
            RaisePropertyChanged(nameof(Email));
        }
    }

    public string? TheProperty
    {
        get => myTestProperty;
        set
        {
            if (myTestProperty == value)
            {
                return;
            }

            myTestProperty = value;
            RaisePropertyChanged(nameof(TheProperty));
            RaisePropertyChanged(nameof(FullName));
            RaisePropertyChanged(nameof(Age));
        }
    }
}
```