namespace Atc.XamlToolkit.XamlStyler.Processing;

/// <summary>
/// One parsed <c>.editorconfig</c> file.
/// </summary>
internal sealed class EditorConfigFile
{
    private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(1);

    private readonly List<Section> sections;

    private EditorConfigFile(
        string path,
        string directoryPath,
        bool isRoot,
        List<Section> sections)
    {
        Path = path;
        DirectoryPath = directoryPath;
        IsRoot = isRoot;
        this.sections = sections;
    }

    public string Path { get; }

    public bool IsRoot { get; }

    private string DirectoryPath { get; }

    private static Regex? ToRegex(
        string path,
        string pattern)
    {
        try
        {
            return EditorConfigGlob.ToRegex(pattern, MatchTimeout);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException($"{path}: the section [{pattern}] is not a valid pattern ({ex.Message})", ex);
        }
    }

    public static EditorConfigFile Load(string path)
    {
        var directory = System.IO.Path.GetDirectoryName(path) ?? string.Empty;
        var isRoot = false;
        var parsedSections = new List<Section>();
        Section? current = null;

        foreach (var rawLine in File.ReadAllLines(path))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line[0] == '#' || line[0] == ';')
            {
                continue;
            }

            if (line[0] == '[' && line[line.Length - 1] == ']')
            {
                current = new Section(ToRegex(path, line.Substring(1, line.Length - 2)));
                parsedSections.Add(current);
                continue;
            }

            var separator = line.IndexOf("=", StringComparison.Ordinal);
            if (separator <= 0)
            {
                continue;
            }

            var key = line.Substring(0, separator).Trim().ToLowerInvariant();
            var value = StripInlineComment(line.Substring(separator + 1)).Trim().ToLowerInvariant();

            if (current is null)
            {
                isRoot |= string.Equals(key, "root", StringComparison.Ordinal)
                          && string.Equals(value, "true", StringComparison.Ordinal);
            }
            else
            {
                current.Properties.Add(new KeyValuePair<string, string>(key, value));
            }
        }

        return new EditorConfigFile(path, directory, isRoot, parsedSections);
    }

    /// <summary>
    /// Applies the sections that match <paramref name="fullPath"/> to <paramref name="values"/>.
    /// </summary>
    /// <param name="fullPath">The full path of the file being resolved.</param>
    /// <param name="values">The properties found so far; matching properties overwrite them.</param>
    public void Apply(
        string fullPath,
        Dictionary<string, string> values)
    {
        var relativePath = GetRelativePath(fullPath);
        if (relativePath is null)
        {
            return;
        }

        var subject = "/" + relativePath;
        foreach (var section in sections.Where(section => section.Pattern?.IsMatch(subject) == true))
        {
            foreach (var property in section.Properties)
            {
                if (string.Equals(property.Value, "unset", StringComparison.Ordinal))
                {
                    values.Remove(property.Key);
                }
                else
                {
                    values[property.Key] = property.Value;
                }
            }
        }
    }

    private string? GetRelativePath(string fullPath)
    {
        var prefix = DirectoryPath.EndsWith(System.IO.Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
            ? DirectoryPath
            : DirectoryPath + System.IO.Path.DirectorySeparatorChar;

        return fullPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? fullPath.Substring(prefix.Length).Replace(System.IO.Path.DirectorySeparatorChar, '/')
            : null;
    }

    private static string StripInlineComment(string value)
    {
        for (var i = 1; i < value.Length; i++)
        {
            if ((value[i] == '#' || value[i] == ';') && char.IsWhiteSpace(value[i - 1]))
            {
                return value.Substring(0, i);
            }
        }

        return value;
    }

    private sealed class Section
    {
        public Section(Regex? pattern)
        {
            Pattern = pattern;
        }

        public Regex? Pattern { get; }

        public List<KeyValuePair<string, string>> Properties { get; } = [];
    }
}