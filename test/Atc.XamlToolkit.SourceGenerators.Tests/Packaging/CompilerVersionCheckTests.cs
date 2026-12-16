namespace Atc.XamlToolkit.SourceGenerators.Tests.Packaging;

/// <summary>
/// The Atc.XamlToolkit package warns when the C# compiler is older than the one the source
/// generators are built against. A compiler older than that cannot load them (CS9057).
/// </summary>
public sealed class CompilerVersionCheckTests
{
    [Fact]
    public void PackageTargets_MinimumCompilerVersion_IsTheCompilerVersionTheGeneratorsReference()
    {
        // Arrange
        var targetsFile = Path.Combine(FindRepositoryRoot(), "src", "Atc.XamlToolkit", "buildTransitive", "Atc.XamlToolkit.targets");
        var referenced = typeof(ViewModelGenerator).Assembly
            .GetReferencedAssemblies()
            .Single(x => x.Name == "Microsoft.CodeAnalysis")
            .Version;

        // Act
        var match = System.Text.RegularExpressions.Regex.Match(
            File.ReadAllText(targetsFile),
            "<_AtcXamlToolkitMinimumCompilerVersion>(?<version>[^<]+)</_AtcXamlToolkitMinimumCompilerVersion>",
            System.Text.RegularExpressions.RegexOptions.None,
            TimeSpan.FromSeconds(1));

        // Assert
        Assert.True(match.Success, "The targets file sets no minimum compiler version.");
        Assert.Equal(referenced?.ToString(), match.Groups["version"].Value);
    }

    /// <summary>
    /// The IDE loads the code fixes, packed beside the generators, with the Roslyn it has: they reference the same
    /// version as the generators, so an IDE that runs the generators loads them too.
    /// </summary>
    [Fact]
    public void CodeFixes_ReferenceTheCompilerVersionTheGeneratorsReference()
    {
        // Arrange
        var generatorAssembly = typeof(ViewModelGenerator).Assembly;

        // Act
        var codeFixAssembly = typeof(ObservablePropertyFieldWriteCodeFixProvider).Assembly;

        // Assert
        var expected = GetReferencedVersion(generatorAssembly, "Microsoft.CodeAnalysis");
        Assert.NotNull(expected);
        Assert.Equal(expected, GetReferencedVersion(codeFixAssembly, "Microsoft.CodeAnalysis"));
        Assert.Equal(expected, GetReferencedVersion(codeFixAssembly, "Microsoft.CodeAnalysis.Workspaces"));
    }

    private static Version? GetReferencedVersion(
        Assembly assembly,
        string name)
        => assembly
            .GetReferencedAssemblies()
            .SingleOrDefault(x => string.Equals(x.Name, name, StringComparison.Ordinal))?
            .Version;

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Atc.XamlToolkit.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("The repository root was not found.");
    }
}