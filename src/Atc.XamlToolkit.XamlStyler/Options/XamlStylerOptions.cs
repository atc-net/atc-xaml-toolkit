namespace Atc.XamlToolkit.XamlStyler.Options;

/// <summary>
/// The formatting options: the settings of a <c>Settings.XamlStyler</c> file, plus <see cref="LineEnding"/>.
/// A new instance has the defaults of the XAML Styler extension for Visual Studio.
/// </summary>
/// <remarks>
/// <see cref="Processing.XamlStylerSettingsResolver"/> finds the options for a file. <see cref="Parse"/> reads the text of a
/// <c>Settings.XamlStyler</c> file.
/// </remarks>
public sealed class XamlStylerOptions : IXamlStylerOptions
{
    private const int FallbackIndentSize = 4;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    [JsonPropertyName("IndentSize")]
    public int IndentSize { get; set; } = FallbackIndentSize;

    [JsonPropertyName("IndentWithTabs")]
    public bool? IndentWithTabs { get; set; }

    [JsonPropertyName("AttributesTolerance")]
    public int AttributesTolerance { get; set; } = 2;

    [JsonPropertyName("KeepFirstAttributeOnSameLine")]
    public bool KeepFirstAttributeOnSameLine { get; set; }

    [JsonPropertyName("FirstLineAttributes")]
    public string FirstLineAttributes { get; set; } = string.Empty;

    [JsonPropertyName("MaxAttributeCharactersPerLine")]
    public int MaxAttributeCharactersPerLine { get; set; }

    [JsonPropertyName("MaxAttributesPerLine")]
    public int MaxAttributesPerLine { get; set; } = 1;

    [JsonPropertyName("NewlineExemptionElements")]
    public string NoNewLineElements { get; set; } = "RadialGradientBrush, GradientStop, LinearGradientBrush, ScaleTransform, SkewTransform, RotateTransform, TranslateTransform, Trigger, Condition, Setter";

    [JsonPropertyName("SeparateByGroups")]
    public bool PutAttributeOrderRuleGroupsOnSeparateLines { get; set; }

    [JsonPropertyName("AttributeIndentation")]
    public int AttributeIndentation { get; set; }

    [JsonPropertyName("RemoveDesignTimeReferences")]
    public bool RemoveDesignTimeReferences { get; set; }

    [JsonPropertyName("AttributeIndentationStyle")]
    public AttributeIndentationStyle AttributeIndentationStyle { get; set; } = AttributeIndentationStyle.Spaces;

    [JsonPropertyName("IgnoreDesignTimeReferencePrefix")]
    public bool IgnoreDesignTimeReferencePrefix { get; set; }

    [JsonPropertyName("EnableAttributeReordering")]
    public bool EnableAttributeReordering { get; set; } = true;

    [SuppressMessage("Performance", "CA1819:Properties should not return arrays", Justification = "Required for serialization/deserialization")]
    [JsonPropertyName("AttributeOrderingRuleGroups")]
    public string[] AttributeOrderingRuleGroups { get; set; } =
    [
        "x:Class",
        "xmlns, xmlns:x",
        "xmlns:*",
        "x:Key, Key, x:Name, Name, x:Uid, Uid, Title",
        "Grid.Row, Grid.RowSpan, Grid.Column, Grid.ColumnSpan, Canvas.Left, Canvas.Top, Canvas.Right, Canvas.Bottom",
        "Width, Height, MinWidth, MinHeight, MaxWidth, MaxHeight",
        "Margin, Padding, HorizontalAlignment, VerticalAlignment, HorizontalContentAlignment, VerticalContentAlignment, Panel.ZIndex",
        "*:*, *",
        "PageSource, PageIndex, Offset, Color, TargetName, Property, Value, StartPoint, EndPoint",
        "mc:Ignorable, d:IsDataSource, d:LayoutOverrides, d:IsStaticText",
        "Storyboard.*, From, To, Duration",
    ];

    [JsonPropertyName("OrderAttributesByName")]
    public bool OrderAttributesByName { get; set; } = true;

    [JsonPropertyName("PutEndingBracketOnNewLine")]
    public bool PutEndingBracketOnNewLine { get; set; }

    [JsonPropertyName("RemoveEndingTagOfEmptyElement")]
    public bool RemoveEndingTagOfEmptyElement { get; set; } = true;

    [JsonPropertyName("SpaceBeforeClosingSlash")]
    public bool SpaceBeforeClosingSlash { get; set; } = true;

    [JsonPropertyName("RootElementLineBreakRule")]
    public LineBreakRule RootElementLineBreakRule { get; set; } = LineBreakRule.Default;

    [JsonPropertyName("ReorderVSM")]
    public VisualStateManagerRule ReorderVSM { get; set; } = VisualStateManagerRule.Last;

    [JsonPropertyName("ReorderGridChildren")]
    public bool ReorderGridChildren { get; set; }

    [JsonPropertyName("ReorderCanvasChildren")]
    public bool ReorderCanvasChildren { get; set; }

