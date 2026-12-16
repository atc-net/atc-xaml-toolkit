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

    /// <summary>
    /// A comment is written trimmed of all white space and does not render, so a no-break space
    /// at its ends may go.
    /// </summary>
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

    /// <summary>
    /// Text inside xml:space="preserve" is shown as written, white space included.
    /// </summary>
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

    /// <summary>
    /// The content of a Hyperlink is text: a line break between two of its Runs is shown as a space.
    /// </summary>
    [Fact]
    public void FindDifference_WhitespaceAddedBetweenInlineElements_IsReported()
    {
        // Arrange
        var original = $"<TextBlock {Presentation}><Hyperlink><Run Text=\"a\" /><Run Text=\"b\" /></Hyperlink></TextBlock>";
        var formatted = $"<TextBlock {Presentation}><Hyperlink>\n    <Run Text=\"a\" />\n    <Run Text=\"b\" /></Hyperlink></TextBlock>";

        // Act
        var difference = XamlContentGuard.FindDifference(original, formatted, new XamlStylerOptions());

        // Assert
        difference.Should().Contain("Hyperlink");
    }

    [Fact]
    public void FindDifference_WhitespaceAddedBetweenTextAndInlineElement_IsReported()
    {
        // Arrange
        var original = $"<TextBlock {Presentation}><Bold>a<Run Text=\"b\" /></Bold></TextBlock>";
        var formatted = $"<TextBlock {Presentation}><Bold>\n    a\n    <Run Text=\"b\" /></Bold></TextBlock>";

        // Act
        var difference = XamlContentGuard.FindDifference(original, formatted, new XamlStylerOptions());

        // Assert
        difference.Should().Contain("Bold");
    }

    /// <summary>
    /// Spaces, tabs and line breaks between inline elements are shown as one space, and those
    /// after the start tag and before the end tag are not shown.
    /// </summary>
    [Fact]
    public void FindDifference_SpaceBetweenInlineElementsBecameALineBreak_ReturnsNull()
    {
        // Arrange
        var original = $"<TextBlock {Presentation}>Hello <Run Text=\"a\" /> <!-- c --> <Run Text=\"b\" /></TextBlock>";
        var formatted = $"<TextBlock {Presentation}>\n    Hello <Run Text=\"a\" />\n    <!--  c  -->\n    <Run Text=\"b\" />\n</TextBlock>";

        // Act
        var difference = XamlContentGuard.FindDifference(original, formatted, new XamlStylerOptions());

        // Assert
        difference.Should().BeNull();
    }

    [Fact]
    public void FindDifference_SpaceBetweenWordsRemoved_IsReported()
    {
        // Arrange
        var original = $"<TextBlock {Presentation}>Hello world</TextBlock>";
        var formatted = $"<TextBlock {Presentation}>Helloworld</TextBlock>";

        // Act
        var difference = XamlContentGuard.FindDifference(original, formatted, new XamlStylerOptions());

        // Assert
        difference.Should().Contain("text");
    }

    [Fact]
    public void FindDifference_XNameBecameName_NamesTheAttribute()
    {
        // Arrange
        const string xamlNamespace = "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"";
        var original = $"<Button {Presentation} {xamlNamespace} x:Name=\"A\" />";
        var formatted = $"<Button {Presentation} {xamlNamespace} Name=\"A\" />";

        // Act
        var difference = XamlContentGuard.FindDifference(original, formatted, new XamlStylerOptions());

        // Assert
        difference.Should().Contain("x:Name");
    }

    [Fact]
    public void FindDifference_ElementMovedToAnotherNamespace_NamesTheElement()
    {
        // Arrange
        var original = $"<Grid {Presentation} xmlns:local=\"urn:local\"><local:Button /></Grid>";
        var formatted = $"<Grid {Presentation} xmlns:local=\"urn:local\"><Button /></Grid>";

        // Act
        var difference = XamlContentGuard.FindDifference(original, formatted, new XamlStylerOptions());

        // Assert
        difference.Should().Contain("local:Button");
    }

    /// <summary>
    /// The styler reads entity references as text, so it formats a document that XML parsers
    /// reject; without the original there is nothing to check the result against.
    /// </summary>
    [Fact]
    public void FindDifference_OriginalNotWellFormed_IsReported()
    {
        // Arrange
        var original = $"<TextBlock {Presentation}>a&nbsp;b</TextBlock>";

        // Act
        var difference = XamlContentGuard.FindDifference(original, original, new XamlStylerOptions());

        // Assert
        difference.Should().Contain("original").And.Contain("nbsp");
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