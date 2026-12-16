namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// The Metadata attributes allow fields so that they can go on an [ObservableProperty] field:
/// PropertyMetadataDescriptor reads properties, so the generated property must carry them.
/// </summary>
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

    /// <summary>
    /// On any other field nothing reads them, so they are reported where they are written.
    /// </summary>
    /// <param name="declarations">The class with a Metadata attribute on a field without <c>[ObservableProperty]</c>.</param>
    /// <param name="expectedLocatedText">The text the diagnostic points to: the Metadata attribute.</param>
    [Theory]
    [InlineData("public partial class SettingsViewModel : ViewModelBase { [Atc.XamlToolkit.Metadata.PropertyDisplay(\"Volume\")] private int volume; }", "Atc.XamlToolkit.Metadata.PropertyDisplay(\"Volume\")")]
    [InlineData("public partial class SettingsViewModel : ViewModelBase { [Atc.XamlToolkit.Metadata.PropertyRange(0, 100)] private int volume; }", "Atc.XamlToolkit.Metadata.PropertyRange(0, 100)")]
    [InlineData("public partial class SettingsViewModel : ViewModelBase { [Atc.XamlToolkit.Metadata.PropertyEditorHint(Atc.XamlToolkit.Metadata.EditorHint.Slider)] private int volume; }", "Atc.XamlToolkit.Metadata.PropertyEditorHint(Atc.XamlToolkit.Metadata.EditorHint.Slider)")]
    [InlineData("public partial class SettingsViewModel : ViewModelBase { [Atc.XamlToolkit.Metadata.PropertyBrowsableAttribute(false)] private int volume; }", "Atc.XamlToolkit.Metadata.PropertyBrowsableAttribute(false)")]
    [InlineData("public class Settings { [Atc.XamlToolkit.Metadata.PropertyDisplay] public int Volume; }", "Atc.XamlToolkit.Metadata.PropertyDisplay")]
    public void MetadataAttribute_OnAFieldWithoutObservableProperty_IsReportedAtTheAttribute(
        string declarations,
        string expectedLocatedText)
    {
        // Arrange
        var inputCode = "namespace TestNamespace;\r\n\r\n" + declarations;

        // Act
        var diagnostics = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode);

        // Assert
        var diagnostic = diagnostics
            .Should()
            .ContainSingle(x => x.Id == "AtcXamlToolkit0029")
            .Subject;

        diagnostic.Severity.Should().Be(DiagnosticSeverity.Warning);
        diagnostic.Location.Kind.Should().Be(LocationKind.SourceFile);
        inputCode.Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length).Should().Be(expectedLocatedText);
    }

    [Theory]
    [InlineData("public partial class SettingsViewModel : ViewModelBase { [ObservableProperty] [Atc.XamlToolkit.Metadata.PropertyDisplay(\"Volume\")] private int volume; }")]
    [InlineData("public class Settings { [Atc.XamlToolkit.Metadata.PropertyDisplay(\"Volume\")] public int Volume { get; set; } }")]
    [InlineData("namespace Other { [System.AttributeUsage(System.AttributeTargets.Field)] public sealed class PropertyDisplayAttribute : System.Attribute { } } public class Settings { [Other.PropertyDisplay] public int Volume; }")]
    public void MetadataAttribute_WhereItIsRead_IsNotReported(
        string declarations)
    {
        // Arrange
        var inputCode = "namespace TestNamespace;\r\n\r\n" + declarations;

        // Act
        var ids = GetGeneratorDiagnosticIdsForAvaloniaConsumer(inputCode);

        // Assert
        ids.Should().NotContain("AtcXamlToolkit0029");
    }
}