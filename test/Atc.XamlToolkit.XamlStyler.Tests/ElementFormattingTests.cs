namespace Atc.XamlToolkit.XamlStyler.Tests;

public sealed class ElementFormattingTests
{
    private static string WrapXaml(string inner) =>
        $"<Root xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">{inner}</Root>";

    private static string StyleWith(
        string xaml,
        Action<XamlStylerOptions>? configure = null)
    {
        var options = new XamlStylerOptions();
        configure?.Invoke(options);
        var service = new XamlStylerService(options);
        return service.StyleDocument(xaml);
    }

    [Fact]
    public void EmptyElement_SelfClosing_WhenOptionEnabled()
    {
        var xaml = WrapXaml("\n    <Button></Button>\n");
        var result = StyleWith(xaml, o => o.RemoveEndingTagOfEmptyElement = true);
        result.Should().Contain("<Button />");
        result.Should().NotContain("</Button>");
    }

    [Fact]
    public void EmptyElement_KeepsEndTag_WhenOptionDisabled()
    {
        var xaml = WrapXaml("\n    <Button></Button>\n");
        var result = StyleWith(xaml, o => o.RemoveEndingTagOfEmptyElement = false);
        result.Should().Contain("</Button>");
    }

    [Fact]
    public void PutEndingBracketOnNewLine_MovesClosingBracket()
    {
        // Element with many attributes so it becomes multiline
        var xaml = WrapXaml("\n    <Button Name=\"A\" Width=\"100\" Height=\"50\" Margin=\"5\" />\n");
        var result = StyleWith(xaml, o =>
        {
            o.AttributesTolerance = 1;
            o.PutEndingBracketOnNewLine = true;
        });

        // The closing /> or > should be on its own line
        // Check that /> appears after a newline + indentation
        var lines = result.Split('\n').Select(l => l.TrimEnd('\r')).ToArray();
        var closingLine = lines.FirstOrDefault(l => l.Trim() == "/>");
        closingLine.Should().NotBeNull("the closing bracket should be on its own line");
    }

