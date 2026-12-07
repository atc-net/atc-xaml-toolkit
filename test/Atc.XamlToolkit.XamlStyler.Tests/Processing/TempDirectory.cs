namespace Atc.XamlToolkit.XamlStyler.Tests.Processing;

/// <summary>
/// A temporary folder for file based tests. It is deleted when disposed.
/// </summary>
internal sealed class TempDirectory : IDisposable
{
    public TempDirectory()
    {
        Root = Path.Combine(Path.GetTempPath(), "atc-xamlstyler-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Root);
    }

    public string Root { get; }

    public string PathOf(string relativePath)
        => Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));

    /// <summary>
    /// Marks the root as a repository root (a <c>.git</c> folder) and stops the
    /// <c>.editorconfig</c> search there, so files outside the test folder are never read.
    /// </summary>
    /// <param name="editorConfigBody">Sections to put in the root <c>.editorconfig</c>.</param>
    /// <returns>This instance.</returns>
    public TempDirectory AsRepositoryRoot(string editorConfigBody = "")
    {
        Directory.CreateDirectory(PathOf(".git"));
        WriteText(".editorconfig", "root = true\n" + editorConfigBody);
        return this;
    }

    public string WriteText(
        string relativePath,
        string content)
    {
        var path = PathOf(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        return path;
    }

    public string WriteBytes(
        string relativePath,
        byte[] content)
    {
        var path = PathOf(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, content);
        return path;
    }

    public void CreateDirectory(string relativePath)
        => Directory.CreateDirectory(PathOf(relativePath));

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, recursive: true);
            }
        }
        catch (IOException)
        {
            // Best effort: a locked temp folder must not fail a test.
        }
    }
}