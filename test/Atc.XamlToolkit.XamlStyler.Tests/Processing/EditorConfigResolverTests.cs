namespace Atc.XamlToolkit.XamlStyler.Tests.Processing;

public sealed class EditorConfigResolverTests
{
    [Fact]
    public void Resolve_XamlSection_OverridesTheGeneralSection()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot("""
            [*]
            indent_style = space
            indent_size = 4

            [*.xaml]
            indent_size = 2
            charset = utf-8-bom
            insert_final_newline = true
            end_of_line = lf
            """);

        // Act
        var properties = new EditorConfigResolver().Resolve(temp.PathOf("src/Views/MainView.xaml"));

        // Assert
        properties.IndentStyle.Should().Be("space");
        properties.IndentSize.Should().Be(2);
        properties.Charset.Should().Be("utf-8-bom");
        properties.InsertFinalNewline.Should().BeTrue();
        properties.EndOfLine.Should().Be("lf");
        properties.SourceFiles.Should().ContainSingle();
    }

    [Fact]
    public void Resolve_NearerFileWins_AndRootStopsTheSearch()
    {
        // Arrange
        using var temp = new TempDirectory();
        temp.WriteText(".editorconfig", "[*]\nindent_size = 7\n");
        temp.WriteText("repo/.editorconfig", "root = true\n[*]\nindent_size = 4\n");
        temp.WriteText("repo/src/.editorconfig", "[*.{xaml,axaml}]\nindent_size = 2\n");
        var resolver = new EditorConfigResolver();

        // Act
        var inSrc = resolver.Resolve(temp.PathOf("repo/src/App.axaml"));
        var inRepo = resolver.Resolve(temp.PathOf("repo/App.xaml"));

        // Assert
        inSrc.IndentSize.Should().Be(2);
        inSrc.SourceFiles.Should().HaveCount(2);
        inRepo.IndentSize.Should().Be(4);
    }

    [Fact]
    public void Resolve_PatternWithSlash_IsRelativeToTheEditorConfigFolder()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot("[src/**/*.xaml]\nindent_size = 2\n");
        var resolver = new EditorConfigResolver();

        // Act
        var matched = resolver.Resolve(temp.PathOf("src/Views/MainView.xaml"));
        var notMatched = resolver.Resolve(temp.PathOf("other/src/MainView.xaml"));

        // Assert
        matched.IndentSize.Should().Be(2);
        notMatched.IndentSize.Should().BeNull();
    }

    /// <summary>
    /// The cases follow the EditorConfig core: it prefixes a pattern that holds a slash with the
    /// folder of the .editorconfig file, and "/**/" matches one slash or "/anything/". The d/**/z.c
    /// rows are star_star_over_separator19 to 24 of editorconfig-core-test.
    /// </summary>
    /// <param name="section">The section pattern of the .editorconfig file.</param>
    /// <param name="relativePath">The path of the file, relative to the folder of the .editorconfig file.</param>
    /// <param name="expected">True when the pattern matches the file; otherwise, false.</param>
    [Theory]
    [InlineData("**/*.xaml", "App.xaml", true)]
    [InlineData("**/*.xaml", "Views/App.xaml", true)]
    [InlineData("**/*.xaml", "App.cs", false)]
    [InlineData("src/**/*.xaml", "src/App.xaml", true)]
    [InlineData("src/**/*.xaml", "src/a/b/App.xaml", true)]
    [InlineData("src/**/*.xaml", "srcx/App.xaml", false)]
    [InlineData("d/**/z.c", "d/z.c", true)]
    [InlineData("d/**/z.c", "d/mn/z.c", true)]
    [InlineData("d/**/z.c", "dmnz.c", false)]
    [InlineData("d/**/z.c", "dm/nz.c", false)]
    [InlineData("d/**/z.c", "d/mnz.c", false)]
    [InlineData("d/**/z.c", "dmn/z.c", false)]
    [InlineData("*.xaml", "a/b/App.xaml", true)]
    [InlineData("/src/*.xaml", "src/App.xaml", true)]
    [InlineData("/src/*.xaml", "a/src/App.xaml", false)]
    public void Resolve_SectionPattern_MatchesLikeTheEditorConfigCore(
        string section,
        string relativePath,
        bool expected)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(relativePath);
        using var temp = new TempDirectory().AsRepositoryRoot($"[{section}]\nindent_size = 2\n");
        var resolver = new EditorConfigResolver();

        // Act
        var properties = resolver.Resolve(temp.PathOf(relativePath));

        // Assert
        (properties.IndentSize == 2).Should().Be(expected, $"[{section}] against {relativePath}");
    }

    [Fact]
    public void Resolve_IndentSizeTab_UsesTabWidth()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot("[*]\nindent_style = tab\nindent_size = tab\ntab_width = 3\n");

        // Act
        var properties = new EditorConfigResolver().Resolve(temp.PathOf("View.xaml"));

        // Assert
        properties.IndentStyle.Should().Be("tab");
        properties.IndentSize.Should().Be(3);
    }

    [Fact]
    public void Resolve_SectionForOtherFiles_IsIgnored()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot("[*.cs]\nindent_size = 8\n");

        // Act
        var properties = new EditorConfigResolver().Resolve(temp.PathOf("View.xaml"));

        // Assert
        properties.IndentSize.Should().BeNull();
        properties.IndentStyle.Should().BeNull();
    }
}