namespace Atc.XamlToolkit.XamlStyler.Tests.Processing;

public sealed class XamlStylerSettingsResolverTests
{
    [Fact]
    public void FindConfigFile_FindsTheNearestFile()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot();
        temp.WriteText("Settings.XamlStyler", "{}");
        var nearest = temp.WriteText("src/Settings.XamlStyler", "{}");

        // Act
        var found = XamlStylerSettingsResolver.FindConfigFile(temp.PathOf("src/Views/MainView.xaml"), searchToDriveRoot: false);

        // Assert
        found.Should().Be(nearest);
    }

    [Fact]
    public void FindConfigFile_StopsAtTheRepositoryRoot()
    {
        // Arrange
        using var temp = new TempDirectory();
        var outside = temp.WriteText("Settings.XamlStyler", "{}");
        temp.CreateDirectory("repo/.git");

        // Act
        var stopped = XamlStylerSettingsResolver.FindConfigFile(temp.PathOf("repo/src/MainView.xaml"), searchToDriveRoot: false);
        var toDriveRoot = XamlStylerSettingsResolver.FindConfigFile(temp.PathOf("repo/src/MainView.xaml"), searchToDriveRoot: true);

        // Assert
        stopped.Should().BeNull();
        toDriveRoot.Should().Be(outside);
    }

    [Fact]
    public void FindConfigFile_StopsAtTheSolutionFolder()
    {
        // Arrange
        using var temp = new TempDirectory();
        temp.WriteText("Settings.XamlStyler", "{}");
        temp.WriteText("solution/App.slnx", "<Solution />");

        // Act
        var found = XamlStylerSettingsResolver.FindConfigFile(temp.PathOf("solution/src/MainView.xaml"), searchToDriveRoot: false);

        // Assert
        found.Should().BeNull();
    }

    [Fact]
    public void FindSearchBoundary_ReturnsTheRepositoryRoot()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot();
        temp.CreateDirectory("src/Views");

        // Act
        var boundary = XamlStylerSettingsResolver.FindSearchBoundary(temp.PathOf("src/Views"));

        // Assert
        boundary.Should().Be(temp.Root);
    }

    [Fact]
    public void FindSearchBoundary_ReturnsTheNearestSolutionFolder()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot();
        temp.WriteText("solution/App.slnx", "<Solution />");

        // Act
        var boundary = XamlStylerSettingsResolver.FindSearchBoundary(temp.PathOf("solution/src/MainView.xaml"));

        // Assert
        boundary.Should().Be(temp.PathOf("solution"));
    }

    [Fact]
    public void FindConfigFile_FileInTheBoundaryFolder_IsFound()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot();
        var atRoot = temp.WriteText("Settings.XamlStyler", "{}");

        // Act
        var found = XamlStylerSettingsResolver.FindConfigFile(temp.PathOf("src/MainView.xaml"), searchToDriveRoot: false);

        // Assert
        found.Should().Be(atRoot);
    }

    [Fact]
    public void Resolve_ConfigWithoutIndentation_TakesIndentationFromEditorConfig()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot("[*.xaml]\nindent_style = tab\nindent_size = 2\n");
        temp.WriteText("Settings.XamlStyler", """{ "AttributesTolerance": 1 }""");

        // Act
        var settings = new XamlStylerSettingsResolver().Resolve(temp.PathOf("MainView.xaml"));

        // Assert
        settings.Options.AttributesTolerance.Should().Be(1);
        settings.Options.IndentSize.Should().Be(2);
        settings.Options.IndentWithTabs.Should().BeTrue();
        settings.Sources["IndentSize"].Should().StartWith(".editorconfig");
        settings.Sources["AttributesTolerance"].Should().StartWith("Settings.XamlStyler");
    }

    [Fact]
    public void Resolve_IndentationInConfig_WinsOverEditorConfig()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot("[*]\nindent_style = tab\nindent_size = 2\n");
        temp.WriteText("Settings.XamlStyler", """{ "IndentSize": 3, "IndentWithTabs": false }""");

        // Act
        var settings = new XamlStylerSettingsResolver().Resolve(temp.PathOf("MainView.xaml"));

        // Assert
        settings.Options.IndentSize.Should().Be(3);
        settings.Options.IndentWithTabs.Should().BeFalse();
        settings.Sources["IndentSize"].Should().StartWith("Settings.XamlStyler");
    }

    [Fact]
    public void Resolve_NoConfigAndNoEditorConfig_UsesDefaults()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot();

        // Act
        var settings = new XamlStylerSettingsResolver().Resolve(temp.PathOf("MainView.xaml"));

        // Assert
        settings.ConfigFilePath.Should().BeNull();
        settings.Options.IndentSize.Should().Be(4);
        settings.Options.LineEnding.Should().Be(LineEnding.Auto);
        settings.FinalNewline.Should().Be(FinalNewlineHandling.Preserve);
        settings.Encoding.Should().Be(XamlEncodingHandling.Preserve);
        settings.Sources["IndentSize"].Should().Be("default");
    }

    [Fact]
    public void Resolve_OverridesWinOverConfigAndEditorConfig()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot("[*]\nindent_size = 2\n");
        temp.WriteText("Settings.XamlStyler", """{ "IndentSize": 3 }""");
        var resolver = new XamlStylerSettingsResolver(new XamlStylerResolverOptions
        {
            ConfigureOptions = options => options.IndentSize = 8,
        });

        // Act
        var settings = resolver.Resolve(temp.PathOf("MainView.xaml"));

        // Assert
        settings.Options.IndentSize.Should().Be(8);
    }

    [Fact]
    public void Resolve_ExplicitConfigFile_IsUsedInsteadOfTheSearch()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot();
        temp.WriteText("Settings.XamlStyler", """{ "AttributesTolerance": 1 }""");
        var explicitConfig = temp.WriteText("shared/team.XamlStyler", """{ "AttributesTolerance": 5 }""");
        var resolver = new XamlStylerSettingsResolver(new XamlStylerResolverOptions { ConfigFilePath = explicitConfig });

        // Act
        var settings = resolver.Resolve(temp.PathOf("MainView.xaml"));

        // Assert
        settings.ConfigFilePath.Should().Be(explicitConfig);
        settings.Options.AttributesTolerance.Should().Be(5);
    }

    [Fact]
    public void Resolve_InvalidConfig_ReportsTheError()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot();
        temp.WriteText("Settings.XamlStyler", "{ not json");

        // Act
        var settings = new XamlStylerSettingsResolver().Resolve(temp.PathOf("MainView.xaml"));

        // Assert
        settings.ConfigFileError.Should().NotBeNullOrEmpty();
    }

    // A value of the right JSON kind that the formatter cannot use failed every file, with a
    // NullReferenceException or a NotImplementedException; it is now a config error naming the key.
    [Theory]
    [InlineData("{ \"AttributeOrderingRuleGroups\": null }", "AttributeOrderingRuleGroups")]
    [InlineData("{ \"AttributeOrderingRuleGroups\": [ \"x:Class\", null ] }", "AttributeOrderingRuleGroups")]
    [InlineData("{ \"NewlineExemptionElements\": null }", "NewlineExemptionElements")]
    [InlineData("{ \"FirstLineAttributes\": null }", "FirstLineAttributes")]
    [InlineData("{ \"NoNewLineMarkupExtensions\": null }", "NoNewLineMarkupExtensions")]
    [InlineData("{ \"ThicknessAttributes\": null }", "ThicknessAttributes")]
    [InlineData("{ \"ReorderSetters\": 9 }", "ReorderSetters")]
    [InlineData("{ \"ReorderVSM\": 7 }", "ReorderVSM")]
    [InlineData("{ \"RootElementLineBreakRule\": -1 }", "RootElementLineBreakRule")]
    [InlineData("{ \"AttributeIndentationStyle\": 5 }", "AttributeIndentationStyle")]
    [InlineData("{ \"ThicknessSeparator\": 4 }", "ThicknessSeparator")]
    public void Resolve_ConfigValueTheFormatterCannotUse_ReportsTheErrorWithTheKey(
        string json,
        string key)
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot();
        temp.WriteText("Settings.XamlStyler", json);

        // Act
        var settings = new XamlStylerSettingsResolver().Resolve(temp.PathOf("MainView.xaml"));

        // Assert
        settings.ConfigFileError.Should().Contain(key);
    }

    [Fact]
    public void Resolve_EditorConfigCharsetNewlineAndLineEnding_MapToTheHandling()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot("[*]\ncharset = utf-8\ninsert_final_newline = false\nend_of_line = crlf\n");

        // Act
        var settings = new XamlStylerSettingsResolver().Resolve(temp.PathOf("MainView.xaml"));

        // Assert
        settings.Encoding.Should().Be(XamlEncodingHandling.Utf8);
        settings.FinalNewline.Should().Be(FinalNewlineHandling.Remove);
        settings.Options.LineEnding.Should().Be(LineEnding.CRLF);
    }

    [Fact]
    public void Resolve_EditorConfigDisabled_IgnoresEditorConfig()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot("[*]\nindent_size = 2\ncharset = utf-8-bom\n");
        var resolver = new XamlStylerSettingsResolver(new XamlStylerResolverOptions { UseEditorConfig = false });

        // Act
        var settings = resolver.Resolve(temp.PathOf("MainView.xaml"));

        // Assert
        settings.Options.IndentSize.Should().Be(4);
        settings.Encoding.Should().Be(XamlEncodingHandling.Preserve);
    }

    [Fact]
    public void Resolve_SameFolder_ReusesTheSettings()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot();
        var resolver = new XamlStylerSettingsResolver();

        // Act
        var first = resolver.Resolve(temp.PathOf("A.xaml"));
        var second = resolver.Resolve(temp.PathOf("B.xaml"));

        // Assert
        second.Should().BeSameAs(first);
    }

    [Fact]
    public void Resolve_EditorConfigOpenInAnotherProgram_ReportsTheErrorInsteadOfThrowing()
    {
        // Arrange
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows refuses to read a file another program holds exclusively.");
        using var temp = new TempDirectory().AsRepositoryRoot();
        using var holder = new FileStream(temp.PathOf(".editorconfig"), FileMode.Open, FileAccess.Read, FileShare.None);
        var resolver = new XamlStylerSettingsResolver();

        // Act
        var settings = resolver.Resolve(temp.PathOf("MainView.xaml"));

        // Assert
        settings.ConfigFileError.Should().Contain(".editorconfig");
    }

    [Fact]
    public void Resolve_InvalidEditorConfigSection_ReportsTheFileAndTheSection()
    {
        // Arrange: a reversed range cannot become a regular expression.
        using var temp = new TempDirectory().AsRepositoryRoot("[*.[z-a]]\nindent_size = 2\n");
        var resolver = new XamlStylerSettingsResolver();

        // Act
        var settings = resolver.Resolve(temp.PathOf("MainView.xaml"));

        // Assert
        settings.ConfigFileError.Should().Contain(".editorconfig").And.Contain("[*.[z-a]]");
    }

    [Fact]
    public void Resolve_SettingsErrorIsNotCached_SoTheNextCallReadsTheFilesAgain()
    {
        // Arrange
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows refuses to read a file another program holds exclusively.");
        using var temp = new TempDirectory().AsRepositoryRoot("[*.xaml]\nindent_size = 2\n");
        var resolver = new XamlStylerSettingsResolver();
        XamlStylerSettings failed;

        using (new FileStream(temp.PathOf(".editorconfig"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            failed = resolver.Resolve(temp.PathOf("MainView.xaml"));
        }

        // Act
        var settings = resolver.Resolve(temp.PathOf("MainView.xaml"));

        // Assert
        failed.ConfigFileError.Should().NotBeNull();
        settings.ConfigFileError.Should().BeNull();
        settings.Options.IndentSize.Should().Be(2);
    }
}