    [Fact]
    public void RootElementLineBreakRule_Always_BreaksAttributes()
    {
        var xaml = "<Root xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" Title=\"Test\" />";
        var result = StyleWith(xaml, o =>
        {
            o.RootElementLineBreakRule = LineBreakRule.Always;
            o.AttributesTolerance = 10; // high tolerance, but Always overrides
        });

        // With Always rule, attributes should be on separate lines even within tolerance
        result.Should().Contain(Environment.NewLine);
        var lines = result.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Trim().Length > 0).ToArray();
        lines.Length.Should().BeGreaterThan(1);
    }

    [Fact]
    public void RootElementLineBreakRule_Never_KeepsOneLine()
    {
        var xaml = "<Root xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" Title=\"Test\" Width=\"100\" Height=\"50\" />";
        var result = StyleWith(xaml, o =>
        {
            o.RootElementLineBreakRule = LineBreakRule.Never;
            o.AttributesTolerance = 1; // low tolerance, but Never overrides
        });

        // All attributes should stay on one line
        var lines = result.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Trim().Length > 0).ToArray();
        lines.Length.Should().Be(1);
    }

    [Fact]
    public void TextContent_WithGreaterThan_IsPreserved()
    {
        var xaml = WrapXaml("\n    <TextBlock>File > Open</TextBlock>\n");

        var result = StyleWith(xaml);

        result.Should().Contain("<TextBlock>File > Open</TextBlock>");
        StyleWith(result).Should().Be(result, "formatting should be idempotent");
    }

    [Fact]
    public void InlineContent_KeepsSpaceBetweenTextAndInlineElement()
    {
        var xaml = WrapXaml("\n    <TextBlock>Hello <Run Text=\"x\" /> world</TextBlock>\n");

        var result = StyleWith(xaml);

        var expected = string.Join(
            "\n",
            "<Root xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">",
            "    <TextBlock>",
            "        Hello <Run Text=\"x\" />",
            "        world</TextBlock>",
            "</Root>");
        result.Should().Be(expected);
        StyleWith(result).Should().Be(result, "formatting should be idempotent");
    }

    [Fact]
    public void InlineContent_DoesNotAddSpaceBetweenInlineElementAndText()
    {
        var xaml = WrapXaml("\n    <TextBlock>Hello<Run Text=\"x\" />world <Bold>big</Bold>.</TextBlock>\n");

        var result = StyleWith(xaml);

        var expected = string.Join(
            "\n",
            "<Root xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">",
            "    <TextBlock>",
            "        Hello<Run Text=\"x\" />world <Bold>big</Bold>.</TextBlock>",
            "</Root>");
        result.Should().Be(expected);
        StyleWith(result).Should().Be(result, "formatting should be idempotent");
    }

    [Fact]
    public void InlineContent_OnSeparateLines_KeepsWhitespaceBetweenTextAndInlineElement()
    {
        var xaml = WrapXaml("\n    <TextBlock>\n        Hello\n        <Run Text=\"x\" />\n        world\n    </TextBlock>\n");

        var result = StyleWith(xaml);

        var expected = string.Join(
            "\n",
            "<Root xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">",
            "    <TextBlock>",
            "        Hello <Run Text=\"x\" />",
            "        world</TextBlock>",
            "</Root>");
        result.Should().Be(expected);
        StyleWith(result).Should().Be(result, "formatting should be idempotent");
    }

    [Fact]
    public void WhitespaceWithoutLineBreak_BetweenElements_LeavesNoTrailingSpaces()
    {
        var xaml = WrapXaml(" <Grid> <Button /> <Button /></Grid> ");

        var result = StyleWith(xaml);

        var expected = string.Join(
            Environment.NewLine,
            "<Root xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">",
            "    <Grid>",
            "        <Button />",
            "        <Button />",
            "    </Grid>",
            "</Root>");
        result.Should().Be(expected);
        StyleWith(result).Should().Be(result, "formatting should be idempotent");
    }

    [Fact]
    public void WhitespaceWithoutLineBreak_BetweenInlineElements_IsKept()
    {
        var xaml = WrapXaml("\n    <TextBlock><Run Text=\"a\" /> <Run Text=\"b\" /></TextBlock>\n");

        var result = StyleWith(xaml);

        result.Should().Contain("<TextBlock><Run Text=\"a\" /> <Run Text=\"b\" /></TextBlock>");
    }

    /// <summary>
    /// A space before an element or a comment that goes on a line of its own is not left at the
    /// end of the line: the line break is shown as the space. A comment is written on a line of
    /// its own, so what follows it is not attached to it either.
    /// </summary>
    /// <param name="content">The content of the TextBlock, with a space before an element or a comment that goes on a line of its own.</param>
    /// <param name="expectedLines">The lines expected inside the root element, separated by '|'.</param>
    [Theory]
    [InlineData("<Button /> <Button />", "    <TextBlock>|        <Button />|        <Button /></TextBlock>")]
    [InlineData("<LineBreak /> <Button />", "    <TextBlock><LineBreak />|        <Button /></TextBlock>")]
    [InlineData("<Run Text=\"x\" />  <Button />", "    <TextBlock><Run Text=\"x\" />|        <Button /></TextBlock>")]
    [InlineData("<Button /><!-- c -->", "    <TextBlock>|        <Button />|        <!--  c  -->|    </TextBlock>")]
    [InlineData("<Button /><!-- c --> ", "    <TextBlock>|        <Button />|        <!--  c  -->|    </TextBlock>")]
    [InlineData("<Button /> <!-- c -->", "    <TextBlock>|        <Button />|        <!--  c  -->|    </TextBlock>")]
    [InlineData("<Run Text=\"x\" /><!-- c -->world", "    <TextBlock><Run Text=\"x\" />|        <!--  c  -->|        world|    </TextBlock>")]
    public void InlineContent_WithASpaceOrACommentBeforeALineOfItsOwn_IsFormattedTheSameTheSecondTime(
        string content,
        string expectedLines)
    {
        ArgumentNullException.ThrowIfNull(expectedLines);

        var result = StyleWith(WrapXaml("\n    <TextBlock>" + content + "</TextBlock>\n"));

        result.Should().Be(ExpectedDocument(expectedLines));
        StyleWith(result).Should().Be(result, "formatting should be idempotent");
    }

    /// <summary>
    /// XAML only collapses spaces, tabs and line breaks. A no-break space is text, also at the
    /// start or end of the text and next to an inline element.
    /// </summary>
    /// <param name="content">The content of the TextBlock, with a no-break space.</param>
    /// <param name="expectedLines">The lines expected inside the root element, separated by '|'.</param>
    [Theory]
    [InlineData("a\u00A0", "    <TextBlock>a\u00A0</TextBlock>")]
    [InlineData("\u00A0b", "    <TextBlock>\u00A0b</TextBlock>")]
    [InlineData("\u00A0", "    <TextBlock>\u00A0</TextBlock>")]
    [InlineData(" \u00A0a\u00A0 ", "    <TextBlock>\u00A0a\u00A0</TextBlock>")]
    [InlineData("Hello\u00A0<Run Text=\"x\" />", "    <TextBlock>|        Hello\u00A0<Run Text=\"x\" /></TextBlock>")]
    [InlineData("<Run Text=\"x\" />\u00A0b", "    <TextBlock><Run Text=\"x\" />\u00A0b</TextBlock>")]
    [InlineData("a&#160;", "    <TextBlock>a&#160;</TextBlock>")]
    public void Text_WithANoBreakSpace_KeepsIt(
        string content,
        string expectedLines)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(expectedLines);

        const char noBreakSpace = (char)0x00A0;

        var result = StyleWith(WrapXaml("\n    <TextBlock>" + content + "</TextBlock>\n"));

        result.Should().Be(ExpectedDocument(expectedLines));
        result.Count(x => x == noBreakSpace).Should().Be(content.Count(x => x == noBreakSpace));
        StyleWith(result).Should().Be(result, "formatting should be idempotent");
    }

    /// <summary>
    /// Bold, Italic, Underline and Hyperlink derive from Span: their content is text, so a line
    /// break between two of their children would be shown as a space. They are formatted as Span is.
    /// </summary>
    /// <returns>The element name, its content and the lines expected inside the root element of each case.</returns>
    public static TheoryData<string, string, string> AdjacentContentInSpanTypes()
    {
        var data = new TheoryData<string, string, string>();

        foreach (var name in new[] { "Span", "Bold", "Italic", "Underline", "Hyperlink" })
        {
            data.Add(name, "a<Run Text=\"b\" />", $"    <TextBlock><{name}>a<Run Text=\"b\" /></{name}></TextBlock>");
            data.Add(name, "<Run Text=\"a\" />b", $"    <TextBlock><{name}><Run Text=\"a\" />b</{name}></TextBlock>");
            data.Add(name, "<Run Text=\"a\" /><Run Text=\"b\" />", $"    <TextBlock><{name}><Run Text=\"a\" /><Run Text=\"b\" /></{name}></TextBlock>");
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(AdjacentContentInSpanTypes))]
    public void InlineContent_InASpanType_WithoutWhitespace_GetsNoLineBreakBetweenItsChildren(
        string elementName,
        string content,
        string expectedLines)
    {
        ArgumentNullException.ThrowIfNull(expectedLines);

        var xaml = WrapXaml($"\n    <TextBlock><{elementName}>{content}</{elementName}></TextBlock>\n");

        var result = StyleWith(xaml);

        result.Should().Be(ExpectedDocument(expectedLines));
        StyleWith(result).Should().Be(result, "formatting should be idempotent");
        XamlContentGuard.FindDifference(xaml, result, new XamlStylerOptions()).Should().BeNull("the content guard should accept the result");
    }

    /// <summary>
    /// An inline element in an inline collection keeps text written on one line on the line of its start tag, also
    /// when it holds another inline element: a space between its parts is kept as one space, not made a line break.
    /// </summary>
    /// <returns>The content of the <c>TextBlock</c> and the lines expected inside the root element of each case.</returns>
    public static TheoryData<string, string> NestedInlineContent()
        => new()
        {
            {
                "Hello <Run Text=\"name\" />, you have <Bold>3 <Italic>new</Italic> messages</Bold>&#160;today.",
                "    <TextBlock>|        Hello <Run Text=\"name\" />, you have <Bold>3 <Italic>new</Italic> messages</Bold>&#160;today.</TextBlock>"
            },
            {
                "<Bold>3 <Italic>new</Italic> messages</Bold>",
                "    <TextBlock><Bold>3 <Italic>new</Italic> messages</Bold></TextBlock>"
            },
            {
                "a <Span>b <Bold>c <Italic>d</Italic></Bold> e</Span> f",
                "    <TextBlock>|        a <Span>b <Bold>c <Italic>d</Italic></Bold> e</Span>|        f</TextBlock>"
            },
            {
                "a <Bold>b<LineBreak />c</Bold> d",
                "    <TextBlock>|        a <Bold>b<LineBreak />c</Bold>|        d</TextBlock>"
            },
            {
                "a <Hyperlink>see <Underline>this</Underline> page</Hyperlink>.",
                "    <TextBlock>|        a <Hyperlink>see <Underline>this</Underline> page</Hyperlink>.</TextBlock>"
            },
        };

    /// <summary>
    /// Text on one line in an inline element stays on the line of the element, nested inline elements included
    /// (before, the text of a Bold went on lines of its own, around an Italic in it); text over several lines and the
    /// content of a start tag broken over lines keep their lines.
    /// </summary>
    /// <param name="content">The content of the <c>TextBlock</c>.</param>
    /// <param name="expectedLines">The lines expected inside the root element, separated by '|'.</param>
    [Theory]
    [MemberData(nameof(NestedInlineContent))]
    [MemberData(nameof(InlineContentThatKeepsItsLines))]
    public void InlineContent_OfAnInlineElement_StaysOnItsLineWhenWrittenOnOne(
        string content,
        string expectedLines)
    {
        ArgumentNullException.ThrowIfNull(expectedLines);

        var xaml = WrapXaml($"\n    <TextBlock>{content}</TextBlock>\n");

        var result = StyleWith(xaml);

        result.Should().Be(ExpectedDocument(expectedLines));
        StyleWith(result).Should().Be(result, "formatting should be idempotent");
        XamlContentGuard.FindDifference(xaml, result, new XamlStylerOptions()).Should().BeNull("the content guard should accept the result");
    }

    /// <summary>
    /// Text written over several lines, and the content of an inline element whose start tag is broken over lines,
    /// keep the layout they had: only text on one line joins the line of its element.
    /// </summary>
    /// <returns>The content of the <c>TextBlock</c> and the lines expected inside the root element of each case.</returns>
    public static TheoryData<string, string> InlineContentThatKeepsItsLines()
        => new()
        {
            {
                "\n        <Span>\n            first line\n            <Bold>x</Bold> more\n        </Span>\n    ",
                "    <TextBlock>|        <Span>|            first line <Bold>x</Bold>|            more</Span>|    </TextBlock>"
            },
            {
                "b <Bold Foreground=\"Red\" FontSize=\"12\" FontStyle=\"Italic\">x <Italic>y</Italic> z</Bold>",
                "    <TextBlock>|        b <Bold|            FontSize=\"12\"|            FontStyle=\"Italic\"|            Foreground=\"Red\">|            x <Italic>y</Italic>|            z</Bold></TextBlock>"
            },
        };

    /// <summary>
    /// The documents of these tests are written with "\n", and the result keeps the line break of the document.
    /// </summary>
    private static string ExpectedDocument(string lines)
        => string.Join(
            "\n",
            new[] { "<Root xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">" }
                .Concat(lines.Split('|'))
                .Append("</Root>"));

    [Fact]
    public void ElementsWhoseNamesOnlyContainAnInlineTypeName_AreNotTreatedAsInlineContent()
    {
        // 'TextBlockHost' is not a TextBlock and 'RunButton' is not a Run.
        var xaml = "<local:TextBlockHost xmlns:local=\"urn:x\">Hello <local:RunButton /> world</local:TextBlockHost>";

        var result = new XamlStylerService(new XamlStylerOptions()).StyleDocument(xaml);

        // Formatted like any other element with mixed content, not kept on one line as inline text.
        result.Should().Be(
            "<local:TextBlockHost xmlns:local=\"urn:x\">" + Environment.NewLine +
            "    Hello" + Environment.NewLine +
            "    <local:RunButton />" + Environment.NewLine +
            "    world" + Environment.NewLine +
            "</local:TextBlockHost>");
    }

    [Fact]
    public void InlineElementsWithANamespacePrefix_AreStillTreatedAsInlineContent()
    {
        var xaml = "<ui:TextBlock xmlns:ui=\"urn:x\">Hello <ui:Run Text=\"x\" /> world</ui:TextBlock>";

        var result = new XamlStylerService(new XamlStylerOptions()).StyleDocument(xaml);

        result.Should().Contain("Hello <ui:Run Text=\"x\" />");
    }
}