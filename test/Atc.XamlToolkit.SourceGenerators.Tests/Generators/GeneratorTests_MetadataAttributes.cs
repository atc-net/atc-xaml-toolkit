namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

// The Metadata attributes allow fields so that they can go on an [ObservableProperty] field:
// PropertyMetadataDescriptor reads properties, so the generated property must carry them.
public sealed class GeneratorTests_MetadataAttributes : GeneratorTestBase
{
    [Fact]
    public void MetadataAttributes_OnAnObservablePropertyField_AreCopiedToTheProperty()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class SettingsViewModel : ViewModelBase
            {
                [ObservableProperty]
                [Atc.XamlToolkit.Metadata.PropertyDisplay("Volume", GroupName = "Audio", Order = 2)]
                [Atc.XamlToolkit.Metadata.PropertyRange(0, 100)]
                [Atc.XamlToolkit.Metadata.PropertyBrowsable(false)]
                [Atc.XamlToolkit.Metadata.PropertyEditorHint(Atc.XamlToolkit.Metadata.EditorHint.Slider)]
                private int volume;
            }
            """;

        var generatedCode = string.Join(Environment.NewLine, GetSourcesGeneratedForAvaloniaConsumer(inputCode));

        Assert.Contains("[global::Atc.XamlToolkit.Metadata.PropertyDisplayAttribute(\"Volume\", GroupName = \"Audio\", Order = 2)]", generatedCode, StringComparison.Ordinal);
        Assert.Contains("[global::Atc.XamlToolkit.Metadata.PropertyRangeAttribute(0, 100)]", generatedCode, StringComparison.Ordinal);
        Assert.Contains("[global::Atc.XamlToolkit.Metadata.PropertyBrowsableAttribute(false)]", generatedCode, StringComparison.Ordinal);
        Assert.Contains("[global::Atc.XamlToolkit.Metadata.PropertyEditorHintAttribute(global::Atc.XamlToolkit.Metadata.EditorHint.Slider)]", generatedCode, StringComparison.Ordinal);
    }
}