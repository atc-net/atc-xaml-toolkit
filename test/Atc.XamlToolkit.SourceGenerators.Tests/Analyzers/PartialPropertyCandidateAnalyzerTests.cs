namespace Atc.XamlToolkit.SourceGenerators.Tests.Analyzers;

/// <summary>
/// <c>AtcXamlToolkit0041</c> and <c>AtcXamlToolkit0042</c>: an attributed field the generator made a property for can be
/// a partial property. A field the conversion refuses is reported too, so what is left after a run is the to-do list;
/// a field that cannot be a partial property at all is not.
/// </summary>
public sealed class PartialPropertyCandidateAnalyzerTests : GeneratorTestBase
{
    private const string ObservablePropertyId = "AtcXamlToolkit0041";
    private const string FrameworkElementId = "AtcXamlToolkit0042";
    private const string WpfTypes = Generators.FrameworkElementGeneratorTests_PartialProperty.WpfTypes;

    [Fact]
    public async Task Rules_AreOffByDefault()
    {
        var (diagnostics, errors) = await RunAnalyzerAfterGeneratorsAsync<PartialPropertyCandidateAnalyzer>(
            ViewModel("[ObservableProperty] private string name = string.Empty;"));

        errors.Should().BeEmpty();
        diagnostics.Should().BeEmpty();
    }

