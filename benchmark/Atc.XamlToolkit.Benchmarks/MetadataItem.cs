namespace Atc.XamlToolkit.Benchmarks;

/// <summary>
/// A settings object as a property grid shows it: ten properties with metadata, one hidden and one
/// without metadata.
/// </summary>
[SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "A property grid reads instance properties.")]
internal sealed class MetadataItem
{
    [PropertyDisplay("Name", "General", 1)]
    public string Name { get; set; } = string.Empty;

    [PropertyDisplay(GroupName = "General", Order = 2)]
    [Description("A longer text about the item.")]
    [PropertyEditorHint(EditorHint.MultiLineText)]
    public string Notes { get; set; } = string.Empty;

    [PropertyDisplay(GroupName = "General", Order = 3)]
    public bool IsEnabled { get; set; }

    [PropertyDisplay(GroupName = "Size", Order = 1)]
    [PropertyRange(0, 1000, 10)]
    public double Width { get; set; }

    [PropertyDisplay(GroupName = "Size", Order = 2)]
    [PropertyRange(0, 1000, 10)]
    public double Height { get; set; }

    [PropertyDisplay(GroupName = "Size", Order = 3)]
    [System.ComponentModel.DataAnnotations.Range(0, 100)]
    public int Margin { get; set; }

    [PropertyDisplay]
    [Category("Appearance")]
    public string Color { get; set; } = string.Empty;

    [PropertyDisplay]
    [Category("Appearance")]
    [DisplayName("Font size")]
    [System.ComponentModel.DataAnnotations.Range(typeof(decimal), "6", "72")]
    public decimal FontSize { get; set; }

    [PropertyDisplay]
    [Category("Appearance")]
    public int Opacity { get; set; }

    [PropertyDisplay(GroupName = "Advanced")]
    public Guid Id { get; } = Guid.NewGuid();

    [PropertyDisplay(GroupName = "Advanced")]
    [PropertyBrowsable(false)]
    public string Hidden { get; set; } = string.Empty;

    public string NotShown { get; set; } = string.Empty;
}