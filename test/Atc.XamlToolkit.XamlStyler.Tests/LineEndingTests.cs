namespace Atc.XamlToolkit.XamlStyler.Tests;

public sealed class LineEndingTests
{
    private const string WpfNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    private const string TestXaml = $"""
        <Root xmlns="{WpfNamespace}">
            <Button Content="OK" />
        </Root>
        """;

    [Fact]
    public void LineEnding_LF_ProducesUnixEndings()
    {
        // Arrange
        var options = new XamlStylerOptions { LineEnding = LineEnding.LF };
        var service = new XamlStylerService(options);

        // Act
        var result = service.StyleDocument(TestXaml);

        // Assert - No \r should be present in LF mode
        result.Should().NotContain("\r");
        result.Should().Contain("\n");
    }

    [Fact]
    public void LineEnding_CRLF_ProducesWindowsEndings()
    {
        // Arrange
        var options = new XamlStylerOptions { LineEnding = LineEnding.CRLF };
        var service = new XamlStylerService(options);

        // Act
        var result = service.StyleDocument(TestXaml);

        // Assert - All \n should be preceded by \r
        var lfOnly = result.Replace("\r\n", string.Empty, StringComparison.Ordinal);
        lfOnly.Should().NotContain("\n");
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void LineEnding_Preserve_KeepsTheLineBreakOfTheDocument(
        string lineBreak)
    {
        // Arrange: a comment and text over several lines, which the parser reads with "\n"
        var xaml = $"<Root xmlns=\"{WpfNamespace}\">{lineBreak}<!-- one{lineBreak}two -->{lineBreak}<TextBlock xml:space=\"preserve\">a{lineBreak}b</TextBlock>{lineBreak}</Root>";
        var service = new XamlStylerService(new XamlStylerOptions { LineEnding = LineEnding.Preserve });

        // Act
        var result = service.StyleDocument(xaml);

        // Assert
        result.Should().Contain(lineBreak);
        result.Replace(lineBreak, string.Empty, StringComparison.Ordinal).Should().NotContainAny("\r", "\n");
    }
}