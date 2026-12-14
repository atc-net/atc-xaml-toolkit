namespace Atc.XamlToolkit.XamlStyler;

/// <summary>
/// Formats the text of a XAML document with the options given.
/// </summary>
/// <remarks>
/// To format files, use <see cref="Processing.XamlFileFormatter"/>: it finds the settings of each file, formats until
/// the output stops changing, checks that no content was lost, and writes through a temporary file.
/// </remarks>
public sealed class XamlStylerService
{
    [SuppressMessage("Security", "S5332:Using http protocol is insecure", Justification = "OK - XML namespace identifiers, not URLs.")]
    private readonly string[] ignoredNamespacesInOrdering =
    [
        "http://schemas.microsoft.com/expression/blend/2008",
        "http://xamarin.com/schemas/2014/forms/design",
    ];

    private readonly DocumentManipulationService documentManipulationService;
    private readonly IXamlStylerOptions options;
    private Dictionary<XmlNodeType, IDocumentProcessor>? documentProcessors;
    private AttributeOrderRules? attributeOrderRules;
    private string[]? attributeOrderRulesSource;

    /// <summary>
    /// Initializes a new instance of the <see cref="XamlStylerService"/> class.
    /// </summary>
    /// <param name="options">The formatting options.</param>
    public XamlStylerService(IXamlStylerOptions options)
    {
        if (options is null)
        {
            throw new ArgumentNullException(nameof(options));
        }

        documentManipulationService = new DocumentManipulationService(options);
        this.options = options;
    }

    /// <summary>
    /// Formats the text of a XAML document. With <see cref="LineEnding.Preserve"/> the result has the line break
    /// the document uses.
    /// </summary>
    /// <param name="xamlSource">The XAML text to format.</param>
    /// <returns>The formatted text, or <paramref name="xamlSource"/> when the options set <c>SuppressProcessing</c>.</returns>
    /// <exception cref="XmlException">The text is not well-formed XML; the position is that of <paramref name="xamlSource"/>.</exception>
    public string StyleDocument(string xamlSource)
    {
        if (!documentManipulationService.AllowProcessing)
        {
            return xamlSource;
        }

        var escapedDocument = XmlEscapingService.EscapeDocument(xamlSource);
        XDocument xDocument;

        try
        {
            xDocument = XDocument.Parse(escapedDocument, LoadOptions.PreserveWhitespace);
        }
        catch (XmlException ex)
        {
            // The position and the quoted text are of the escaped document; report the source's.
            throw XmlEscapingService.ToSourceException(ex, escapedDocument);
        }

        var manipulatedDocument = documentManipulationService.ManipulateDocument(xDocument);

        var ignoredNamespacesPrefixes = FindIgnoredNamespaces(manipulatedDocument);
        ApplyOptions(ignoredNamespacesPrefixes, options.IgnoreDesignTimeReferencePrefix);

        var formatted = Format(manipulatedDocument);
        var result = XmlEscapingService.UnescapeDocument(formatted);

        result = TrimLeadingWhitespace(result);

        return LineBreakService.Normalize(result, LineBreakService.Choose(xamlSource, options.LineEnding));
    }

    private void ApplyOptions(
        IList<string> ignoredNamespacesPrefixes,
        bool ignoreDesignTimeReferencePrefix)
    {
        var indentService = new IndentService(options);
        var markupExtensionFormatter = new MarkupExtensionFormatter(options.NoNewLineMarkupExtensions.ToList());
        var attributeInfoFactory = new AttributeInfoFactory(
            new MarkupExtensionParser(),
            GetAttributeOrderRules(),
            ignoredNamespacesPrefixes,
            ignoreDesignTimeReferencePrefix);
        var attributeInfoFormatter = new AttributeInfoFormatter(
            markupExtensionFormatter,
            indentService);

        documentProcessors = new Dictionary<XmlNodeType, IDocumentProcessor>
        {
            { XmlNodeType.Element, new ElementDocumentProcessor(options, attributeInfoFactory, attributeInfoFormatter, indentService) },
            { XmlNodeType.Text, new TextDocumentProcessor(indentService) },
            { XmlNodeType.CDATA, new CdataDocumentProcessor(indentService) },
            { XmlNodeType.ProcessingInstruction, new ProcessInstructionDocumentProcessor(indentService) },
            { XmlNodeType.Comment, new CommentDocumentProcessor(options, indentService) },
            { XmlNodeType.Whitespace, new WhitespaceDocumentProcessor() },
            { XmlNodeType.SignificantWhitespace, new SignificantWhitespaceDocumentProcessor() },
            { XmlNodeType.EndElement, new EndElementDocumentProcessor(options, indentService) },
            { XmlNodeType.XmlDeclaration, new XmlDeclarationDocumentProcessor() },
        };
    }

    /// <summary>
    /// Returns the attribute order rules for the current options. Building them compiles one
    /// regex per rule, so they are reused across documents for as long as the rule groups in
    /// the options stay the same (the options can be changed between calls).
    /// </summary>
    private AttributeOrderRules GetAttributeOrderRules()
    {
        var ruleGroups = options.AttributeOrderingRuleGroups;

        if (attributeOrderRules is null
            || attributeOrderRulesSource is null
            || ruleGroups is null
            || !attributeOrderRulesSource.SequenceEqual(ruleGroups, StringComparer.Ordinal))
        {
            attributeOrderRules = new AttributeOrderRules(options);
            attributeOrderRulesSource = ruleGroups?.ToArray();
        }

        return attributeOrderRules;
    }

    private IList<string> FindIgnoredNamespaces(string xamlSource)
    {
        using var sourceReader = new StringReader(xamlSource);
        using var xmlReader = XmlReader.Create(sourceReader);

        while (!xmlReader.Read() || xmlReader.NodeType != XmlNodeType.Element)
        {
            if (xmlReader.EOF)
            {
                return Array.Empty<string>();
            }
        }

        if (xmlReader.EOF)
        {
            return Array.Empty<string>();
        }

        if (!xmlReader.MoveToFirstAttribute())
        {
            return Array.Empty<string>();
        }

        var ignoredNamespacesPrefixes = new List<string>();

        do
        {
            var prefix = xmlReader.LocalName;
            var namespaceUri = xmlReader.Value.ReplaceOrdinal($"[{prefix}]", string.Empty);

            if (ignoredNamespacesInOrdering.Contains(namespaceUri, StringComparer.Ordinal))
            {
                ignoredNamespacesPrefixes.Add(prefix);
            }
        }
        while (xmlReader.MoveToNextAttribute());

        return ignoredNamespacesPrefixes;
    }

    private string Format(string xamlSource)
    {
        if (documentProcessors is null)
        {
            throw new InvalidOperationException("ApplyOptions must be called before Format.");
        }

        var output = new StringBuilder();

        using var sourceReader = new StringReader(xamlSource);
        using var xmlReader = XmlReader.Create(sourceReader);
        var elementProcessContext = new ElementProcessContext();

        while (xmlReader.Read())
        {
            if (documentProcessors.TryGetValue(xmlReader.NodeType, out var processor))
            {
                processor.Process(xmlReader, output, elementProcessContext);
            }
            else
            {
                Trace.TraceInformation("Unprocessed NodeType: {0} Name: {1} Value: {2}", xmlReader.NodeType, xmlReader.Name, xmlReader.Value);
            }
        }

        return output.ToString();
    }

    private static string TrimLeadingWhitespace(string content)
    {
        var index = content.IndexOf("<", StringComparison.Ordinal);
        if (index > 0)
        {
            return content[index..];
        }

        return content;
    }
}