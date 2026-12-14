namespace Atc.XamlToolkit.XamlStyler.Processing;

/// <summary>
/// Finds the settings that apply to a XAML file, in this order (later wins):
/// <list type="number">
///   <item>the defaults;</item>
///   <item><c>.editorconfig</c>, for the settings <c>Settings.XamlStyler</c> leaves out: indentation,
///   and for the line endings, the final newline and the byte order mark;</item>
///   <item>the nearest <c>Settings.XamlStyler</c>, or <see cref="XamlStylerResolverOptions.ConfigFilePath"/>;</item>
///   <item><see cref="XamlStylerResolverOptions.ConfigureOptions"/>.</item>
/// </list>
/// </summary>
/// <remarks>
/// <para>
/// This matches what the XAML Styler extension for Visual Studio does: it uses the nearest
/// <c>Settings.XamlStyler</c> up to the solution folder, and takes the indentation it leaves out
/// from the editor, which follows <c>.editorconfig</c>.
/// </para>
/// <para>
/// Settings are cached and shared by every file with the same configuration file and the same
/// <c>.editorconfig</c> properties. An instance is not thread-safe.
/// </para>
/// </remarks>
public sealed class XamlStylerSettingsResolver
{
    /// <summary>
    /// The name of the XAML Styler configuration file.
    /// </summary>
    public const string ConfigFileName = "Settings.XamlStyler";

    private const string DefaultSource = "default";
    private const string OverrideSource = "override";
    private const string IndentSizeKey = "IndentSize";
    private const string IndentWithTabsKey = "IndentWithTabs";
    private const string LineEndingKey = "LineEnding";
    private const string FinalNewlineKey = "FinalNewline";
    private const string EncodingKey = "Encoding";

    private static readonly JsonDocumentOptions JsonDocumentOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private readonly XamlStylerResolverOptions resolverOptions;
    private readonly EditorConfigResolver editorConfigResolver = new();
    private readonly Dictionary<string, string?> configFileByDirectory = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ConfigFile> configFiles = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, XamlStylerSettings> settingsCache = new(StringComparer.Ordinal);

    /// <summary>
    /// Initializes a new instance of the <see cref="XamlStylerSettingsResolver"/> class.
    /// </summary>
    /// <param name="resolverOptions">How settings are found; <see langword="null"/> for the defaults.</param>
    public XamlStylerSettingsResolver(
        XamlStylerResolverOptions? resolverOptions = null)
    {
        this.resolverOptions = resolverOptions ?? new XamlStylerResolverOptions();
    }

    /// <summary>
    /// Finds the nearest <c>Settings.XamlStyler</c>, searching from <paramref name="startPath"/>
    /// upwards. Unless <paramref name="searchToDriveRoot"/> is set, the search ends at the first
    /// folder that holds a solution (<c>*.sln</c>, <c>*.slnx</c>), a <c>.vs</c> folder or a
    /// <c>.git</c> folder or file; that folder itself is still searched.
    /// </summary>
    /// <param name="startPath">A file or folder to start from. The file does not have to exist.</param>
    /// <param name="searchToDriveRoot">Search past the solution or repository folder.</param>
    /// <returns>The path of the file, or <see langword="null"/>.</returns>
    public static string? FindConfigFile(
        string startPath,
        bool searchToDriveRoot)
    {
        if (string.IsNullOrWhiteSpace(startPath))
        {
            return null;
        }

        var fullPath = Path.GetFullPath(startPath);
        var directory = Directory.Exists(fullPath)
            ? fullPath
            : Path.GetDirectoryName(fullPath);

        while (!string.IsNullOrEmpty(directory))
        {
            var candidate = Path.Combine(directory, ConfigFileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            if (!searchToDriveRoot && IsSearchBoundary(directory!))
            {
                return null;
            }

            directory = Path.GetDirectoryName(directory);
        }

        return null;
    }

    /// <summary>
    /// Returns the folder where the <c>Settings.XamlStyler</c> search ends: the nearest folder,
    /// from <paramref name="startPath"/> upwards, that holds a solution (<c>*.sln</c>, <c>*.slnx</c>),
    /// a <c>.vs</c> folder or a <c>.git</c> folder or file. A settings file for a whole repository
    /// belongs there.
    /// </summary>
    /// <param name="startPath">A file or folder to start from. The file does not have to exist.</param>
    /// <returns>The folder, or <see langword="null"/> when no such folder exists.</returns>
    public static string? FindSearchBoundary(string startPath)
    {
        if (string.IsNullOrWhiteSpace(startPath))
        {
            return null;
        }

        var fullPath = Path.GetFullPath(startPath);
        var directory = Directory.Exists(fullPath)
            ? fullPath
            : Path.GetDirectoryName(fullPath);

        while (!string.IsNullOrEmpty(directory))
        {
            if (IsSearchBoundary(directory!))
            {
                return directory;
            }

            directory = Path.GetDirectoryName(directory);
        }

        return null;
    }

    /// <summary>
    /// Returns the settings for <paramref name="filePath"/>. The file does not have to exist, so
    /// text from standard input can be formatted as if it were that file.
    /// </summary>
    /// <param name="filePath">The XAML file.</param>
    /// <returns>The settings.</returns>
    public XamlStylerSettings Resolve(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("A file path is required.", nameof(filePath));
        }

        var fullPath = Path.GetFullPath(filePath);
        string? configPath;
        EditorConfigProperties editorConfig;

        try
        {
            configPath = resolverOptions.ConfigFilePath is { Length: > 0 } explicitPath
                ? Path.GetFullPath(explicitPath)
                : FindConfigFileCached(fullPath);
            editorConfig = resolverOptions.UseEditorConfig
                ? editorConfigResolver.Resolve(fullPath)
                : EditorConfigProperties.Empty;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            // Not cached: the next call reads the files again, for example once a lock is gone.
            return new XamlStylerSettings(new XamlStylerOptions())
            {
                ConfigFileError = $"The settings could not be read: {ex.Message}",
            };
        }

        var cacheKey = CreateCacheKey(configPath, editorConfig);
        if (settingsCache.TryGetValue(cacheKey, out var cached))
        {
            return cached;
        }

        var settings = CreateSettings(configPath, editorConfig);
        settingsCache[cacheKey] = settings;
        return settings;
    }

