# ⚡ Direct properties with SourceGeneration (Avalonia)

> ✅ This feature is supported in `Avalonia` only ✅

An Avalonia **direct property** keeps its value in a field of the control, not in the property system's value store. It can be bound, and it raises `PropertyChanged` when it changes, but it cannot be set by a style or an animation, and it has no default value per type: the field's initializer is its value. Avalonia's own controls use direct properties for state the control owns, such as `SelectingItemsControl.SelectedIndex` and the read-only `Button.IsPressed`, as reading and writing them costs no more than a field.

`[DirectProperty]` generates the `{Name}Property` field, registered with `AvaloniaProperty.RegisterDirect`, and the CLR property, whose setter calls `SetAndRaise`.

> **Note:** Use `[StyledProperty]` for a property that a style, a theme or an animation sets, and `[DirectProperty]` for state the control owns and changes itself. See [DependencyProperty.md](DependencyProperty.md) for `[StyledProperty]`.

> **Note:** The class must derive from `AvaloniaObject` (as `Control` and `UserControl` do); in another class nothing is generated, and the member is reported as `AtcXamlToolkit0039`. `[DirectProperty]` is in the Avalonia package only.

---

## 🚀 On a field

The field is the value of the property: its initializer is the initial value, and the generated property reads and writes it.

```csharp
public partial class Picker : Control
{
    [DirectProperty(UnsetValue = -1)]
    private int selectedIndex = -1;
}
```

Generated:

```csharp
public static readonly global::Avalonia.DirectProperty<Picker, int> SelectedIndexProperty = global::Avalonia.AvaloniaProperty.RegisterDirect<Picker, int>(
    nameof(SelectedIndex),
    static o => o.SelectedIndex,
    static (o, v) => o.SelectedIndex = v,
    unsetValue: -1);

public int SelectedIndex
{
    get => this.selectedIndex;
    set => SetAndRaise(SelectedIndexProperty, ref this.selectedIndex, value);
}
```