    [Theory]
    [InlineData("[ObservableProperty] private string name = string.Empty;", "Name")]
    [InlineData("[ObservableProperty] private readonly string name = string.Empty;", "Name")]
    [InlineData("[ObservableProperty(\"FullName\")] private string name = string.Empty;", "FullName")]
    [InlineData("[ObservableProperty] private int name; public void Add() => global::System.Threading.Interlocked.Increment(ref name);", "Name")]
    [InlineData("[ObservableProperty(AfterChangedCallback = \"Log(name)\")] private string name = string.Empty; private void Log(string value) { }", "Name")]
    public async Task ObservablePropertyField_IsReported(
        string members,
        string propertyName)
    {
        var (diagnostics, errors) = await RunRulesOffByDefaultAfterGeneratorsAsync<PartialPropertyCandidateAnalyzer>(ViewModel(members));

        errors.Should().BeEmpty();
        var diagnostic = diagnostics.Should().ContainSingle().Which;
        diagnostic.Id.Should().Be(ObservablePropertyId);
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Info);
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Be($"'name' can be the partial property '{propertyName}'");
        GetText(diagnostic).Should().Be("name");
    }

    [Theory]
    [InlineData("[DependencyProperty] private double value;", "value", "Value")]
    [InlineData("[DependencyProperty(IsReadOnly = true)] private readonly bool isAtMaximum;", "isAtMaximum", "IsAtMaximum")]
    [InlineData("[DependencyProperty] private global::System.Collections.ObjectModel.ObservableCollection<int> items = [];", "items", "Items")]
    [InlineData("[DependencyProperty, global::System.ComponentModel.Category(\"Layout\")] private int count;", "count", "Count")]
    [InlineData("[DependencyProperty(IsReadOnly = true, SetterAccessModifier = PropertyAccessModifier.Public)] private int total;", "total", "Total")]
    public async Task DependencyPropertyField_IsReported(
        string members,
        string fieldName,
        string propertyName)
    {
        var (diagnostics, errors) = await RunRulesOffByDefaultAfterGeneratorsAsync<PartialPropertyCandidateAnalyzer>(
            WpfTypes,
            WpfControl(members));

        errors.Should().BeEmpty();
        var diagnostic = diagnostics.Should().ContainSingle().Which;
        diagnostic.Id.Should().Be(FrameworkElementId);
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Be($"'{fieldName}' can be the partial property '{propertyName}'");
        GetText(diagnostic).Should().Be(fieldName);
    }

    [Fact]
    public async Task StyledPropertyField_IsReported()
    {
        var (diagnostics, errors) = await RunRulesOffByDefaultAfterGeneratorsForAvaloniaConsumerAsync<PartialPropertyCandidateAnalyzer>(
            """
            using Atc.XamlToolkit.Controls.Attributes;

            namespace TestNamespace;

            public partial class TestControl : global::Avalonia.Controls.UserControl
            {
                [StyledProperty]
                private double value;
            }
            """);

        errors.Should().BeEmpty();
        var diagnostic = diagnostics.Should().ContainSingle().Which;
        diagnostic.Id.Should().Be(FrameworkElementId);
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Be("'value' can be the partial property 'Value'");
    }

    /// <summary>
    /// A field that cannot be a partial property: it asks for no property, the generator made none for it, or its
    /// attribute is not the toolkit's.
    /// </summary>
    /// <param name="sources">The sources besides the WPF stubs.</param>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Theory]
    [MemberData(nameof(FieldsThatCannotBePartialProperties))]
    public async Task Field_IsNotReported(string[] sources)
    {
        var (diagnostics, _) = await RunRulesOffByDefaultAfterGeneratorsAsync<PartialPropertyCandidateAnalyzer>(
            [WpfTypes, .. sources]);

        diagnostics.Should().BeEmpty();
    }

    public static TheoryData<string[]> FieldsThatCannotBePartialProperties
        => new()
        {
            { [WpfControl("[DependencyProperty(GenerateClrAccessors = false)] private int count;")] },
            { [WpfControl("[DependencyProperty(GenerateClrAccessors = false)] private int count; public int Count { get => (int)GetValue(CountProperty); set => SetValue(CountProperty, value); }")] },
            { [WpfControl("[DependencyProperty] private int count; [DependencyProperty] private int _count;")] },
            { [ViewModel("[ObservableProperty] private string name = string.Empty; [ObservableProperty] private string _name = string.Empty;")] },
            { ["#nullable enable\nnamespace TestNamespace;\n\n[DependencyProperty<int>(\"Level\", DefaultValue = 5)]\npublic partial class LevelControl : System.Windows.Controls.UserControl\n{\n    [DependencyProperty] private int level;\n}"] },
            { ["namespace TestNamespace; [DependencyPropertyTemplate] public class Template { [DependencyProperty] private int count; }"] },
            { ["namespace TestNamespace; public class Plain : ViewModelBase { [ObservableProperty] private string name = string.Empty; }"] },
            { ["namespace TestNamespace; public class Plain : ViewModelBase { [ObservableProperty] private string name = string.Empty; public string Name { get; set; } = string.Empty; }"] },
            { ["namespace TestNamespace; public static partial class CountHelper { [AttachedProperty] private static int count; }"] },
            {
                [
                    "namespace Other { public sealed class ObservablePropertyAttribute : global::System.Attribute { } }",
                    "namespace TestNamespace; public partial class TestViewModel : ViewModelBase { [Other.ObservableProperty] private string name = string.Empty; }",
                ]
            },
        };

    [Theory]
    [InlineData(LanguageVersion.CSharp13, "[ObservableProperty] private string name = string.Empty;", false)]
    [InlineData(LanguageVersion.CSharp12, "[DependencyProperty] private double value;", true)]
    public async Task Field_BeforeItsCSharpVersion_IsNotReported(
        LanguageVersion languageVersion,
        string members,
        bool isControl)
    {
        var sources = isControl
            ? new[] { WpfTypes, WpfControl(members) }
            : [ViewModel(members)];

        var (diagnostics, _) = await RunRulesOffByDefaultAfterGeneratorsForLanguageVersionAsync<PartialPropertyCandidateAnalyzer>(languageVersion, sources);

        diagnostics.Should().BeEmpty();
    }

    [Theory]
    [InlineData(LanguageVersion.CSharp14, "[ObservableProperty] private string name = string.Empty;", false)]
    [InlineData(LanguageVersion.CSharp13, "[DependencyProperty] private double value;", true)]
    public async Task Field_AtItsCSharpVersion_IsReported(
        LanguageVersion languageVersion,
        string members,
        bool isControl)
    {
        var sources = isControl
            ? new[] { WpfTypes, WpfControl(members) }
            : [ViewModel(members)];

        var (diagnostics, _) = await RunRulesOffByDefaultAfterGeneratorsForLanguageVersionAsync<PartialPropertyCandidateAnalyzer>(languageVersion, sources);

        diagnostics.Should().ContainSingle();
    }

    private static string ViewModel(string members)
        => $$"""
             namespace TestNamespace;

             public partial class TestViewModel : ViewModelBase
             {
                 {{members}}
             }
             """;

    private static string WpfControl(string members)
        => $$"""
             #nullable enable
             namespace TestNamespace;

             public partial class TestControl : System.Windows.Controls.UserControl
             {
                 {{members}}
             }
             """;

    private static string GetText(Diagnostic diagnostic)
        => diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken).ToString(diagnostic.Location.SourceSpan);
}