    private XamlStylerSettings CreateSettings(
        string? configPath,
        EditorConfigProperties editorConfig)
    {
        var sources = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var key in SettingsFileKeys.SettingKeys)
        {
            sources[key] = DefaultSource;
        }

        var configFile = configPath is null ? null : GetConfigFile(configPath);
        var options = configFile?.Options ?? new XamlStylerOptions();
        options = options.Clone();

        if (configFile is not null)
        {
            foreach (var key in configFile.Keys)
            {
                sources[key] = $"{ConfigFileName} ({configFile.Path})";
            }
        }

        var editorConfigSource = $".editorconfig ({string.Join(", ", editorConfig.SourceFiles)})";
        ApplyEditorConfigIndentation(options, editorConfig, configFile, sources, editorConfigSource);

        options.LineEnding = editorConfig.EndOfLine switch
        {
            "lf" => LineEnding.LF,
            "crlf" => LineEnding.CRLF,
            _ => LineEnding.Preserve,
        };
        sources[LineEndingKey] = options.LineEnding == LineEnding.Preserve ? DefaultSource : editorConfigSource;

        var finalNewline = editorConfig.InsertFinalNewline switch
        {
            true => FinalNewlineHandling.Insert,
            false => FinalNewlineHandling.Remove,
            _ => FinalNewlineHandling.Preserve,
        };
        sources[FinalNewlineKey] = finalNewline == FinalNewlineHandling.Preserve ? DefaultSource : editorConfigSource;

        var encoding = editorConfig.Charset switch
        {
            "utf-8" => XamlEncodingHandling.Utf8,
            "utf-8-bom" => XamlEncodingHandling.Utf8Bom,
            _ => XamlEncodingHandling.Preserve,
        };
        sources[EncodingKey] = encoding == XamlEncodingHandling.Preserve ? DefaultSource : editorConfigSource;

        ApplyOverrides(options, sources);

