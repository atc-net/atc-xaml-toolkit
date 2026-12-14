# Atc.XamlToolkit - Schemas for ValueConverters

This directory documents the collection of reusable and cross-platform-friendly `ValueConverters` available in **Atc.XamlToolkit**.

These converters are organized by their **input/output types**, making it easy to locate the correct one based on the data transformation needed in your XAML bindings.

---

## 🚀 Quick Start

For WPF:

```powershell
dotnet add package Atc.XamlToolkit.Wpf
```

For WinUI:

```powershell
dotnet add package Atc.XamlToolkit.WinUI
```

For Avalonia:

```powershell
 dotnet add package Atc.XamlToolkit.Avalonia
```

## 📜 XML Namespace Mapping

For WPF:

```xml
xmlns:atcToolkitValueConverters="clr-namespace:Atc.XamlToolkit.ValueConverters;assembly=Atc.XamlToolkit.Wpf"
```

For WinUI:

```xml
xmlns:atcToolkitValueConverters="using:Atc.XamlToolkit.ValueConverters"
```

For Avalonia:

```xml
xmlns:atcToolkitValueConverters="clr-namespace:Atc.XamlToolkit.ValueConverters;assembly=Atc.XamlToolkit.Avalonia"
```

WPF and Avalonia also accept the schema URL, which names no assembly (from version 4.1.1):

```xml
xmlns:atcToolkitValueConverters="https://github.com/atc-net/atc-xaml-toolkit/tree/main/schemas/value-converters"
```

The schema URL `https://github.com/atc-net/atc-xaml-toolkit/tree/main/schemas/xaml-toolkit` maps the converters together with the behaviors and `WindowCloser`, so one `xmlns` covers all three (WPF and Avalonia):

```xml
xmlns:atcToolkit="https://github.com/atc-net/atc-xaml-toolkit/tree/main/schemas/xaml-toolkit"
```

---

## 🧹 Usage

To use a converter in WPF, WinUI, or Avalonia by ResourceDictionary and key:

```xml
<UserControl.Resources>
    <ResourceDictionary>
        <atcToolkitValueConverters:BoolToVisibilityVisibleValueConverter x:Key="BoolToVisibilityVisibleValueConverter" />
    </ResourceDictionary>
</UserControl.Resources>

<!-- WPF and WinUI -->
<StackPanel Visibility="{Binding IsVisible, Converter={StaticResource BoolToVisibilityVisibleValueConverter}}" />

<!-- Avalonia -->
<StackPanel IsVisible="{Binding IsVisible, Converter={StaticResource BoolToVisibilityVisibleValueConverter}}" />
```

Or, in WPF and Avalonia, by the ValueConverter's Instance:

```xml
<!-- WPF -->
<StackPanel Visibility="{Binding IsVisible, Converter={x:Static atcToolkitValueConverters:BoolToVisibilityVisibleValueConverter.Instance}}" />

<!-- Avalonia -->
<StackPanel IsVisible="{Binding IsVisible, Converter={x:Static atcToolkitValueConverters:BoolToVisibilityVisibleValueConverter.Instance}}" />
```

WinUI XAML has no `x:Static`. In WinUI, declare the converter as a resource (in the page, or once in `App.xaml`) and use `{StaticResource}`, as shown above. This works with `{Binding}` and with `{x:Bind}`.

WinUI passes a converter a language instead of a culture. The WinUI converters use the culture of the binding's `ConverterLanguage` (for example `ConverterLanguage=da-DK`). A binding without one passes an empty language, and then they use `CultureInfo.CurrentCulture`. So does a language that names no culture.

Avalonia has no `Visibility` type: controls have a `bool` `IsVisible` property instead. So on Avalonia, the `...ToVisibility...` converters return `bool` (`true` for visible).

A value a converter cannot take, such as a `bool?` that is `null` for a `bool` converter or a value of another type, does not throw:

