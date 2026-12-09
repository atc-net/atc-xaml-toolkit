namespace Atc.XamlToolkit.SourceGenerators.Factories;

internal static class SimpleTypeFactory
{
    /// <summary>
    /// Creates the default value of a property of a known value type that states none.
    /// </summary>
    /// <param name="type">The short name of the type, which the value is chosen by.</param>
    /// <param name="xamlPlatform">The platform of the project.</param>
    /// <param name="qualifiedType">The type as generated code writes it, for a value written in terms of the type itself; the short name when not given.</param>
    /// <returns>The default value as C# code; null for a type that is not known.</returns>
    [SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK.")]
    internal static string? CreateDefaultValueAsStrForType(
        string type,
        XamlPlatform xamlPlatform = XamlPlatform.Wpf,
        string? qualifiedType = null)
    {
        var t = qualifiedType ?? type;

        return type switch
        {
            // Primitive types
            "bool" => xamlPlatform == XamlPlatform.Avalonia ? "false" : QualifiedNames.BooleanBoxes + ".FalseBox",
            "byte" => "(byte)0",
            "sbyte" => "(sbyte)0",
            "char" => "'\\0'",
            "decimal" => "0m",
            "double" => "0d",
            "float" => "0f",
            "int" => "0",
            "uint" => "0U",
            "short" => "(short)0",
            "ushort" => "(ushort)0",
            "long" => "0L",
            "ulong" => "0UL",
            "nint" => $"{t}.Zero",
            "nuint" => $"{t}.Zero",

            // System structs
            "Guid" => $"{t}.Empty",
            "DateTime" => $"{t}.MinValue",
            "DateTimeOffset" => $"{t}.MinValue",
            "TimeSpan" => $"{t}.Zero",

            // WPF / WinUI core structs
            "Color" => (xamlPlatform == XamlPlatform.WinUI ? QualifiedNames.WinUIColors : "Colors") + ".Transparent",
            "Point" => $"new {t}(0, 0)",
            "Rect" => $"{t}.Empty",
            "Size" => $"{t}.Empty",
            "Thickness" => $"new {t}(0)",
            "Vector" => $"new {t}(0, 0)",
            "CornerRadius" => $"new {t}(0)",
            "Matrix" => $"{t}.Identity",
            "Matrix3D" => $"{t}.Identity",
            "Point3D" => $"new {t}(0, 0, 0)",
            "Vector3D" => $"new {t}(0, 0, 0)",
            "Quaternion" => $"{t}.Identity",
            "Rect3D" => $"{t}.Empty",
            "Int32Rect" => $"{t}.Empty",
            "Duration" => $"{t}.Automatic",
            "GridLength" => $"{t}.Auto",

            // Only WPF has FontStretches and FontStyles: elsewhere they are enums, and so is
            // Avalonia's FontWeight.
            "FontStretch" => xamlPlatform == XamlPlatform.Wpf ? "FontStretches.Normal" : $"{t}.Normal",
            "FontStyle" => xamlPlatform == XamlPlatform.Wpf ? "FontStyles.Normal" : $"{t}.Normal",
            "FontWeight" => xamlPlatform switch
            {
                XamlPlatform.Wpf => "FontWeights.Normal",
                XamlPlatform.WinUI => QualifiedNames.WinUIFontWeights + ".Normal",
                _ => $"{t}.Normal",
            },

            // Common enums (layout / visibility / flow)
            "HorizontalAlignment" => $"{t}.Left",
            "VerticalAlignment" => $"{t}.Top",
            "FlowDirection" => $"{t}.LeftToRight",
            "Orientation" => $"{t}.Horizontal",
            "TextAlignment" => $"{t}.Left",
            "TextWrapping" => $"{t}.NoWrap",
            "Dock" => $"{t}.Left",
            "Visibility" => $"{t}.Visible",
            "ScrollBarVisibility" => $"{t}.Auto",
            "ResizeMode" => $"{t}.CanResize",
            "WindowState" => $"{t}.Normal",

            // Media / drawing enums
            "Stretch" => $"{t}.None",
            "AlignmentX" => $"{t}.Center",
            "AlignmentY" => $"{t}.Center",
            "BitmapScalingMode" => $"{t}.Unspecified",
            "PenLineCap" => $"{t}.Flat",
            "PenLineJoin" => $"{t}.Miter",
            "FillRule" => $"{t}.EvenOdd",
            "SweepDirection" => $"{t}.Counterclockwise",

            // Custom enums
            "ImageLocation" => $"{t}.None",

            _ => null,
        };
    }
}