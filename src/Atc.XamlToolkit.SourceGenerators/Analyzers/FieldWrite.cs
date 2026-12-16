namespace Atc.XamlToolkit.SourceGenerators.Analyzers;

/// <summary>
/// How a field reference writes the field, as <see cref="ObservablePropertyFieldWriteAnalyzer"/> tells writes apart:
/// a property can take the place of the field in a write of its value, not in a write in place.
/// </summary>
internal enum FieldWrite
{
    /// <summary>
    /// Not a write: the field is read.
    /// </summary>
    None,

    /// <summary>
    /// The field gets a value: assigned, incremented or deconstructed into. A property can take that.
    /// </summary>
    Value,

    /// <summary>
    /// The field is changed in place: passed by ref or out, or a field or property of it set when it is a struct.
    /// A property cannot take that, as it gives a copy of the value.
    /// </summary>
    InPlace,
}