- `Convert` returns the platform's unset value (`DependencyProperty.UnsetValue`; on Avalonia `AvaloniaProperty.UnsetValue`). The binding then shows its `FallbackValue`, or the property's default without one.
- `ConvertBack` of a two-way converter leaves the source as it is. WPF and WinUI get `DependencyProperty.UnsetValue`, and Avalonia gets `BindingOperations.DoNothing`: for the unset value, Avalonia would set the source to its default.
- WinUI `x:Bind` casts what a converter returns to the property's type, so there the unset value fails with `InvalidCastException`. When the source can be `null`, use `{Binding}` with a `FallbackValue`, or give `x:Bind` a value of the converter's type.
- The one-way converters' `ConvertBack` throws `NotSupportedException`. On WPF, a `BoolToWidthValueConverter` parameter that is not a length throws too (see below).
- The multi-value converters return the unset value when a child binding has no value yet. Another value of the wrong type throws `UnexpectedTypeException`.

---

## #️⃣ ValueConverters - Bool to [...]

| Category                  | Type                                                    | Source → Target                         | WPF Convert Example                                   | WinUI Convert Example                                 | Avalonia Convert Example                              | ConvertBack   |
|---------------------------|---------------------------------------------------------|-----------------------------------------|-------------------------------------------------------|-------------------------------------------------------|-------------------------------------------------------|---------------|
| Bool → Bool               | `BoolToInverseBoolValueConverter`                       | bool → bool                             | True → False<br/>False → True                         | True → False<br/>False → True                         | True → False<br/>False → True                         | ✅            |
| Bool → Visibility         | `BoolToVisibilityCollapsedValueConverter`               | bool → Visibility (Avalonia: bool)      | True → Collapsed<br/>False → Visible                  | True → Collapsed<br/>False → Visible                  | True → False<br/>False → True                         | ✅            |
| Bool → Visibility         | `BoolToVisibilityVisibleValueConverter`                 | bool → Visibility (Avalonia: bool)      | True → Visible<br/>False → Collapsed                  | True → Visible<br/>False → Collapsed                  | True → True<br/>False → False                         | ✅            |
| Bool → Width              | `BoolToWidthValueConverter`                             | bool + param → double                   | True + 10 → 10<br/>True + Auto → NaN (Auto)<br/>False → 0 | True + 10 → 10<br/>True + Auto → NaN (Auto)<br/>False → 0 | True + 10 → 10<br/>True + Auto → NaN (Auto)<br/>False → 0 | Not supported |
| Bool[] → Bool             | `MultiBoolToBoolValueConverter`                         | bool[] → bool                           | All True → True (AND)<br/>One True → True (OR)        | `x:Bind` `And(a, b)` / `Or(a, b)` (2 to 4 values)    | All True → True (AND)<br/>One True → True (OR)        | Not supported |
| Bool[] → Visibility       | `MultiBoolToVisibilityVisibleValueConverter`            | bool[] → Visibility (Avalonia: bool)    | All True → Visible (AND)<br/>One True → Visible (OR)  | `x:Bind` `And(a, b)` / `Or(a, b)` (2 to 4 values)    | All True → True (AND)<br/>One True → True (OR)        | Not supported |

`BoolToWidthValueConverter` reads the width from the `ConverterParameter`. No parameter, or `Auto`, gives `NaN`, which is `Auto` for a `Width`. WPF reads the parameter with its `LengthConverter`, so units such as `1in` work there too. WinUI and Avalonia read a plain number (invariant culture).

A parameter the converter cannot read is a mistake in the XAML. WPF throws `FormatException` for it, so the mistake shows: not when the window opens, but the first time the value is `true`, as `false` gives 0 without reading the parameter. WinUI and Avalonia return 0 instead, which hides the element, and they do so for a width with a unit, such as `1in`, too.

### Multi-value converters: AND or OR

`MultiBoolToBoolValueConverter` and `MultiBoolToVisibilityVisibleValueConverter` combine all values with AND or with OR:

- The `ConverterParameter` picks the operator for one binding: `AND` or `OR` (case is ignored), or a `BooleanOperatorType` value.
- Without a parameter, or with any other value, the converter uses its `DefaultOperator` property. It is of type `Atc.BooleanOperatorType` and is `AND` unless you set it.

WinUI has no `MultiBinding`. There, `x:Bind` calls the static functions `And` and `Or` of the two converters instead, with two, three or four `bool` values (see below).

WPF:

```xml
<!-- Enabled when HasChanges OR IsNew is true -->
<Button Content="Save">
    <Button.IsEnabled>
        <MultiBinding Converter="{x:Static atcToolkitValueConverters:MultiBoolToBoolValueConverter.Instance}" ConverterParameter="OR">
            <Binding Path="HasChanges" />
            <Binding Path="IsNew" />
        </MultiBinding>
    </Button.IsEnabled>
</Button>
```

