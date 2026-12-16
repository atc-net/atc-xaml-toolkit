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
    public void FindConfigFile_RelativePath_SearchesFromTheWorkingDirectory()
    {
        // Arrange: a settings file in the working directory, and a start folder below it given as a relative path
        var workingDirectory = Directory.GetCurrentDirectory();
        var relativeFolder = Guid.NewGuid().ToString();
        var configPath = Path.Combine(workingDirectory, XamlStylerSettingsResolver.ConfigFileName);
        Directory.CreateDirectory(Path.Combine(workingDirectory, relativeFolder));
        File.WriteAllText(configPath, "{}");

        try
        {
            // Act
            var found = XamlStylerSettingsResolver.FindConfigFile(relativeFolder, searchToDriveRoot: false);

            // Assert
            found.Should().Be(configPath);
        }
        finally
        {
            File.Delete(configPath);
            Directory.Delete(Path.Combine(workingDirectory, relativeFolder), recursive: true);
        }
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
        settings.Options.LineEnding.Should().Be(LineEnding.Preserve);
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

    /// <summary>
    /// A value of the right JSON kind that the formatter cannot use failed every file, with a
    /// NullReferenceException or a NotImplementedException; it is now a config error naming the key.
    /// </summary>
    /// <param name="json">The content of the Settings.XamlStyler file, with a value the formatter cannot use.</param>
    /// <param name="key">The key of that value, which the config error names.</param>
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

    [Fact]
    public void Resolve_KeyThatIsNoSetting_IsReportedAndTheRestIsUsed()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot();
        temp.WriteText("Settings.XamlStyler", """{ "AttributesTolerance": 1, "AttributeTolerance": 3 }""");

        // Act
        var settings = new XamlStylerSettingsResolver().Resolve(temp.PathOf("MainView.xaml"));

        // Assert
        settings.ConfigFileError.Should().BeNull();
        settings.Options.AttributesTolerance.Should().Be(1);
        settings.ConfigFileWarnings.Should().ContainSingle().Which.Should().Contain("'AttributeTolerance'");
        settings.Sources.Should().NotContainKey("AttributeTolerance");
    }

    /// <summary>
    /// The keys of the default Settings.XamlStyler of the XAML Styler extension for Visual Studio, which includes
    /// keys that only matter inside Visual Studio (FormatOnSave, SaveAndCloseOnFormat, SearchToDriveRoot).
    /// </summary>
    [Fact]
    public void Resolve_DefaultSettingsOfTheVisualStudioExtension_HasNoWarnings()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot();
        temp.WriteText(
            "Settings.XamlStyler",
            """
            {
              "IndentSize": 4,
              "IndentWithTabs": false,
              "AttributesTolerance": 2,
              "KeepFirstAttributeOnSameLine": false,
              "MaxAttributeCharactersPerLine": 0,
              "MaxAttributesPerLine": 1,
              "NewlineExemptionElements": "RadialGradientBrush, GradientStop, LinearGradientBrush, ScaleTransform, SkewTransform, RotateTransform, TranslateTransform, Trigger, Condition, Setter",
              "SeparateByGroups": false,
              "AttributeIndentation": 0,
              "AttributeIndentationStyle": 1,
              "RemoveDesignTimeReferences": false,
              "EnableAttributeReordering": true,
              "AttributeOrderingRuleGroups": [ "x:Class", "xmlns, xmlns:x", "xmlns:*", "*:*, *" ],
              "FirstLineAttributes": "",
              "OrderAttributesByName": true,
              "PutEndingBracketOnNewLine": false,
              "RemoveEndingTagOfEmptyElement": true,
              "SpaceBeforeClosingSlash": true,
              "RootElementLineBreakRule": 0,
              "ReorderVSM": 2,
              "ReorderGridChildren": false,
              "ReorderCanvasChildren": false,
              "ReorderSetters": 0,
              "FormatMarkupExtension": true,
              "NoNewLineMarkupExtensions": "x:Bind, Binding",
              "ThicknessSeparator": 2,
              "ThicknessAttributes": "Margin, Padding, BorderThickness, ThumbnailClipMargin",
              "FormatOnSave": true,
              "SaveAndCloseOnFormat": true,
              "CommentPadding": 2,
              "SearchToDriveRoot": true
            }
            """);

        // Act
        var settings = new XamlStylerSettingsResolver().Resolve(temp.PathOf("MainView.xaml"));

        // Assert
        settings.ConfigFileError.Should().BeNull();
        settings.ConfigFileWarnings.Should().BeEmpty();
    }

    [Fact]
    public void Resolve_SettingsWrittenWithTheirCSharpNames_AreUsedAndReported()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot();
        temp.WriteText(
            "Settings.XamlStyler",
            """
            {
              "NoNewLineElements": "Setter",
              "PutAttributeOrderRuleGroupsOnSeparateLines": true,
              "ThicknessStyle": 1,
              "commentSpaces": 4
            }
            """);

        // Act
        var settings = new XamlStylerSettingsResolver().Resolve(temp.PathOf("MainView.xaml"));

        // Assert
        settings.ConfigFileError.Should().BeNull();
        settings.Options.NoNewLineElements.Should().Be("Setter");
        settings.Options.PutAttributeOrderRuleGroupsOnSeparateLines.Should().BeTrue();
        settings.Options.ThicknessStyle.Should().Be(ThicknessStyle.Space);
        settings.Options.CommentSpaces.Should().Be(4);
        settings.ConfigFileWarnings.Should().HaveCount(4);
        settings.ConfigFileWarnings.Should().Contain(x => x.Contains("'ThicknessStyle' is read as 'ThicknessSeparator'", StringComparison.Ordinal));
        settings.Sources["ThicknessSeparator"].Should().StartWith("Settings.XamlStyler");
        settings.Sources["CommentPadding"].Should().StartWith("Settings.XamlStyler");
    }

    [Fact]
    public void Resolve_SettingWrittenWithBothNames_TheSettingNameWins()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot();
        temp.WriteText("Settings.XamlStyler", """{ "CommentSpaces": 5, "CommentPadding": 3 }""");

        // Act
        var settings = new XamlStylerSettingsResolver().Resolve(temp.PathOf("MainView.xaml"));

        // Assert
        settings.Options.CommentSpaces.Should().Be(3);
        settings.ConfigFileWarnings.Should().ContainSingle().Which.Should().Contain("'CommentSpaces' is ignored");
    }

    [Fact]
    public void Resolve_CSharpNameWithAValueOfTheWrongType_ReportsTheErrorWithBothNames()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot();
        temp.WriteText("Settings.XamlStyler", """{ "ThicknessStyle": "Space" }""");

        // Act
        var settings = new XamlStylerSettingsResolver().Resolve(temp.PathOf("MainView.xaml"));

        // Assert
        settings.ConfigFileError.Should().Contain("'ThicknessStyle'").And.Contain("'ThicknessSeparator'");
    }
}