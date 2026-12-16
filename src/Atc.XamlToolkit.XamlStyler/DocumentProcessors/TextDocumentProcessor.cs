namespace Atc.XamlToolkit.XamlStyler.DocumentProcessors;

internal sealed class TextDocumentProcessor : IDocumentProcessor
{
    private readonly IndentService indentService;

    public TextDocumentProcessor(IndentService indentService)
    {
        this.indentService = indentService;
    }

    public void Process(
        XmlReader xmlReader,
        StringBuilder output,
        ElementProcessContext elementProcessContext)
    {
        elementProcessContext.UpdateParentElementProcessStatus(ContentTypes.SingleLineTextOnly);

        var xmlEncodedContent = xmlReader.Value.ToXmlEncodedString(ignoreCarrier: true);

        if (elementProcessContext.Current.IsPreservingSpace)
        {
            output.Append(xmlEncodedContent.ReplaceOrdinal("\n", Environment.NewLine));
        }
        else if (StaysOnTheLineOfItsElement(xmlEncodedContent, output, elementProcessContext.Current))
        {
            WriteOnTheLineOfItsElement(xmlEncodedContent, output, elementProcessContext.Current);
        }
        else
        {
            WriteOnLinesOfItsOwn(xmlEncodedContent, xmlReader.Depth, output, elementProcessContext.Current);
        }

        if (xmlEncodedContent.ContainsOrdinal('\n'))
        {
            elementProcessContext.UpdateParentElementProcessStatus(ContentTypes.MultiLineTextOnly);
        }
    }

    /// <summary>
    /// Writes the text of an inline element written on one line, such as "3 " and " messages" in
    /// "&lt;Bold&gt;3 &lt;Italic&gt;new&lt;/Italic&gt; messages&lt;/Bold&gt;", on the line of the element. White space before it
    /// is kept as one space, except right after the start tag, where XAML does not show it.
    /// </summary>
    /// <param name="xmlEncodedContent">The text, encoded for XML.</param>
    /// <param name="output">The output so far.</param>
    /// <param name="current">The element that holds the text.</param>
    private static void WriteOnTheLineOfItsElement(
        string xmlEncodedContent,
        StringBuilder output,
        ElementProcessStatus current)
    {
        var followsStartTag = output.Length - 1 == current.StartTagEndIndex;

        if (!followsStartTag
            && xmlEncodedContent[0].IsXmlWhitespace()
            && output[output.Length - 1] is not (' ' or '\t'))
        {
            output.Append(' ');
        }

        output.Append(xmlEncodedContent.TrimXmlWhitespace());

        current.TextTrailingWhitespaceIndex = xmlEncodedContent[xmlEncodedContent.Length - 1].IsXmlWhitespace()
            ? output.Length
            : -1;
    }

    /// <summary>
    /// Writes each line of the text on a line of its own, at the indent of its depth, except text attached to the
    /// inline element before it.
    /// </summary>
    /// <param name="xmlEncodedContent">The text, encoded for XML.</param>
    /// <param name="depth">The depth of the text in the document, which gives its indent.</param>
    /// <param name="output">The output so far.</param>
    /// <param name="current">The element that holds the text.</param>
    private void WriteOnLinesOfItsOwn(
        string xmlEncodedContent,
        int depth,
        StringBuilder output,
        ElementProcessStatus current)
    {
        var currentIndentString = indentService.GetIndentString(depth);

        // Only spaces, tabs and line breaks are trimmed: a no-break space is text.
        var textLines = xmlEncodedContent.TrimXmlWhitespace()
            .Split('\n')
            .Where(s => s.TrimXmlWhitespace().Length > 0)
            .ToList();

        // Text that directly follows an inline element (e.g. "<Run />world") must stay attached to it:
        // a line break here would be rendered as a space.
        var isAttachedToInlineElement = current.IsSignificantWhiteSpace
            && xmlEncodedContent.Length > 0
            && !xmlEncodedContent[0].IsXmlWhitespace()
            && output.Length > 0
            && !output.IsNewLine();

        foreach (var line in textLines)
        {
            var trimmedLine = line.TrimXmlWhitespace();
            if (trimmedLine.Length > 0)
            {
                if (isAttachedToInlineElement)
                {
                    output.Append(trimmedLine);
                    isAttachedToInlineElement = false;
                }
                else
                {
                    output.Append(Environment.NewLine).Append(currentIndentString).Append(trimmedLine);
                }
            }
        }

        // Remember that whitespace followed the text, so an inline element written next keeps it.
        current.TextTrailingWhitespaceIndex =
            xmlEncodedContent.Length > 0 && xmlEncodedContent[xmlEncodedContent.Length - 1].IsXmlWhitespace()
                ? output.Length
                : -1;
    }

    /// <summary>
    /// Text with no line break in an inline element whose start tag is on one line, written where the line goes on.
    /// </summary>
    /// <param name="xmlEncodedContent">The text, encoded for XML.</param>
    /// <param name="output">The output so far.</param>
    /// <param name="current">The element that holds the text.</param>
    /// <returns>True when the text is written on the line of its element; otherwise, false.</returns>
    private static bool StaysOnTheLineOfItsElement(
        string xmlEncodedContent,
        StringBuilder output,
        ElementProcessStatus current)
        => current is { IsInlineElement: true, IsMultlineStartTag: false }
           && xmlEncodedContent.Length > 0
           && xmlEncodedContent.TrimXmlWhitespace().Length > 0
           && !xmlEncodedContent.ContainsOrdinal('\n')
           && output.Length > 0
           && !output.IsNewLine();
}