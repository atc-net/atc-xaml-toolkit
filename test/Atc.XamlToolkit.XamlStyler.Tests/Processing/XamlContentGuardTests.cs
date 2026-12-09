namespace Atc.XamlToolkit.XamlStyler.Tests.Processing;

public sealed class XamlContentGuardTests
{
    private const string Presentation = "xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"";
    private const char NoBreakSpace = (char)0xA0;

    [Fact]
    public void FindDifference_SameContentNewLayout_ReturnsNull()
    {
        // Arrange
        var original = $"<Grid {Presentation}><Button Width=\"10\" Content=\"A\" /></Grid>";
        var formatted = $"<Grid {Presentation}>\n    <Button Content=\"A\"\n            Width=\"10\" />\n</Grid>";

        // Act
        var difference = XamlContentGuard.FindDifference(original, formatted, new XamlStylerOptions());

        // Assert
        difference.Should().BeNull();
    }

    [Fact]
    public void FindDifference_ElementRemoved_NamesTheElement()
    {
        // Arrange
        var original = $"<Grid {Presentation}><Button /><Border /></Grid>";
        var formatted = $"<Grid {Presentation}><Button /></Grid>";

        // Act
        var difference = XamlContentGuard.FindDifference(original, formatted, new XamlStylerOptions());

        // Assert
        difference.Should().Contain("Border");
    }

    [Fact]
    public void FindDifference_AttributeValueTruncated_NamesTheAttribute()
    {
        // Arrange
        var original = $"<Grid {Presentation} Tag=\"{{0}} of {{1}}\" />";
        var formatted = $"<Grid {Presentation} Tag=\"{{0}}\" />";

        // Act
        var difference = XamlContentGuard.FindDifference(original, formatted, new XamlStylerOptions());

        // Assert
        difference.Should().Contain("Tag");
    }

    [Fact]
    public void FindDifference_TextChanged_IsReported()
    {
        // Arrange
        var original = $"<TextBlock {Presentation}>File &gt; Open</TextBlock>";
        var formatted = $"<TextBlock {Presentation}>File</TextBlock>";

        // Act
        var difference = XamlContentGuard.FindDifference(original, formatted, new XamlStylerOptions());

        // Assert
        difference.Should().NotBeNull();
    }

    [Fact]
    public void FindDifference_ThicknessAndMarkupExtensionSpacing_ReturnsNull()
    {
        // Arrange
        var original = $"<Grid {Presentation} Margin=\"5 10\" Tag=\"{{Binding Name,Mode=OneWay}}\" />";
        var formatted = $"<Grid {Presentation} Margin=\"5,10\" Tag=\"{{Binding Name, Mode=OneWay}}\" />";

        // Act
        var difference = XamlContentGuard.FindDifference(original, formatted, new XamlStylerOptions());

        // Assert
        difference.Should().BeNull();
    }

    [Fact]
    public void FindDifference_DesignTimeAttributesRemovedByOption_ReturnsNull()
    {
        // Arrange
        const string designNamespaces = "xmlns:d=\"http://schemas.microsoft.com/expression/blend/2008\" xmlns:mc=\"http://schemas.openxmlformats.org/markup-compatibility/2006\" mc:Ignorable=\"d\"";
        var original = $"<Grid {Presentation} {designNamespaces} d:DesignWidth=\"100\" />";
        var formatted = $"<Grid {Presentation} />";
        var options = new XamlStylerOptions { RemoveDesignTimeReferences = true };

        // Act
        var difference = XamlContentGuard.FindDifference(original, formatted, options);

        // Assert
        difference.Should().BeNull();
    }

    [Fact]
    public void FindDifference_TextLostANoBreakSpace_IsReported()
    {
        // Arrange
        var original = $"<TextBlock {Presentation}>a{NoBreakSpace}</TextBlock>";
        var formatted = $"<TextBlock {Presentation}>a</TextBlock>";

        // Act
        var difference = XamlContentGuard.FindDifference(original, formatted, new XamlStylerOptions());

        // Assert
        difference.Should().Contain("text");
    }

    [Fact]
    public void FindDifference_AttributeLostANoBreakSpace_NamesTheAttribute()
    {
        // Arrange
        var original = $"<TextBlock {Presentation} Text=\"{{Binding Name, ConverterParameter={NoBreakSpace}x}}\" />";
        var formatted = $"<TextBlock {Presentation} Text=\"{{Binding Name, ConverterParameter=x}}\" />";

        // Act
        var difference = XamlContentGuard.FindDifference(original, formatted, new XamlStylerOptions());

        // Assert
        difference.Should().Contain("Text");
    }