        return new XamlStylerSettings(options)
        {
            ConfigFilePath = configPath,
            ConfigFileError = configFile?.Error,
            ConfigFileWarnings = configFile?.Warnings ?? [],
            FinalNewline = finalNewline,
            Encoding = encoding,
            EditorConfig = editorConfig,
            Sources = sources,
        };
    }

    private static void ApplyEditorConfigIndentation(
        XamlStylerOptions options,
        EditorConfigProperties editorConfig,
        ConfigFile? configFile,
        Dictionary<string, string> sources,
        string editorConfigSource)
    {
        // Like the Visual Studio extension: indentation the configuration file leaves out (or
        // sets to 0 or less) comes from the editor settings, which follow .editorconfig.
        if (configFile?.HasPositiveIndentSize != true && editorConfig.IndentSize is { } indentSize)
        {
            options.IndentSize = indentSize;
            sources[IndentSizeKey] = editorConfigSource;
        }

        if (configFile?.HasIndentWithTabs != true && editorConfig.IndentStyle is { } indentStyle)
        {
            options.IndentWithTabs = string.Equals(indentStyle, "tab", StringComparison.Ordinal);
            sources[IndentWithTabsKey] = editorConfigSource;
        }
    }

    private void ApplyOverrides(
        XamlStylerOptions options,
        Dictionary<string, string> sources)
    {
        if (resolverOptions.ConfigureOptions is null)
        {
            return;
        }

        var before = Snapshot(options);
        resolverOptions.ConfigureOptions(options);
        var after = Snapshot(options);

        foreach (var pair in after.Where(pair => !before.TryGetValue(pair.Key, out var value) || !string.Equals(value, pair.Value, StringComparison.Ordinal)))
        {
            sources[pair.Key] = OverrideSource;
        }
    }

    private static Dictionary<string, string> Snapshot(
        XamlStylerOptions options)
    {
        var snapshot = new Dictionary<string, string>(StringComparer.Ordinal);
        using var document = JsonDocument.Parse(JsonSerializer.Serialize(options));
        foreach (var property in document.RootElement.EnumerateObject())
        {
            snapshot[property.Name] = property.Value.GetRawText();
        }

        snapshot[LineEndingKey] = options.LineEnding.ToString();
        return snapshot;
    }

    private string? FindConfigFileCached(string fullPath)
    {
        var directory = Path.GetDirectoryName(fullPath) ?? fullPath;
        if (configFileByDirectory.TryGetValue(directory, out var cached))
        {
            return cached;
        }

        var found = FindConfigFile(directory, resolverOptions.SearchToDriveRoot);
        configFileByDirectory[directory] = found;
        return found;
    }

    private ConfigFile GetConfigFile(string path)
    {
        if (!configFiles.TryGetValue(path, out var configFile))
        {
            configFile = ConfigFile.Load(path);
            configFiles[path] = configFile;
        }

        return configFile;
    }

    private static bool IsSearchBoundary(string directory)
        => Directory.Exists(directory)
           && (Directory.Exists(Path.Combine(directory, ".git"))
               || File.Exists(Path.Combine(directory, ".git"))
               || Directory.Exists(Path.Combine(directory, ".vs"))
               || Directory.EnumerateFiles(directory, "*.sln").Any()
               || Directory.EnumerateFiles(directory, "*.slnx").Any());

    private static string CreateCacheKey(
        string? configPath,
        EditorConfigProperties editorConfig)
    {
        var builder = new StringBuilder(configPath ?? string.Empty).Append('|');

        foreach (var pair in editorConfig.Values.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            builder.Append(pair.Key).Append('=').Append(pair.Value).Append(';');
        }

        builder.Append('|').Append(string.Join(";", editorConfig.SourceFiles));
        return builder.ToString();
    }

    /// <summary>
    /// A loaded configuration file and the settings it sets.
    /// </summary>
    private sealed class ConfigFile
    {
        private ConfigFile(
            string path,
            XamlStylerOptions? options,
            ISet<string> keys,
            string? error)
        {
            Path = path;
            Options = options;
            Keys = keys;
            Error = error;
        }

        public string Path { get; }

        public XamlStylerOptions? Options { get; }

        public ISet<string> Keys { get; }

        public string? Error { get; }

        public IReadOnlyList<string> Warnings { get; private init; } = [];

        public bool HasPositiveIndentSize { get; private init; }

        public bool HasIndentWithTabs { get; private init; }

        [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Any failure to read the file is reported for that file.")]
        public static ConfigFile Load(string path)
        {
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string json;

            try
            {
                json = File.ReadAllText(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return new ConfigFile(path, options: null, keys, $"{ConfigFileName} '{path}' could not be read: {ex.Message}");
            }

            try
            {
                var hasPositiveIndentSize = false;
                var hasIndentWithTabs = false;
                var fileKeys = new List<string>();

                using (var document = JsonDocument.Parse(json, JsonDocumentOptions))
                {
                    if (document.RootElement.ValueKind != JsonValueKind.Object)
                    {
                        return new ConfigFile(path, options: null, keys, $"{ConfigFileName} '{path}' must hold a JSON object.");
                    }

                    foreach (var property in document.RootElement.EnumerateObject())
                    {
                        fileKeys.Add(property.Name);

                        if (SettingsFileKeys.FindSettingKey(property.Name) is { } settingKey)
                        {
                            keys.Add(settingKey);
                        }

                        hasPositiveIndentSize |= string.Equals(property.Name, IndentSizeKey, StringComparison.OrdinalIgnoreCase)
                                                 && property.Value.ValueKind == JsonValueKind.Number
                                                 && property.Value.TryGetInt32(out var indentSize)
                                                 && indentSize > 0;
                        hasIndentWithTabs |= string.Equals(property.Name, IndentWithTabsKey, StringComparison.OrdinalIgnoreCase)
                                             && property.Value.ValueKind is JsonValueKind.True or JsonValueKind.False;
                    }
                }

                return new ConfigFile(path, XamlStylerOptions.Parse(json), keys, error: null)
                {
                    HasPositiveIndentSize = hasPositiveIndentSize,
                    HasIndentWithTabs = hasIndentWithTabs,
                    Warnings = SettingsFileKeys.DescribeUnusualKeys(fileKeys),
                };
            }
            catch (JsonException ex)
            {
                return new ConfigFile(path, options: null, keys, $"{ConfigFileName} '{path}' is not valid: {ex.Message}");
            }
        }
    }
}