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