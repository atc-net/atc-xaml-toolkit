# 🏷️ Property metadata

The `Atc.XamlToolkit.Metadata` namespace, in the `Atc.XamlToolkit` package, describes the properties of a class for an editor that is built at run time, such as a property grid or a settings page. You mark the properties with attributes, and `PropertyMetadataDescriptor` reads them into a sorted list of `PropertyMetadataInfo`. The toolkit has no editor control of its own: the list is the input for the one you build.

## 📋 Which properties are listed

- Only public instance properties with a getter are read.
- A property is listed only when it has `[PropertyDisplay]`. Properties without it are left out.
- `[PropertyBrowsable(false)]` or `[Browsable(false)]` leaves a property out. `[PropertyBrowsable(true)]` wins over `[Browsable(false)]`.
- The attributes can also be put on an `[ObservableProperty]` field: the source generator copies them to the generated property. On any other field they are not read, and the generator reports the warning `AtcXamlToolkit0029` at the attribute.

## 🔖 Attributes

| Attribute | Constructors and properties | What it does |
|-----------|-----------------------------|--------------|
| `PropertyDisplayAttribute` | `()`, `(displayName)`, `(displayName, groupName)`, `(displayName, groupName, order)`. `GroupName`, `Order` and `Description` can also be set by name | Lists the property, with its display name, group, order in the group and description (for example for a tooltip) |
| `PropertyRangeAttribute` | `(minimum, maximum)` and `(minimum, maximum, step)`, for `double` and for `int` | The range of a number, and the step for a slider or a spin box. The values are stored as `double`; `Step` is `null` when it is not given |
| `PropertyEditorHintAttribute` | `(EditorHint hint)` | The editor to use instead of the default one for the property type |
| `PropertyBrowsableAttribute` | `(bool browsable)` | `false` leaves the property out |

All four can be used on a property or a field, once per member.

## 📝 EditorHint

| Value | Editor |
|-------|--------|
| `Default` | The default editor for the property type |
| `Slider` | A slider |
| `ColorPicker` | A color picker |
| `FilePath` | A file path picker |
| `DirectoryPath` | A folder picker |
| `MultiLineText` | A text box with more lines |
| `Password` | A password box |
| `ReadOnly` | Shown read-only |

`EditorHint.ReadOnly` is only a hint: it does not set `PropertyMetadataInfo.IsReadOnly`.

## 🔎 Reading the metadata

| Method | Returns |
|--------|---------|
| `PropertyMetadataDescriptor.GetDescriptors(Type)`, `GetDescriptors<T>()` | `IReadOnlyList<PropertyMetadataInfo>`, sorted by group name, then `Order`, then display name |
| `PropertyMetadataDescriptor.GetGroupedDescriptors(Type)` | `IReadOnlyList<(string GroupName, IReadOnlyList<PropertyMetadataInfo> Properties)>`, in the same order |

- Group names and display names are compared ordinally, so the groups come in the order of their names: `General` before `Image`.
- Each call reads the type with reflection; nothing is cached. For a type with ten described properties a call takes about 26 µs and allocates about 13 KB (`PropertyMetadataDescriptorBenchmarks`), which does not matter once per object shown. Code that calls it for every item of a long list can keep the result per type: the `PropertyMetadataInfo` objects are mutable, so give each caller copies.

## 📦 PropertyMetadataInfo

| Property | Type | Value |
|----------|------|-------|
| `PropertyName` | `string` | The name of the property |
| `DisplayName` | `string` | The display name of `[PropertyDisplay]`, else `[DisplayName]`, else the property name |
| `PropertyType` | `Type` | The type of the property |
| `GroupName` | `string` | `GroupName` of `[PropertyDisplay]`, else `[Category]`, else `"General"` |
| `Description` | `string?` | `Description` of `[PropertyDisplay]`, else `[Description]`, else an empty string |
| `Order` | `int` | `Order` of `[PropertyDisplay]`; `int.MaxValue` when it is not set |
| `IsReadOnly` | `bool` | `true` when the property has no public setter, or has `[ReadOnly(true)]` |
| `RangeMinimum`, `RangeMaximum`, `RangeStep` | `double?` | From `[PropertyRange]`, else the numeric bounds of a data annotations `[Range]`, which has no step |
| `HasRange` | `bool` | `true` when both `RangeMinimum` and `RangeMaximum` are set |
| `EditorHint` | `EditorHint` | From `[PropertyEditorHint]`, else `Default` |

`[DisplayName]`, `[Category]`, `[Description]`, `[ReadOnly]` and `[Browsable]` are the attributes of `System.ComponentModel`, so a class that already uses them needs only `[PropertyDisplay]` on top.

## 🧪 Example

```csharp
using Atc.XamlToolkit.Metadata;
using Atc.XamlToolkit.Mvvm;

public partial class CameraSettingsViewModel : ViewModelBase
{
    [ObservableProperty]
    [PropertyDisplay("Camera name", "General", 1, Description = "Shown in the title bar")]
    private string name = string.Empty;

    [ObservableProperty]
    [PropertyDisplay("Exposure", "Image", 1)]
    [PropertyRange(0.0, 10.0, 0.5)]
    [PropertyEditorHint(EditorHint.Slider)]
    private double exposure = 1.0;

    [ObservableProperty]
    [PropertyDisplay("Notes", "General", 2)]
    [PropertyEditorHint(EditorHint.MultiLineText)]
    private string notes = string.Empty;

    [PropertyDisplay("Serial number", "General", 0)]
    public string SerialNumber { get; } = "SN-0001";

    // Not listed: no [PropertyDisplay]
    public string InternalKey { get; set; } = string.Empty;

    // Not listed: hidden explicitly
    [PropertyDisplay("Debug level")]
    [PropertyBrowsable(false)]
    public int DebugLevel { get; set; }
}

public static class PropertyList
{
    public static void Print()
    {
        foreach (var (groupName, properties) in PropertyMetadataDescriptor.GetGroupedDescriptors(typeof(CameraSettingsViewModel)))
        {
            Console.WriteLine(groupName);

            foreach (var property in properties)
            {
                var range = property.HasRange
                    ? $" {property.RangeMinimum}..{property.RangeMaximum} step {property.RangeStep}"
                    : string.Empty;

                Console.WriteLine(
                    $"  {property.DisplayName} ({property.PropertyType.Name}) {property.EditorHint}{range}" +
                    (property.IsReadOnly ? " read-only" : string.Empty));
            }
        }
    }
}
```

`PropertyList.Print()` writes:

```text
General
  Serial number (String) Default read-only
  Camera name (String) Default
  Notes (String) MultiLineText
Image
  Exposure (Double) Slider 0..10 step 0.5
```

`SerialNumber` has no setter, so it is read-only.