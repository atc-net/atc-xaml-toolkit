namespace Atc.XamlToolkit.XamlStyler;

/// <summary>
/// Main XAML styling service. Formats XAML documents according to the provided options.
/// </summary>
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
    private readonly XamlLanguageOptions xamlLanguageOptions;
    private readonly XmlEscapingService xmlEscapingService;
    private Dictionary<XmlNodeType, IDocumentProcessor>? documentProcessors;
    private AttributeOrderRules? attributeOrderRules;
    private string[]? attributeOrderRulesSource;

    /// <summary>
    /// Initializes a new instance of the <see cref="XamlStylerService"/> class.
    /// </summary>
    /// <param name="options">The formatting options.</param>
    /// <param name="xamlLanguageOptions">Optional XAML language options.</param>
    public XamlStylerService(
        IXamlStylerOptions options,
        XamlLanguageOptions? xamlLanguageOptions = null)
    {
        if (options is null)
        {
            throw new ArgumentNullException(nameof(options));
        }

        xmlEscapingService = new XmlEscapingService();
        documentManipulationService = new DocumentManipulationService(options);
        this.options = options;
        this.xamlLanguageOptions = xamlLanguageOptions ?? new XamlLanguageOptions();
    }

    /// <summary>
    /// Styles a XAML document string and returns the formatted result.
    /// </summary>
    /// <param name="xamlSource">The XAML source string to format.</param>
    /// <returns>The formatted XAML string.</returns>
    public string StyleDocument(string xamlSource)
    {
        if (!documentManipulationService.AllowProcessing)
        {
            return xamlSource;
        }

        var escapedDocument = xmlEscapingService.EscapeDocument(xamlSource);
        XDocument xDocument;

        try
        {
            xDocument = XDocument.Parse(escapedDocument, LoadOptions.PreserveWhitespace);
        }
        catch (XmlException ex)
        {
            // The position and the quoted text are of the escaped document; report the source's.
            throw xmlEscapingService.ToSourceException(ex, escapedDocument);
        }

        var manipulatedDocument = documentManipulationService.ManipulateDocument(xDocument);

        var ignoredNamespacesPrefixes = FindIgnoredNamespaces(manipulatedDocument);
        ApplyOptions(ignoredNamespacesPrefixes, options.IgnoreDesignTimeReferencePrefix);

        var formatted = Format(manipulatedDocument);
        var result = xmlEscapingService.UnescapeDocument(formatted);

        result = TrimLeadingWhitespace(result);

        return ApplyLineEnding(result);
    }

    /// <summary>
    /// Styles a XAML file in place. Returns true if the file was modified.
    /// </summary>
    /// <remarks>
    /// The file is written through a temporary file, so a failed write never leaves half a file. A file that another
    /// program saved while it was styled is left as that program saved it, and false is returned.
    /// </remarks>
    /// <param name="filePath">The path to the XAML file.</param>
    /// <param name="forceUtf8Bom">When true, always writes files with UTF-8 BOM regardless of original encoding.</param>
    /// <returns>True if the file was modified; otherwise, false.</returns>
    public bool StyleFile(
        string filePath,
        bool forceUtf8Bom = false)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("XAML file not found.", filePath);
        }

        string originalContent;
        Encoding detectedEncoding;
        var bytesRead = File.ReadAllBytes(filePath);

        // Invalid bytes throw instead of being replaced with U+FFFD: a file in another encoding
        // (without a byte order mark) must not be rewritten with its content damaged.
        using (var stream = new MemoryStream(bytesRead, writable: false))
        using (var reader = new StreamReader(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true), detectEncodingFromByteOrderMarks: true))
        {
            originalContent = reader.ReadToEnd();
            detectedEncoding = reader.CurrentEncoding;
        }

        var formattedContent = StyleDocument(originalContent);

        if (string.Equals(originalContent, formattedContent, StringComparison.Ordinal))
        {
            return false;
        }

        var writeEncoding = forceUtf8Bom
            ? new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)
            : detectedEncoding;

        // Through a temporary file, so a failed write never leaves half a file; a file another program saved
        // while it was styled is left as that program saved it.
        return Processing.AtomicFileWriter.WriteIfUnchanged(filePath, formattedContent, writeEncoding, bytesRead);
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
            { XmlNodeType.Element, new ElementDocumentProcessor(options, xamlLanguageOptions, attributeInfoFactory, attributeInfoFormatter, indentService, xmlEscapingService) },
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

    private string ApplyLineEnding(string content) =>
        options.LineEnding switch
        {
            LineEnding.LF => content.ReplaceOrdinal("\r\n", "\n"),
            LineEnding.CRLF => content.ReplaceOrdinal("\r\n", "\n").ReplaceOrdinal("\n", "\r\n"),
            _ => content,
        };
}