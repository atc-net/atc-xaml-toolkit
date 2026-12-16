namespace Atc.XamlToolkit.SourceGenerators.Tests.Analyzers;

/// <summary>
/// The warnings <see cref="MarkerFieldDiagnosticSuppressor"/> suppresses, and the ones it leaves. It runs after the
/// generators, as in a build: the generated code uses the field of an <c>[ObservableProperty]</c>, and not a marker
/// field.
/// </summary>
public sealed class MarkerFieldDiagnosticSuppressorTests : GeneratorTestBase
{
    private static readonly ImmutableArray<DiagnosticAnalyzer> Analyzers =
    [
        new MarkerFieldDiagnosticSuppressor(),
        new PrivateFieldRulesTestAnalyzer(),
    ];

    [Fact]
    public async Task MarkerFields_Wpf_HaveTheirUnusedAndNoValueWarningsSuppressed()
    {
        const string inputCode =
            """
            #nullable enable
            namespace System.Windows
            {
                public sealed class RoutedEvent;
            }

            namespace TestNamespace
            {
                public partial class TestControl
                {
                    [DependencyProperty]
                    private string text;

                    [DependencyProperty]
                    private int count;

                    [RoutedEvent]
                    private static readonly System.Windows.RoutedEvent clicked;

                    public TestControl()
                    {
                    }
                }

                public static partial class TestHelper
                {
                    [AttachedProperty]
                    private static string label;
                }
            }
            """;

        var warnings = await GetInputWarningsAfterGeneratorsAsync(Analyzers, inputCode);

        warnings.Should().NotContain(x => x.Id == "AD0001");
        warnings.Select(x => x.Id).Distinct(StringComparer.Ordinal).Should().BeEquivalentTo("CS0169", "CS8618", "CA1823", "IDE0051", "IDE0044");
        warnings.Select(FieldOf).Distinct(StringComparer.Ordinal).Should().BeEquivalentTo("text", "count", "clicked", "label");
        warnings.Should().OnlyContain(x => x.IsSuppressed);
    }

    [Fact]
    public async Task MarkerField_Avalonia_HasItsUnusedAndNoValueWarningsSuppressed()
    {
        const string inputCode =
            """
            #nullable enable
            namespace AvaloniaTests;

            public partial class TestControl : global::Avalonia.Controls.Control
            {
                [StyledProperty]
                private string text;
            }
            """;

        var warnings = await GetInputWarningsAfterGeneratorsAsync(Analyzers, inputCode);

        warnings.Should().NotContain(x => x.Id == "AD0001");
        warnings.Select(x => x.Id).Distinct(StringComparer.Ordinal).Should().BeEquivalentTo("CS0169", "CS8618", "CA1823", "IDE0051", "IDE0044");
        warnings.Should().OnlyContain(x => x.IsSuppressed);
    }

    /// <summary>
    /// The required property sets the field: every object initializer has to set the property.
    /// </summary>
    /// <param name="constructor">The constructor the view model declares; empty for none.</param>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Theory]
    [InlineData("")]
    [InlineData("public TestViewModel() { }")]
    public async Task RequiredObservableProperty_HasItsNoValueWarningSuppressed(
        string constructor)
    {
        var inputCode =
            $$"""
              #nullable enable
              namespace TestNamespace;

              public partial class TestViewModel : ViewModelBase
              {
                  [ObservableProperty(IsRequired = true)]
                  private string name;

                  {{constructor}}
              }
              """;

        var warnings = await GetInputWarningsAfterGeneratorsAsync(Analyzers, inputCode);

        warnings.Should().NotContain(x => x.Id == "AD0001");
        warnings.Should().ContainSingle(x => x.Id == "CS8618").Which.IsSuppressed.Should().BeTrue();
    }

    [Theory]
    [InlineData("public partial class TestControl { [DependencyProperty] private int count; private int plain; }", "plain", "CS0169")]
    [InlineData("public partial class TestControl { [DependencyProperty] private int count; private int plain; }", "plain", "CA1823")]
    [InlineData("public partial class TestControl { [DependencyProperty] private int count; public int Read() => count; }", "count", "CS0649")]
    [InlineData("public partial class TestControl { [DependencyProperty] private int count; public string Name() => nameof(count); }", "count", "CS0649")]
    [InlineData("public partial class TestControl { [DependencyProperty] private int seeded = 4; }", "seeded", "CS0414")]
    [InlineData("public partial class TestViewModel : ViewModelBase { [ObservableProperty] private string title; }", "title", "CS8618")]
    [InlineData("public partial class TestViewModel : ViewModelBase { [ObservableProperty] private string title; public TestViewModel() { } }", "title", "CS8618")]
    [InlineData("public class TestViewModel : ViewModelBase { [ObservableProperty(IsRequired = true)] private string name; }", "name", "CS8618")]
    public async Task Warning_ThatTellsSomethingTrue_IsNotSuppressed(
        string declarations,
        string fieldName,
        string diagnosticId)
    {
        var warnings = await GetInputWarningsAfterGeneratorsAsync(
            Analyzers,
            "#nullable enable\r\nnamespace TestNamespace;\r\n\r\n" + declarations);

        warnings.Should().NotContain(x => x.Id == "AD0001");
        warnings.Should().ContainSingle(x => x.Id == diagnosticId && FieldOf(x) == fieldName)
            .Which.IsSuppressed.Should().BeFalse();
    }

    /// <summary>
    /// CS8618 is reported at the constructor when the class has one, with the field as its additional location.
    /// </summary>
    private static string FieldOf(Diagnostic diagnostic)
    {
        var location = diagnostic.Id == "CS8618" && diagnostic.AdditionalLocations.Count > 0
            ? diagnostic.AdditionalLocations[0]
            : diagnostic.Location;

        return location.SourceTree!.GetText(TestContext.Current.CancellationToken).ToString(location.SourceSpan);
    }
}