Code sets `SelectedIndex`, not `selectedIndex`: a write of the field skips `SetAndRaise`, so bindings and `PropertyChanged` miss the change. Such a write is reported as `AtcXamlToolkit0033`, with the code fix **Set the property** (see [Writing the field](#-writing-the-field)).

The field must be a `private` instance field that starts with a lower-case letter or an underscore, and is neither `readonly` nor `volatile`, as `SetAndRaise` takes it by `ref`. Unlike the field of a `[StyledProperty]`, it is not a marker, so the compiler's warnings about fields apply to it as to any other field.

## 🧱 On a partial property

A partial property (C# 14) keeps the value in the backing field of the `field` keyword. Its initializer is the initial value:

```csharp
public partial class Stepper : Control
{
    [DirectProperty]
    public partial int Maximum { get; set; } = 10;
}
```

Generated:

```csharp
public static readonly global::Avalonia.DirectProperty<Stepper, int> MaximumProperty = global::Avalonia.AvaloniaProperty.RegisterDirect<Stepper, int>(
    nameof(Maximum),
    static o => o.Maximum,
    static (o, v) => o.Maximum = v);

public partial int Maximum
{
    get => field;
    set => SetAndRaise(MaximumProperty, ref field, value);
}
```

The declaration gives the name, the accessibility, the modifiers and the accessors, as for a `[StyledProperty]` partial property. A property of a non-nullable reference type needs an initializer, `required` or a nullable type, as any property whose value is in its `field` does; without one the compiler reports CS9264 at the generated implementation. It needs a `set` accessor, which sets the value; `init` and a get-only property are reported as `AtcXamlToolkit0030`. A file compiled with a C# version before 14 is reported as `AtcXamlToolkit0031`. `PropertyName`, `AccessModifier` and `SetterAccessModifier` are reported as `AtcXamlToolkit0013` there, as the declaration says them.

## 🔒 Read-only direct properties

`IsReadOnly = true` registers the property without a setter, so a binding or `SetValue` cannot set it (`SetValue` throws an `ArgumentException`), and only the class sets it, through its CLR property:

```csharp
public partial class Toggle : Control
{
    [DirectProperty(IsReadOnly = true)]
    private bool isPressed;

    [DirectProperty(IsReadOnly = true)]
    public partial string Status { get; private set; } = "Idle";
}
```

On a field, the setter of the CLR property is then `private`, unless `SetterAccessModifier` says otherwise. A partial property declares its setter, which should be narrower than the property, such as `private set`; one as accessible as the property is reported as `AtcXamlToolkit0013`, as any code that can read the property could set it.

## 🧩 Options reference

| Option | Type | Default | Description |
|--------|------|---------|-------------|
| `PropertyName` | `string` | field name, first letter in upper case | Name of the generated property (field form). |
| `UnsetValue` | `object` | default of the property type | The value the property takes when a binding to it gives no value, or when it is cleared with `ClearValue(SelectedIndexProperty)`. Written as `DefaultValue` is on `[StyledProperty]`: a string for a property of another type is copied as C# source text (`"Orientation.Vertical"`), and a `PropertyDefaultValueConstants` constant works (`AtcXamlToolkit0028` when the type lacks it). |
| `IsReadOnly` | `bool` | `false` | Register the property without a setter (see [Read-only direct properties](#-read-only-direct-properties)). |
| `DefaultBindingMode` | `BindingMode` | not set (`OneWay`) | Binding mode of a binding that names none; `BindingMode.TwoWay` for a value the user changes, such as a selection. |
| `EnableDataValidation` | `bool` | `false` | The errors of a binding to the property are reported to the control (see [Avalonia registration options](DependencyProperty.md#-avalonia-registration-options)). |
| `PropertyChangedCallback` | `string` | none | Name of a static method that is called when the value changes: `static void On{Name}Changed(TControl sender, AvaloniaPropertyChangedEventArgs e)` (or with `AvaloniaObject`). |
| `GeneratePartialHooks` | `bool` | `false` | Generate a typed `partial void On{Name}Changed(T oldValue, T newValue)` hook. |
| `AccessModifier` | `PropertyAccessModifier` | `Public` | Accessibility of the `{Name}Property` field and the CLR property (field form). |
| `SetterAccessModifier` | `PropertyAccessModifier` | `Public` (`Private` with `IsReadOnly`) | Accessibility of the CLR property's setter (field form). |
| `Category` | `string` | none | Puts `[Category("...")]` on the CLR property. |
| `Description` | `string` | none | Puts `[Description("...")]` on the CLR property. |
| `GenerateDocumentation` | `bool` | `false`, or `true` with `[assembly: GenerateDocumentationDefault]` | Emit default XML summaries when the member has none. |

A direct property has no `DefaultValue`, `Inherits`, `CoerceValueCallback` or `ValidateValueCallback`: its value is the field, which no style, inheritance or coercion sets.

### The unset value

`UnsetValue` is not the initial value: that is the field's initializer, so give both the same value, as in `[DirectProperty(UnsetValue = -1)] private int selectedIndex = -1;`. Avalonia sets the unset value in two cases:

- A binding to the property gives no value (`BindingValue<T>.Unset`).
- Code clears it with the overload of the typed identifier, `ClearValue(SelectedIndexProperty)`. `ClearValue` given the identifier as an `AvaloniaProperty` leaves a direct property as it is, and a read-only one cannot be cleared.

The unset value is shared by every object of the class, so it should be immutable.

## 🪝 Reacting to a change

The change callback and the partial hooks run as for a `[StyledProperty]`: subscribed with `Changed.AddClassHandler<T>()` in a static constructor (or a static field initializer, in a class with a static constructor of its own), so they run inside `SetAndRaise`, before the instance `PropertyChanged` handlers.

```csharp
public partial class Stepper : Control
{
    [DirectProperty(GeneratePartialHooks = true)]
    private int value;

    [DirectProperty(IsReadOnly = true)]
    public partial bool IsAtMaximum { get; private set; }

    partial void OnValueChanged(int oldValue, int newValue)
        => IsAtMaximum = newValue >= 10;
}
```

## ✍️ Writing the field

`AtcXamlToolkit0033` reports a write of the field of a `[DirectProperty]` outside the constructor and object initializers, as it does for an `[ObservableProperty]` field: an assignment, an increment, a deconstruction, or the field passed by `ref` or `out`. Passing the field by `ref` to `SetAndRaise` is not reported, as that is what the generated setter does:

```csharp
public void Select(int index)
{
    selectedIndex = index;                                  // AtcXamlToolkit0033: Set 'SelectedIndex' instead
    SelectedIndex = index;                                  // fine
    SetAndRaise(SelectedIndexProperty, ref selectedIndex, index); // fine
}
```

The code fix **Set the property 'SelectedIndex'** puts the property in place of the field, except in the change callback and the partial hooks, which run in `SetAndRaise`.

## ⚠️ Diagnostics

| Id | When |
|----|------|
| `AtcXamlToolkit0002` | The class is not `partial`. |
| `AtcXamlToolkit0003` / `0004` | The field is not `private`, or starts with an upper-case letter. |
| `AtcXamlToolkit0013` | The field is `const`, `static`, `readonly` or `volatile`; `[DirectProperty]` is beside `[StyledProperty]`, `[AttachedProperty]` or `[DependencyProperty]` (the other one is generated); an option the partial property declares; `IsReadOnly` on a partial property whose setter is as accessible as the property; `[ObservableProperty]` beside `[DirectProperty]` (the direct property is generated). |
| `AtcXamlToolkit0019` | Another member generates a property of the same name. A partial property comes first, as one left out would have no implementation. |
| `AtcXamlToolkit0020` | `[DirectProperty]` in a property template: a direct property keeps its value in a field of the class itself, which a template cannot give it. |
| `AtcXamlToolkit0028` | `UnsetValue` names a `PropertyDefaultValueConstants` constant the type does not have. |
| `AtcXamlToolkit0030` | A property the generator cannot implement: not `partial`, `static`, an indexer, a `ref` return, no `get` or no `set` accessor, or an `init` accessor. |
| `AtcXamlToolkit0031` | A partial property in a file compiled with a C# version before 14. |
| `AtcXamlToolkit0033` | Code writes the field (see [Writing the field](#-writing-the-field)). |
| `AtcXamlToolkit0039` | The class does not derive from `AvaloniaObject`. |

See the [diagnostics table](Readme.md#diagnostics) for every diagnostic.

## 🔄 Compared with `[StyledProperty]`

| | `[StyledProperty]` | `[DirectProperty]` |
|---|---|---|
| Value kept in | the property system's value store | a field of the control |
| Set by styles, themes and animations | ✅ | ❌ |
| Inherited by child elements (`Inherits`) | ✅ | ❌ |
| Coercion and validation callbacks | ✅ | ❌ |
| Bindings and `PropertyChanged` | ✅ | ✅ |
| Read-only (`IsReadOnly`) | ❌ | ✅ |
| Cost of a read | a lookup in the value store | a field read |
| The attributed field | a marker the generated code does not use | the value |

The sample application has a `StepperControl` with a field, a partial property and a read-only direct property (`sample/Atc.XamlToolkit.AvaloniaSample/SampleControls/FrameworkElements/DirectPropertyComponents`).
