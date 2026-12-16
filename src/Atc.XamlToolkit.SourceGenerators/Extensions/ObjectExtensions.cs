namespace Atc.XamlToolkit.SourceGenerators.Extensions;

internal static class ObjectExtensions
{
    [SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK.")]
    public static string? TransformDefaultValueIfNeeded(
        this object? defaultValue,
        string type,
        XamlPlatform xamlPlatform,
        string? qualifiedType = null)
    {
        if (defaultValue is null)
        {
            return null;
        }

        var strDefaultValue = defaultValue
            .ToString()?
            .EnsureNoNameof() ?? string.Empty;

        if (type.Contains("<"))
        {
            var sa = strDefaultValue.Split(';');

            if (type.Contains("List"))
            {
                var listElements = string.Join(", ", sa.Select(x => $"\"{x.Trim()}\""));
                return $"new {QualifiedNames.ListOfString} {{ {listElements} }}";
            }
        }

        var parts = type.Split('.');
        var lastPart = parts[parts.Length - 1].RemoveNullableSuffix();

        // A constant the type does not have, such as NaN on a uint, is reported as
        // AtcXamlToolkit0028. The default of the type keeps that error the only one.
        if (DefaultValueConstants.IsMissingOn(lastPart, strDefaultValue))
        {
            return SimpleTypeFactory.CreateDefaultValueAsStrForType(type, xamlPlatform, qualifiedType);
        }

        switch (lastPart)
        {
            case "bool":
                // Avalonia doesn't use BooleanBoxes, only WPF/WinUI do
                if (xamlPlatform != XamlPlatform.Avalonia)
                {
                    strDefaultValue = strDefaultValue.ToLowerInvariant() switch
                    {
                        "true" => QualifiedNames.BooleanBoxes + ".TrueBox",
                        "false" => QualifiedNames.BooleanBoxes + ".FalseBox",
                        _ => strDefaultValue,
                    };
                }
                else
                {
                    strDefaultValue = strDefaultValue.ToLowerInvariant();
                }

                break;
            case "decimal":
                if (DefaultValueConstants.IsConstantOf(lastPart, strDefaultValue))
                {
                    strDefaultValue = "decimal." + strDefaultValue;
                }
                else if (!strDefaultValue.Contains("decimal."))
                {
                    strDefaultValue = strDefaultValue.Length == 0
                        ? SimpleTypeFactory.CreateDefaultValueAsStrForType(type, xamlPlatform)
                        : strDefaultValue.Replace(',', '.');

                    if (strDefaultValue is not null &&
                        !strDefaultValue.EndsWith("m", StringComparison.Ordinal))
                    {
                        strDefaultValue += "m";
                    }
                }

                break;
            case "double":
                if (DefaultValueConstants.IsConstantOf(lastPart, strDefaultValue))
                {
                    strDefaultValue = "double." + strDefaultValue;
                }
                else if (!strDefaultValue.Contains("double."))
                {
                    if (strDefaultValue == double.MinValue.ToString(CultureInfo.InvariantCulture))
                    {
                        strDefaultValue = "double.MinValue";
                    }
                    else if (strDefaultValue == double.MaxValue.ToString(CultureInfo.InvariantCulture))
                    {
                        strDefaultValue = "double.MaxValue";
                    }
                    else
                    {
                        strDefaultValue = strDefaultValue.Length == 0
                            ? SimpleTypeFactory.CreateDefaultValueAsStrForType(type, xamlPlatform)
                            : strDefaultValue.Replace(',', '.');

                        if (strDefaultValue is not null &&
                            !strDefaultValue.EndsWith("d", StringComparison.Ordinal))
                        {
                            strDefaultValue += "d";
                        }
                    }
                }

                break;
            case "float":
                if (DefaultValueConstants.IsConstantOf(lastPart, strDefaultValue))
                {
                    strDefaultValue = "float." + strDefaultValue;
                }
                else if (!strDefaultValue.Contains("float."))
                {
                    if (strDefaultValue == float.MinValue.ToString(CultureInfo.InvariantCulture))
                    {
                        strDefaultValue = "float.MinValue";
                    }
                    else if (strDefaultValue == float.MaxValue.ToString(CultureInfo.InvariantCulture))
                    {
                        strDefaultValue = "float.MaxValue";
                    }
                    else
                    {
                        strDefaultValue = strDefaultValue.Length == 0
                            ? SimpleTypeFactory.CreateDefaultValueAsStrForType(type, xamlPlatform)
                            : strDefaultValue.Replace(',', '.');

                        if (strDefaultValue is not null &&
                            !strDefaultValue.EndsWith("f", StringComparison.Ordinal))
                        {
                            strDefaultValue += "f";
                        }
                    }
                }

                break;
            case "uint":
                if (DefaultValueConstants.IsConstantOf(lastPart, strDefaultValue))
                {
                    strDefaultValue = "uint." + strDefaultValue;
                }
                else if (!strDefaultValue.Contains("uint."))
                {
                    if (strDefaultValue == uint.MinValue.ToString(CultureInfo.InvariantCulture))
                    {
                        strDefaultValue = "uint.MinValue";
                    }
                    else if (strDefaultValue == uint.MaxValue.ToString(CultureInfo.InvariantCulture))
                    {
                        strDefaultValue = "uint.MaxValue";
                    }
                    else
                    {
                        if (strDefaultValue.Length == 0)
                        {
                            strDefaultValue = SimpleTypeFactory.CreateDefaultValueAsStrForType(type, xamlPlatform);
                        }
                        else if (!strDefaultValue.EndsWith("U", StringComparison.Ordinal))
                        {
                            strDefaultValue += "U";
                        }
                    }
                }

                break;
            case "ulong":
                if (DefaultValueConstants.IsConstantOf(lastPart, strDefaultValue))
                {
                    strDefaultValue = "ulong." + strDefaultValue;
                }
                else if (!strDefaultValue.Contains("ulong."))
                {
                    if (strDefaultValue == ulong.MinValue.ToString(CultureInfo.InvariantCulture))
                    {
                        strDefaultValue = "ulong.MinValue";
                    }
                    else if (strDefaultValue == ulong.MaxValue.ToString(CultureInfo.InvariantCulture))
                    {
                        strDefaultValue = "ulong.MaxValue";
                    }
                    else
                    {
                        if (strDefaultValue.Length == 0)
                        {
                            strDefaultValue = SimpleTypeFactory.CreateDefaultValueAsStrForType(type, xamlPlatform);
                        }
                        else if (!strDefaultValue.EndsWith("UL", StringComparison.Ordinal))
                        {
                            strDefaultValue += "UL";
                        }
                    }
                }

                break;
            case "int" or "long":
                if (strDefaultValue.Length == 0)
                {
                    strDefaultValue = "0";
                }
                else if (DefaultValueConstants.IsConstantOf(lastPart, strDefaultValue))
                {
                    strDefaultValue = lastPart + "." + strDefaultValue;
                }

                // A boxed int is not a valid default value for a long property.
                if (lastPart == "long" &&
                    long.TryParse(strDefaultValue, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _))
                {
                    strDefaultValue += "L";
                }

                break;
            case "nint" or "nuint":
                if (strDefaultValue.Length == 0)
                {
                    strDefaultValue = SimpleTypeFactory.CreateDefaultValueAsStrForType(type, xamlPlatform);
                }
                else if (DefaultValueConstants.IsConstantOf(lastPart, strDefaultValue))
                {
                    strDefaultValue = lastPart + "." + strDefaultValue;
                }
                else if (long.TryParse(strDefaultValue, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _))
                {
                    // A boxed int is not a valid default value for a native-sized integer property.
                    strDefaultValue = $"({lastPart}){strDefaultValue}";
                }

                break;
            case "char":
                if (strDefaultValue.Length == 0)
                {
                    strDefaultValue = SimpleTypeFactory.CreateDefaultValueAsStrForType(type, xamlPlatform);
                }
                else if (!(strDefaultValue.Length > 2 &&
                           strDefaultValue.StartsWith("'", StringComparison.Ordinal) &&
                           strDefaultValue.EndsWith("'", StringComparison.Ordinal)))
                {
                    strDefaultValue = $"'{strDefaultValue}'";
                }

                break;
            case "string":
                strDefaultValue = strDefaultValue.Length == 0
                    ? "string.Empty"
                    : $"\"{strDefaultValue}\"";
                break;

            case "byte":
                if (strDefaultValue.Length == 0)
                {
                    strDefaultValue = SimpleTypeFactory.CreateDefaultValueAsStrForType(type, xamlPlatform);
                }
                else if (DefaultValueConstants.IsConstantOf(lastPart, strDefaultValue))
                {
                    strDefaultValue = lastPart + "." + strDefaultValue;
                }
                else if (!strDefaultValue.StartsWith("(byte)", StringComparison.Ordinal))
                {
                    strDefaultValue = "(byte)" + strDefaultValue;
                }

                break;
            case "sbyte":
                if (strDefaultValue.Length == 0)
                {
                    strDefaultValue = SimpleTypeFactory.CreateDefaultValueAsStrForType(type, xamlPlatform);
                }
                else if (DefaultValueConstants.IsConstantOf(lastPart, strDefaultValue))
                {
                    strDefaultValue = lastPart + "." + strDefaultValue;
                }
                else if (!strDefaultValue.StartsWith("(sbyte)", StringComparison.Ordinal))
                {
                    strDefaultValue = "(sbyte)" + strDefaultValue;
                }

                break;
            case "short":
                if (strDefaultValue.Length == 0)
                {
                    strDefaultValue = SimpleTypeFactory.CreateDefaultValueAsStrForType(type, xamlPlatform);
                }
                else if (DefaultValueConstants.IsConstantOf(lastPart, strDefaultValue))
                {
                    strDefaultValue = lastPart + "." + strDefaultValue;
                }
                else if (!strDefaultValue.StartsWith("(short)", StringComparison.Ordinal))
                {
                    strDefaultValue = "(short)" + strDefaultValue;
                }

                break;
            case "ushort":
                if (strDefaultValue.Length == 0)
                {
                    strDefaultValue = SimpleTypeFactory.CreateDefaultValueAsStrForType(type, xamlPlatform);
                }
                else if (DefaultValueConstants.IsConstantOf(lastPart, strDefaultValue))
                {
                    strDefaultValue = lastPart + "." + strDefaultValue;
                }
                else if (!strDefaultValue.StartsWith("(ushort)", StringComparison.Ordinal))
                {
                    strDefaultValue = "(ushort)" + strDefaultValue;
                }

                break;

            case "Color":
            {
                if (!strDefaultValue.Contains("Colors."))
                {
                    var colors = GetColorsTypeName(xamlPlatform);
                    strDefaultValue = strDefaultValue.Length == 0
                        ? $"{colors}.DeepPink"
                        : $"{colors}.{strDefaultValue}";
                }

                break;
            }

            case "Brush":
            case "SolidColorBrush":
            {
                if (xamlPlatform == XamlPlatform.Wpf)
                {
                    if (!strDefaultValue.Contains("Brushes."))
                    {
                        strDefaultValue = strDefaultValue.Length == 0
                            ? "Brushes.DeepPink"
                            : $"Brushes.{strDefaultValue}";
                    }
                }
                else
                {
                    if (!strDefaultValue.Contains("new SolidColorBrush(Colors."))
                    {
                        var colors = GetColorsTypeName(xamlPlatform);
                        strDefaultValue = strDefaultValue.Length == 0
                            ? $"new SolidColorBrush({colors}.DeepPink)"
                            : $"new SolidColorBrush({colors}.{strDefaultValue})";
                    }
                }

                break;
            }

            case "FontFamily":
            {
                // Written as the property's own type, so a FontFamily of the consumer cannot take its place.
                var fontFamilyType = (qualifiedType ?? lastPart).RemoveNullableSuffix();
                strDefaultValue = strDefaultValue.Length == 0
                    ? $"new {fontFamilyType}(\"Arial\")"
                    : $"new {fontFamilyType}(\"{strDefaultValue}\")";
                break;
            }
        }

        return strDefaultValue;
    }

    /// <summary>
    /// WinUI's Colors is not in the namespace of its Color, which the generated file imports.
    /// </summary>
    private static string GetColorsTypeName(XamlPlatform xamlPlatform)
        => xamlPlatform == XamlPlatform.WinUI
            ? QualifiedNames.WinUIColors
            : "Colors";

    public static string? EnsureNoNameof(this object? value)
    {
        if (value is null ||
            !value.ToString().StartsWith("nameof", StringComparison.Ordinal))
        {
            return value?.ToString();
        }

        return value
            .ToString()
            .Replace("nameof(", string.Empty)
            .Replace(")", string.Empty);
    }

    public static string? EnsureNameof(this object? value)
    {
        if (value is null ||
            value.ToString().Contains("nameof"))
        {
            return value?.ToString();
        }

        return $"nameof({value})";
    }
}