Avalonia:

```xml
<!-- Enabled when HasChanges OR IsNew is true -->
<Button Content="Save">
    <Button.IsEnabled>
        <MultiBinding Converter="{x:Static atcToolkitValueConverters:MultiBoolToBoolValueConverter.Instance}" ConverterParameter="OR">
            <Binding Path="HasChanges" />
            <Binding Path="IsNew" />
        </MultiBinding>
    </Button.IsEnabled>
</Button>
```

WinUI, with `xmlns:atcToolkitValueConverters="using:Atc.XamlToolkit.ValueConverters"`:

```xml
<!-- Enabled when HasChanges OR IsNew is true -->
<Button
    Content="Save"
    IsEnabled="{x:Bind atcToolkitValueConverters:MultiBoolToBoolValueConverter.Or(ViewModel.HasChanges, ViewModel.IsNew), Mode=OneWay}" />

<!-- Visible when IsLoaded AND HasItems are true -->
<ListView Visibility="{x:Bind atcToolkitValueConverters:MultiBoolToVisibilityVisibleValueConverter.And(ViewModel.IsLoaded, ViewModel.HasItems), Mode=OneWay}" />
```

- The values must be `bool`: `x:Bind` does not convert a `bool?`, such as `CheckBox.IsChecked`, to `bool`.
- `x:Bind` picks the function by the number of values, so there is one `And` and one `Or` for each count from two to four.

To change the default for many bindings, declare your own instance as a resource. Do not change `DefaultOperator` on the shared `Instance`.

```xml
<atcToolkitValueConverters:MultiBoolToVisibilityVisibleValueConverter x:Key="AnyTrueToVisibleConverter" DefaultOperator="OR" />
```

---

## #️⃣ ValueConverters - String to [...]

| Category                  | Type                                                    | Source → Target                         | WPF Convert Example                                   | WinUI Convert Example                                 | Avalonia Convert Example                              | ConvertBack   |
|---------------------------|---------------------------------------------------------|-----------------------------------------|-------------------------------------------------------|-------------------------------------------------------|-------------------------------------------------------|---------------|
| String → Bool             | `StringNullOrEmptyToBoolValueConverter`                 | string → bool                           | null/empty → True<br/>"text" → False                  | null/empty → True<br/>"text" → False                  | null/empty → True<br/>"text" → False                  | Not supported |
| String → Bool             | `StringNullOrEmptyToInverseBoolValueConverter`          | string → bool                           | null/empty → False<br/>"text" → True                  | null/empty → False<br/>"text" → True                  | null/empty → False<br/>"text" → True                  | Not supported |
| String → Visibility       | `StringNullOrEmptyToVisibilityVisibleValueConverter`    | string → Visibility (Avalonia: bool)    | null/empty → Visible<br/>"text" → Collapsed           | null/empty → Visible<br/>"text" → Collapsed           | null/empty → True<br/>"text" → False                  | Not supported |
| String → Visibility       | `StringNullOrEmptyToVisibilityCollapsedValueConverter`  | string → Visibility (Avalonia: bool)    | null/empty → Collapsed<br/>"text" → Visible           | null/empty → Collapsed<br/>"text" → Visible           | null/empty → False<br/>"text" → True                  | Not supported |
| Int? ↔ String             | `NullableIntToStringValueConverter`                     | int? → string                           | null → ""<br/>123 → "123"<br/>-456 → "-456"           | null → ""<br/>123 → "123"<br/>-456 → "-456"           | null → ""<br/>123 → "123"<br/>-456 → "-456"           | ✅ string → int? |
| String → String           | `ToLowerValueConverter`                                 | string → string                         | "HELLO" → "hello"<br/>"World" → "world"               | "HELLO" → "hello"<br/>"World" → "world"               | "HELLO" → "hello"<br/>"World" → "world"               | Not supported |
| String → String           | `ToUpperValueConverter`                                 | string → string                         | "hello" → "HELLO"<br/>"World" → "WORLD"               | "hello" → "HELLO"<br/>"World" → "WORLD"               | "hello" → "HELLO"<br/>"World" → "WORLD"               | Not supported |