    [JsonPropertyName("ReorderSetters")]
    public ReorderSettersBy ReorderSetters { get; set; } = ReorderSettersBy.None;

    [JsonPropertyName("FormatMarkupExtension")]
    public bool FormatMarkupExtension { get; set; } = true;

    [JsonPropertyName("NoNewLineMarkupExtensions")]
    public string NoNewLineMarkupExtensions { get; set; } = "x:Bind, Binding";

    [JsonPropertyName("ThicknessSeparator")]
    public ThicknessStyle ThicknessStyle { get; set; } = ThicknessStyle.Comma;

    [JsonPropertyName("ThicknessAttributes")]
    public string ThicknessAttributes { get; set; } = "Margin, Padding, BorderThickness, ThumbnailClipMargin";

    [JsonPropertyName("CommentPadding")]
    public int CommentSpaces { get; set; } = 2;

    /// <summary>
    /// Gets or sets the line breaks of the formatted document. <see cref="LineEnding.Preserve"/>, the default, keeps
    /// the line break the document uses. Not part of <c>Settings.XamlStyler</c>: the resolver takes it from
    /// <c>end_of_line</c> in <c>.editorconfig</c>.
    /// </summary>
    [JsonIgnore]
    public LineEnding LineEnding { get; set; } = LineEnding.Preserve;

    [JsonPropertyName("SuppressProcessing")]
    public bool SuppressProcessing { get; set; }

    /// <summary>
    /// Creates a deep clone of this options instance.
    /// </summary>
    /// <returns>A new <see cref="XamlStylerOptions"/> instance with the same settings.</returns>
    public XamlStylerOptions Clone()
    {
        var clone = (XamlStylerOptions)MemberwiseClone();
        clone.AttributeOrderingRuleGroups = (string[])AttributeOrderingRuleGroups.Clone();
        return clone;
    }

    /// <summary>
    /// Creates options from the JSON text of a <c>Settings.XamlStyler</c> file. Settings the
    /// text leaves out keep their default value.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A setting may also be written with the name of its C# property, such as <c>ThicknessStyle</c>
    /// for <c>ThicknessSeparator</c>; when both are written, the setting name wins. Keys that are no
    /// setting are ignored. <c>XamlStylerSettingsResolver</c> reports both in
    /// <c>XamlStylerSettings.ConfigFileWarnings</c>.
    /// </para>
    /// <para>
    /// Throws when the text is not a valid configuration, so a tool can report the file.
    /// </para>
    /// </remarks>
    /// <param name="json">The JSON text.</param>
    /// <returns>The loaded options.</returns>
    /// <exception cref="JsonException">The text is not valid JSON or a value has the wrong type.</exception>
    public static XamlStylerOptions Parse(string json)
    {
        if (json is null)
        {
            throw new ArgumentNullException(nameof(json));
        }

        var options = JsonSerializer.Deserialize<XamlStylerOptions>(json, JsonOptions)
            ?? throw new JsonException("The configuration is empty (null).");

        SettingsFileKeys.ApplyOtherNames(json, options, JsonOptions);
        ThrowIfNotUsable(options);

        if (options.IndentSize <= 0)
        {
            options.IndentSize = FallbackIndentSize;
        }

        return options;
    }

    /// <summary>
    /// A null text or list, or an enum number with no name, deserializes without an error but
    /// fails every file later (NullReferenceException, NotImplementedException).
    /// </summary>
    private static void ThrowIfNotUsable(XamlStylerOptions loaded)
    {
        ThrowIfNull(loaded.FirstLineAttributes, "FirstLineAttributes");
        ThrowIfNull(loaded.NoNewLineElements, "NewlineExemptionElements");
        ThrowIfNull(loaded.NoNewLineMarkupExtensions, "NoNewLineMarkupExtensions");
        ThrowIfNull(loaded.ThicknessAttributes, "ThicknessAttributes");

        if (loaded.AttributeOrderingRuleGroups is null ||
            Array.Exists(loaded.AttributeOrderingRuleGroups, x => x is null))
        {
            throw new JsonException("'AttributeOrderingRuleGroups' must be a list of texts, without null.");
        }

        ThrowIfUndefined(loaded.AttributeIndentationStyle, "AttributeIndentationStyle");
        ThrowIfUndefined(loaded.RootElementLineBreakRule, "RootElementLineBreakRule");
        ThrowIfUndefined(loaded.ReorderVSM, "ReorderVSM");
        ThrowIfUndefined(loaded.ReorderSetters, "ReorderSetters");
        ThrowIfUndefined(loaded.ThicknessStyle, "ThicknessSeparator");
    }

    private static void ThrowIfNull(
        string? value,
        string key)
    {
        if (value is null)
        {
            throw new JsonException($"'{key}' must be a text, not null.");
        }
    }

    private static void ThrowIfUndefined<TEnum>(
        TEnum value,
        string key)
        where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(typeof(TEnum), value))
        {
            throw new JsonException($"'{key}' is {Convert.ToInt64(value, CultureInfo.InvariantCulture)}, which is not one of the values {string.Join(", ", Enum.GetNames(typeof(TEnum)))}.");
        }
    }
}