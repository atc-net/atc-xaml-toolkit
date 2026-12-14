namespace Atc.XamlToolkit.XamlStyler.Tests.Processing;

public sealed class XamlStylerConfigFileTests
{
    [Fact]
    public void CreateJson_UsesTheUpstreamKeyNames()
    {
        // Act
        var json = XamlStylerConfigFile.CreateJson(new XamlStylerOptions());

        // Assert
        json.Should().Contain("\"NewlineExemptionElements\"")
            .And.Contain("\"SeparateByGroups\"")
            .And.Contain("\"ThicknessSeparator\"")
            .And.Contain("\"CommentPadding\"")
            .And.Contain("\"IndentSize\"")
            .And.NotContain("\"LineEnding\"");
    }

    [Fact]
    public void CreateJson_RoundTripsThroughTheOptionsLoader()
    {
        // Arrange
        using var temp = new TempDirectory();
        var options = new XamlStylerOptions
        {
            IndentSize = 2,
            IndentWithTabs = false,
            AttributesTolerance = 3,
            ReorderSetters = ReorderSettersBy.Property,
        };
        var path = temp.WriteText("Settings.XamlStyler", XamlStylerConfigFile.CreateJson(options));

        // Act
        var loaded = XamlStylerOptions.Parse(File.ReadAllText(path));

        // Assert
        loaded.IndentSize.Should().Be(2);
        loaded.IndentWithTabs.Should().BeFalse();
        loaded.AttributesTolerance.Should().Be(3);
        loaded.ReorderSetters.Should().Be(ReorderSettersBy.Property);
    }

    [Fact]
    public void CreateJson_DefaultOptions_WritesNoNullValues()
    {
        // Arrange: IndentWithTabs is not set in the defaults; the Visual Studio extension reads
        // it as a boolean.
        var options = new XamlStylerOptions();

        // Act
        var json = XamlStylerConfigFile.CreateJson(options);

        // Assert
        using var document = JsonDocument.Parse(json);
        document.RootElement.EnumerateObject()
            .Where(x => x.Value.ValueKind == JsonValueKind.Null)
            .Select(x => x.Name)
            .Should().BeEmpty();
        document.RootElement.GetProperty("IndentWithTabs").GetBoolean().Should().BeFalse();
        options.IndentWithTabs.Should().BeNull("the caller's options are not changed");
    }
}