### String Converter Usage Examples

#### Example 1: Show/Hide UI based on string content

**WPF:**

```xml
<!-- Show TextBlock only if Name is not empty (using Visibility) -->
<TextBlock
    Text="Name is provided"
    Visibility="{Binding Name, Converter={x:Static atcToolkitValueConverters:StringNullOrEmptyToVisibilityCollapsedValueConverter.Instance}}" />
```

**Avalonia:**

```xml
<!-- Show TextBlock only if Name is not empty (using IsVisible) -->
<TextBlock
    Text="Name is provided"
    IsVisible="{Binding Name, Converter={x:Static atcToolkitValueConverters:StringNullOrEmptyToInverseBoolValueConverter.Instance}}" />
```

#### Example 2: Convert text to uppercase in binding

**WPF and Avalonia:**

```xml
<!-- Display username in uppercase -->
<TextBlock
    Text="{Binding UserName, Converter={x:Static atcToolkitValueConverters:ToUpperValueConverter.Instance}}" />
```

#### Example 3: Show placeholder when string is empty

**WPF:**

```xml
<!-- Show placeholder text when input is empty -->
<TextBlock
    Text="Enter your name..."
    Visibility="{Binding UserInput, Converter={x:Static atcToolkitValueConverters:StringNullOrEmptyToVisibilityVisibleValueConverter.Instance}}" />
```

**Avalonia:**

```xml
<!-- Show placeholder text when input is empty -->
<TextBlock
    Text="Enter your name..."
    IsVisible="{Binding UserInput, Converter={x:Static atcToolkitValueConverters:StringNullOrEmptyToBoolValueConverter.Instance}}" />
```

#### Example 4: Two-way binding for nullable integer input

The `NullableIntToStringValueConverter` converts a nullable integer in the view model to the text in the view, and the text back, so a numeric input field can be left empty.

> Its former name, `StringToNullableIntValueConverter`, had the direction the wrong way round: the converter goes from `int?` to `string`. The former name is removed; XAML that used it uses `NullableIntToStringValueConverter` instead, which converts the same way.

**WPF:**

```xml
<!-- Two-way binding for age input (nullable integer) -->
<TextBox
    Text="{Binding Age,
           Converter={x:Static atcToolkitValueConverters:NullableIntToStringValueConverter.Instance},
           UpdateSourceTrigger=PropertyChanged,
           Mode=TwoWay}" />

<!-- Display the age, or a text when it is null -->
<TextBlock>
    <Run Text="Age: " />
    <Run Text="{Binding Age, Mode=OneWay, TargetNullValue='Not specified'}" />
</TextBlock>
```

**WinUI:**

```xml
<Page.Resources>
    <atcToolkitValueConverters:NullableIntToStringValueConverter x:Key="NullableIntToStringConverter" />
</Page.Resources>

<!-- Two-way binding for quantity input -->
<TextBox
    Text="{x:Bind ViewModel.Quantity,
           Converter={StaticResource NullableIntToStringConverter},
           Mode=TwoWay,
           UpdateSourceTrigger=PropertyChanged}" />
```

**Avalonia:**

```xml
<!-- Two-way binding for score input -->
<TextBox
    Text="{Binding Score,
           Converter={x:Static atcToolkitValueConverters:NullableIntToStringValueConverter.Instance},
           Mode=TwoWay}" />

<!-- Display the score, or a text when it is null -->
<TextBlock Text="{Binding Score, TargetNullValue='No score'}" />
```

