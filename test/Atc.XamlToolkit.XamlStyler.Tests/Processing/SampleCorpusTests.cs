namespace Atc.XamlToolkit.XamlStyler.Tests.Processing;

/// <summary>
/// Formats every XAML file of the repository's sample applications, with the default settings and with the
/// settings a command line run over the repository resolves for the file (its <c>Settings.XamlStyler</c> and
/// <c>.editorconfig</c>). A command line tool rewrites whole repositories, and its check mode reports a file
/// that would change, so it needs real files that format without errors, pass the content guard and stay
/// unchanged when formatted a second time.
/// </summary>
public sealed class SampleCorpusTests
{
    public static TheoryData<string> SampleFiles()
    {
        var data = new TheoryData<string>();
        var sampleFolder = FindSampleFolder();
        if (sampleFolder is null)
        {
            return data;
        }

        foreach (var file in Directory
                     .EnumerateFiles(sampleFolder, "*.*", SearchOption.AllDirectories)
                     .Where(IsXamlFile)
                     .Where(file => !IsBuildOutput(file))
                     .OrderBy(file => file, StringComparer.Ordinal))
        {
            data.Add(Path.GetRelativePath(sampleFolder, file));
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(SampleFiles))]
    public void SampleFile_FormatsSafelyAndIsStableOnTheSecondRun(
        string relativePath)
    {
        // Arrange
        var path = Path.Combine(FindSampleFolder()!, relativePath);
        var formatter = new XamlFileFormatter();
        var settings = new XamlStylerSettings(new XamlStylerOptions());
        var original = File.ReadAllText(path);

        // Act
        var first = formatter.FormatText(original, settings);
        var second = formatter.FormatText(first.FormattedText ?? string.Empty, settings);

        // Assert
        first.Status.Should().NotBe(XamlFormatStatus.Error, first.ErrorMessage);
        second.Status.Should().Be(XamlFormatStatus.Unchanged);
    }

    [Theory]
    [MemberData(nameof(SampleFiles))]
    public void SampleFile_WithTheRepositorySettings_FormatsSafelyAndIsStableOnTheSecondRun(
        string relativePath)
    {
        // Arrange
        var sampleFolder = FindSampleFolder()!;
        var path = Path.Combine(sampleFolder, relativePath);
        var formatter = new XamlFileFormatter();
        var settings = formatter.Resolver.Resolve(path);
        var original = File.ReadAllText(path);

        // Act
        var first = formatter.FormatText(original, settings);
        var second = formatter.FormatText(first.FormattedText ?? string.Empty, settings);

        // Assert
        settings.ConfigFilePath.Should().Be(Path.Combine(Path.GetDirectoryName(sampleFolder)!, XamlStylerSettingsResolver.ConfigFileName));
        settings.ConfigFileError.Should().BeNull();
        settings.ConfigFileWarnings.Should().BeEmpty();
        first.Status.Should().NotBe(XamlFormatStatus.Error, first.ErrorMessage);
        second.Status.Should().Be(XamlFormatStatus.Unchanged);
    }

    /// <summary>
    /// What a check run over the repository reports: the samples are formatted with the repository's settings, so a
    /// check of a formatted repository reports no file, also for its encoding and line endings. A sample that
    /// fails here is formatted with the XAML Styler extension or the formatter, with the repository's settings.
    /// </summary>
    /// <param name="relativePath">The path of the sample XAML file, relative to the sample folder.</param>
    [Theory]
    [MemberData(nameof(SampleFiles))]
    public void SampleFile_CheckedWithTheRepositorySettings_IsUnchanged(
        string relativePath)
    {
        // Arrange
        var path = Path.Combine(FindSampleFolder()!, relativePath);
        var formatter = new XamlFileFormatter();

        // Act
        var result = formatter.FormatFile(path, write: false);

        // Assert
        result.Status.Should().Be(XamlFormatStatus.Unchanged, result.ErrorMessage);
        result.Written.Should().BeFalse();
    }

    private static bool IsXamlFile(string file)
        => file.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase)
           || file.EndsWith(".axaml", StringComparison.OrdinalIgnoreCase);

    private static bool IsBuildOutput(string file)
    {
        var separator = Path.DirectorySeparatorChar;
        return file.Contains($"{separator}bin{separator}", StringComparison.OrdinalIgnoreCase)
               || file.Contains($"{separator}obj{separator}", StringComparison.OrdinalIgnoreCase);
    }

    private static string? FindSampleFolder()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var sample = Path.Combine(directory.FullName, "sample");
            if (Directory.Exists(sample) && File.Exists(Path.Combine(directory.FullName, "Atc.XamlToolkit.slnx")))
            {
                return sample;
            }

            directory = directory.Parent;
        }

        return null;
    }
}