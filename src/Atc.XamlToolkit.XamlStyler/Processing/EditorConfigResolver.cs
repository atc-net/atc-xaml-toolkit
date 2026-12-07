namespace Atc.XamlToolkit.XamlStyler.Processing;

/// <summary>
/// Reads the <c>.editorconfig</c> properties that apply to a file, following the
/// EditorConfig rules: files are read from the file's folder upwards until one says
/// <c>root = true</c>; a nearer file wins over a farther one, and a later section over an
/// earlier one.
/// </summary>
/// <remarks>
/// Section patterns support <c>*</c>, <c>**</c>, <c>?</c>, <c>[...]</c>, <c>[!...]</c> and
/// <c>{a,b}</c>. A numeric range <c>{1..3}</c> matches any number. Patterns are matched without
/// regard to case. Parsed files are cached for the lifetime of the instance, which is not
/// thread-safe.
/// </remarks>
public sealed class EditorConfigResolver
{
    private const string FileName = ".editorconfig";

    private readonly Dictionary<string, EditorConfigFile?> filesByDirectory = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Returns the properties that apply to <paramref name="filePath"/>. The file does not have
    /// to exist.
    /// </summary>
    /// <param name="filePath">The file to resolve the properties for.</param>
    /// <returns>The properties; <see cref="EditorConfigProperties.Empty"/> when none apply.</returns>
    public EditorConfigProperties Resolve(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("A file path is required.", nameof(filePath));
        }

        var fullPath = Path.GetFullPath(filePath);
        var files = new List<EditorConfigFile>();
        var directory = Path.GetDirectoryName(fullPath);

        while (!string.IsNullOrEmpty(directory))
        {
            var file = GetFile(directory!);
            if (file is not null)
            {
                files.Add(file);

                if (file.IsRoot)
                {
                    break;
                }
            }

            directory = Path.GetDirectoryName(directory);
        }

        if (files.Count == 0)
        {
            return EditorConfigProperties.Empty;
        }

        files.Reverse();

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var file in files)
        {
            file.Apply(fullPath, values);
        }

        return new EditorConfigProperties(values, files.ConvertAll(x => x.Path));
    }

    private EditorConfigFile? GetFile(string directory)
    {
        if (filesByDirectory.TryGetValue(directory, out var cached))
        {
            return cached;
        }

        var path = Path.Combine(directory, FileName);
        var file = File.Exists(path)
            ? EditorConfigFile.Load(path)
            : null;

        filesByDirectory[directory] = file;
        return file;
    }
}