    // A comment is written trimmed of all white space and does not render, so a no-break space
    // at its ends may go.
    [Fact]
    public void FindDifference_CommentLostANoBreakSpace_ReturnsNull()
    {
        // Arrange
        var original = $"<Grid {Presentation}><!--{NoBreakSpace}c{NoBreakSpace}--></Grid>";
        var formatted = $"<Grid {Presentation}><!--  c  --></Grid>";

        // Act
        var difference = XamlContentGuard.FindDifference(original, formatted, new XamlStylerOptions());

        // Assert
        difference.Should().BeNull();
    }

    // Text inside xml:space="preserve" is shown as written, white space included.
    [Fact]
    public void FindDifference_PreservedTextGotALineBreak_IsReported()
    {
        // Arrange
        var original = $"<TextBlock {Presentation} xml:space=\"preserve\"><Run Text=\"a\" /> <!-- c --> <Run Text=\"b\" /></TextBlock>";
        var formatted = $"<TextBlock {Presentation} xml:space=\"preserve\"><Run Text=\"a\" /> \n    <!--  c  --> <Run Text=\"b\" /></TextBlock>";

        // Act
        var difference = XamlContentGuard.FindDifference(original, formatted, new XamlStylerOptions());

        // Assert
        difference.Should().Contain("text");
    }

    [Fact]
    public void FindDifference_PreservedTextReindented_IsReportedOnOneLine()
    {
        // Arrange
        var original = $"<TextBlock {Presentation} xml:space=\"preserve\">a\n  b</TextBlock>";
        var formatted = $"<TextBlock {Presentation} xml:space=\"preserve\">a\n    b</TextBlock>";

        // Act
        var difference = XamlContentGuard.FindDifference(original, formatted, new XamlStylerOptions());

        // Assert - the line break is shown escaped
        difference.Should().Contain("a\\n  b").And.NotContain("\n");
    }

    [Fact]
    public void FindDifference_PreservedSpaceBetweenElementsRemoved_IsReported()
    {
        // Arrange
        var original = $"<TextBlock {Presentation} xml:space=\"preserve\"><Run Text=\"a\" /> <Run Text=\"b\" /></TextBlock>";
        var formatted = $"<TextBlock {Presentation} xml:space=\"preserve\"><Run Text=\"a\" /><Run Text=\"b\" /></TextBlock>";

        // Act
        var difference = XamlContentGuard.FindDifference(original, formatted, new XamlStylerOptions());

        // Assert
        difference.Should().Contain("text");
    }

    [Fact]
    public void FindDifference_PreservedTextKeptInANewLayout_ReturnsNull()
    {
        // Arrange
        var original = $"<Grid {Presentation}><TextBlock xml:space=\"preserve\" Margin=\"1\">a  b\n c</TextBlock><Button Width=\"10\" Content=\"A\" /></Grid>";
        var formatted = $"<Grid {Presentation}>\n    <TextBlock Margin=\"1\" xml:space=\"preserve\">a  b\n c</TextBlock>\n    <Button Content=\"A\"\n            Width=\"10\" />\n</Grid>";

        // Act
        var difference = XamlContentGuard.FindDifference(original, formatted, new XamlStylerOptions());

        // Assert
        difference.Should().BeNull();
    }

    [Fact]
    public void FindDifference_XmlSpaceDefaultInsidePreservedContent_IgnoresWhiteSpaceThere()
    {
        // Arrange
        var original = $"<StackPanel {Presentation} xml:space=\"preserve\"><TextBlock xml:space=\"default\">a   b</TextBlock></StackPanel>";
        var formatted = $"<StackPanel {Presentation} xml:space=\"preserve\"><TextBlock xml:space=\"default\">a b</TextBlock></StackPanel>";

        // Act
        var difference = XamlContentGuard.FindDifference(original, formatted, new XamlStylerOptions());

        // Assert
        difference.Should().BeNull();
    }

    [Fact]
    public void FindDifference_CommentRemoved_IsReported()
    {
        // Arrange
        var original = $"<Grid {Presentation}><!-- keep me --></Grid>";
        var formatted = $"<Grid {Presentation} />";

        // Act
        var difference = XamlContentGuard.FindDifference(original, formatted, new XamlStylerOptions());

        // Assert
        difference.Should().Contain("comment");
    }
}