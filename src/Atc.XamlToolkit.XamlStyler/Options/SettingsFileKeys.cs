namespace Atc.XamlToolkit.XamlStyler.Options;

/// <summary>
/// The keys of a <c>Settings.XamlStyler</c> file: the setting names <see cref="XamlStylerOptions"/> reads, the C#
/// property names that differ from them, and the keys only the XAML Styler extension for Visual Studio uses.
/// Keys are matched without regard to case, as the settings are read.
/// </summary>
internal static class SettingsFileKeys
{
    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private static readonly PropertyInfo[] SettingProperties = typeof(XamlStylerOptions)
        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
        .Where(property => property.GetCustomAttribute<JsonPropertyNameAttribute>() is not null)
        .ToArray();

    private static readonly Dictionary<string, PropertyInfo> PropertyBySettingKey = SettingProperties
        .ToDictionary(GetSettingKey, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The properties named otherwise than their setting, such as ThicknessStyle (ThicknessSeparator).
    /// </summary>
    private static readonly Dictionary<string, PropertyInfo> PropertyByOtherName = SettingProperties
        .Where(property => !string.Equals(property.Name, GetSettingKey(property), StringComparison.OrdinalIgnoreCase))
        .ToDictionary(property => property.Name, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The extension reads these as well. They matter only inside Visual Studio (FormatOnSave,
    /// SaveAndCloseOnFormat), or are an option of XamlStylerSettingsResolver here (SearchToDriveRoot).
    /// </summary>
    private static readonly HashSet<string> ExtensionOnlyKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "FormatOnSave",
        "SaveAndCloseOnFormat",
        "SearchToDriveRoot",
    };

    /// <summary>
    /// Gets the setting names, as a <c>Settings.XamlStyler</c> file writes them.
    /// </summary>
    public static IReadOnlyList<string> SettingKeys { get; } = SettingProperties
        .Select(GetSettingKey)
        .ToArray();

    /// <summary>
    /// Gets the setting a key of the file sets: the key itself, or the setting whose C# property has that name.
    /// </summary>
    /// <param name="key">A key of the file.</param>
    /// <returns>The setting name, or <see langword="null"/> for a key that sets nothing.</returns>
    public static string? FindSettingKey(string key)
    {
        if (PropertyBySettingKey.TryGetValue(key, out var property) ||
            PropertyByOtherName.TryGetValue(key, out property))
        {
            return GetSettingKey(property);
        }

        return null;
    }

    /// <summary>
    /// Describes the keys of a file that are not used as written: keys that are not a setting, and settings
    /// written with their C# property name.
    /// </summary>
    /// <param name="keys">The keys of the file, in its order.</param>
    /// <returns>One note per such key; empty when every key is a setting name.</returns>
    public static IReadOnlyList<string> DescribeUnusualKeys(
        IReadOnlyCollection<string> keys)
    {
        var notes = new List<string>();

        foreach (var key in keys)
        {
            if (PropertyBySettingKey.ContainsKey(key) || ExtensionOnlyKeys.Contains(key))
            {
                continue;
            }

            if (!PropertyByOtherName.TryGetValue(key, out var property))
            {
                notes.Add($"'{key}' is not a XAML Styler setting, so it is ignored.");
                continue;
            }

            var settingKey = GetSettingKey(property);
            notes.Add(keys.Contains(settingKey, StringComparer.OrdinalIgnoreCase)
                ? $"'{key}' is ignored: it is the C# name of '{settingKey}', which the file also sets."
                : $"'{key}' is read as '{settingKey}', the name of that setting in the file. The XAML Styler extension for Visual Studio knows only '{settingKey}'.");
        }

        return notes;
    }

    /// <summary>
    /// Sets the settings a file writes with their C# property name, such as <c>ThicknessStyle</c>, unless it also
    /// writes them with their setting name, which then wins.
    /// </summary>
    /// <param name="json">The JSON text of the file, already read into <paramref name="options"/>.</param>
    /// <param name="options">The options to set.</param>
    /// <param name="serializerOptions">The options the file was read with.</param>
    /// <exception cref="JsonException">A value has the wrong type for its setting.</exception>
    public static void ApplyOtherNames(
        string json,
        XamlStylerOptions options,
        JsonSerializerOptions serializerOptions)
    {
        // Most files use the setting names only; they are not read a second time.
        if (!PropertyByOtherName.Keys.Any(name => json.ContainsOrdinalIgnoreCase(name)))
        {
            return;
        }

        using var document = JsonDocument.Parse(json, DocumentOptions);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        var keys = document.RootElement
            .EnumerateObject()
            .Select(property => property.Name)
            .ToList();

        foreach (var entry in document.RootElement.EnumerateObject())
        {
            if (!PropertyByOtherName.TryGetValue(entry.Name, out var property) ||
                keys.Contains(GetSettingKey(property), StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            try
            {
                property.SetValue(options, JsonSerializer.Deserialize(entry.Value.GetRawText(), property.PropertyType, serializerOptions));
            }
            catch (JsonException ex)
            {
                throw new JsonException($"'{entry.Name}' ('{GetSettingKey(property)}'): {ex.Message}", ex);
            }
        }
    }

    private static string GetSettingKey(PropertyInfo property)
        => property.GetCustomAttribute<JsonPropertyNameAttribute>()!.Name;
}