**Key Features:**
- **ConvertBack Support**: Full two-way binding support for seamless ViewModel integration
- **Null Handling**: `null` shows as an empty text, and empty or white-space text converts back to `null`, allowing optional numeric fields
- **Culture-Aware**: Formats and parses with the culture the binding passes (WinUI: the binding's `ConverterLanguage`, else `CultureInfo.CurrentCulture`)
- **Whole numbers only**: The text is read with `NumberStyles.Integer`, so white space around the number and a leading sign are allowed, and a decimal point, a thousands separator, an exponent or any other character is not. Nothing is removed from the text first, so "12.5" is never read as 125.
- **Text that is not a whole number**, such as "12a", "12.5", or a lone "-" while a negative number is typed:
  - WPF: a conversion error, as in a binding to an `int?` without a converter. The source keeps its value, the text stays as typed, and the error is shown.
  - Avalonia: a binding error (a `BindingNotification`), with the same result.
  - WinUI: `null`. x:Bind casts what `ConvertBack` returns to the source's type, so no value can leave the source as it is.
  - The typed `ConvertBack(string, object?, CultureInfo)`, called from code, returns `null`.

---

## #️⃣ ValueConverters - Null to [...]

| Category                  | Type                                                    | Source → Target                         | WPF Convert Example                                   | WinUI Convert Example                                 | Avalonia Convert Example                              | ConvertBack   |
|---------------------------|---------------------------------------------------------|-----------------------------------------|-------------------------------------------------------|-------------------------------------------------------|-------------------------------------------------------|---------------|
| Null → Visibility         | `NullToVisibilityCollapsedValueConverter`               | object? → Visibility (Avalonia: bool)   | null → Collapsed<br/>value → Visible                  | null → Collapsed<br/>value → Visible                  | null → False<br/>value → True                         | ✅            |
| Null → Visibility         | `NullToVisibilityVisibleValueConverter`                 | object? → Visibility (Avalonia: bool)   | null → Visible<br/>value → Collapsed                  | null → Visible<br/>value → Collapsed                  | null → True<br/>value → False                         | ✅            |

### Null Converter Usage Examples

#### Example 1: Show loading indicator when data is null

**WPF:**

```xml
<!-- Show loading indicator only when CurrentUser is null -->
<ProgressBar
    IsIndeterminate="True"
    Height="20"
    Visibility="{Binding CurrentUser, Converter={x:Static atcToolkitValueConverters:NullToVisibilityVisibleValueConverter.Instance}}" />

<!-- Show user details only when CurrentUser is NOT null -->
<StackPanel
    Visibility="{Binding CurrentUser, Converter={x:Static atcToolkitValueConverters:NullToVisibilityCollapsedValueConverter.Instance}}">
    <TextBlock Text="{Binding CurrentUser.Name}" />
    <TextBlock Text="{Binding CurrentUser.Email}" />
</StackPanel>
```

**Avalonia:**

```xml
<!-- Show loading spinner only when CurrentUser is null -->
<ProgressBar
    IsIndeterminate="True"
    IsVisible="{Binding CurrentUser, Converter={x:Static atcToolkitValueConverters:NullToVisibilityVisibleValueConverter.Instance}}" />

<!-- Show user details only when CurrentUser is NOT null -->
<StackPanel
    IsVisible="{Binding CurrentUser, Converter={x:Static atcToolkitValueConverters:NullToVisibilityCollapsedValueConverter.Instance}}">
    <TextBlock Text="{Binding CurrentUser.Name}" />
    <TextBlock Text="{Binding CurrentUser.Email}" />
</StackPanel>
```

#### Example 2: Show placeholder when item is not selected

**WPF:**

```xml
<!-- Show "No selection" message when SelectedItem is null -->
<TextBlock
    Text="No item selected. Please select an item from the list."
    Visibility="{Binding SelectedItem, Converter={x:Static atcToolkitValueConverters:NullToVisibilityVisibleValueConverter.Instance}}" />
```

**Avalonia:**

```xml
<!-- Show "No selection" message when SelectedItem is null -->
<TextBlock
    Text="No item selected. Please select an item from the list."
    IsVisible="{Binding SelectedItem, Converter={x:Static atcToolkitValueConverters:NullToVisibilityVisibleValueConverter.Instance}}" />
```

#### Example 3: Conditional UI based on optional data

**WPF:**

```xml
<!-- Show edit button only when EditableDocument is loaded (not null) -->
<Button
    Content="Edit Document"
    Visibility="{Binding EditableDocument, Converter={x:Static atcToolkitValueConverters:NullToVisibilityCollapsedValueConverter.Instance}}" />
```

**WinUI:**

```xml
<Page.Resources>
    <atcToolkitValueConverters:NullToVisibilityCollapsedValueConverter x:Key="NullToVisibilityCollapsedValueConverter" />
</Page.Resources>

<!-- Show edit button only when EditableDocument is loaded (not null) -->
<Button
    Content="Edit Document"
    Visibility="{Binding EditableDocument, Converter={StaticResource NullToVisibilityCollapsedValueConverter}}" />
```

---