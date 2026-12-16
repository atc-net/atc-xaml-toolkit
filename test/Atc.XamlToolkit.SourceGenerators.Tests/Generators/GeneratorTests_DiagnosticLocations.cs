namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// The warnings of the generators point at the code they are about, in its syntax tree, so
/// that <c>#pragma warning disable</c> applies to them.
/// </summary>
public sealed class GeneratorTests_DiagnosticLocations : GeneratorTestBase
{
    private const string AvaloniaHead = "using Atc.XamlToolkit.Controls.Attributes;\r\n\r\nnamespace Contoso.App;\r\n\r\n";

    private static string WithPragma(
        string id,
        string before,
        string reported,
        string after)
        => AvaloniaHead +
           before +
           "\r\n#pragma warning disable " + id + "\r\n" +
           reported +
           "\r\n#pragma warning restore " + id + "\r\n" +
           after;

    private static void AssertLocatedAt(
        Diagnostic diagnostic,
        string inputCode,
        int expectedStart,
        string expectedLocatedText)
    {
        diagnostic.Location.Kind.Should().Be(LocationKind.SourceFile);
        diagnostic.Location.SourceSpan.Start.Should().Be(expectedStart);
        inputCode.Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length).Should().Be(expectedLocatedText);
    }

    /// <summary>
    /// One case for each way a warning is reported: from the model of a framework element,
    /// from the field and the property template pipelines, from the model of a DTO view model
    /// and from the model of a view model.
    /// </summary>
    /// <param name="id">The id of the warning that the <c>#pragma</c> disables.</param>
    /// <param name="before">The code before the <c>#pragma warning disable</c>.</param>
    /// <param name="reported">The code the warning is reported at, between the two <c>#pragma</c> lines.</param>
    /// <param name="after">The code after the <c>#pragma warning restore</c>.</param>
    [Theory]
    [InlineData("AtcXamlToolkit0019", "public partial class MyControl : global::Avalonia.Controls.UserControl\r\n{\r\n    [StyledProperty(PropertyName = \"Value\")] private int first;", "    [StyledProperty(PropertyName = \"Value\")] private int second;", "}")]
    [InlineData("AtcXamlToolkit0012", "internal abstract class Members { [StyledProperty] private int count; }", "[UseDependencyPropertyTemplate(typeof(Members))]", "public partial class MyControl : global::Avalonia.Controls.UserControl { }")]
    [InlineData("AtcXamlToolkit0013", "[DependencyPropertyTemplate] internal abstract class Members { [StyledProperty] private int count; }", "[UseDependencyPropertyTemplate(typeof(Members), Exclude = [\"Nope\"])]", "public partial class MyControl : global::Avalonia.Controls.UserControl { }")]
    [InlineData("AtcXamlToolkit0013", "public partial class MyControl : global::Avalonia.Controls.UserControl\r\n{", "    [StyledProperty(PropertyName = \"not valid\")] private int count;", "}")]
    [InlineData("AtcXamlToolkit0003", "public partial class MyControl : global::Avalonia.Controls.UserControl\r\n{", "    [StyledProperty] public int count;", "}")]
    [InlineData("AtcXamlToolkit0020", "", "[DependencyPropertyTemplate] [StyledProperty<int>(\"Value\")]", "internal abstract class Members { [StyledProperty] private int count; }")]
    [InlineData("AtcXamlToolkit0013", "public class Person { public string Name { get; set; } = string.Empty; }", "[ObservableDtoViewModel(typeof(Person), UseIsDirty = true)]", "public partial class PersonViewModel : ObservableObject { }")]
    [InlineData("AtcXamlToolkit0018", "public class Person { public string InnerModel { get; set; } = string.Empty; public string Name { get; set; } = string.Empty; }", "[ObservableDtoViewModel(typeof(Person))]", "public partial class PersonViewModel : ViewModelBase { }")]
    [InlineData("AtcXamlToolkit0015", "", "public partial class TestViewModel : ViewModelBase", "{ private readonly global::Atc.XamlToolkit.Threading.IUiDispatcher? first; private readonly global::Atc.XamlToolkit.Threading.IUiDispatcher? second; [RelayCommand(AutoSetIsBusy = true)] public void Save() { } }")]
    [InlineData("AtcXamlToolkit0001", "public partial class TestViewModel : ViewModelBase\r\n{\r\n    [RelayCommand(\"Go\")] public void First() { }", "    [RelayCommand(\"Go\")] public void Second() { }", "}")]
    public void Warning_IsSuppressedByPragma(
        string id,
        string before,
        string reported,
        string after)
    {
        var inputCode = WithPragma(id, before, reported, after);

        var diagnostics = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode)
            .Where(x => x.Id == id)
            .ToList();

        diagnostics.Should().NotBeEmpty();
        diagnostics.Should().OnlyContain(x => x.IsSuppressed && x.Location.Kind == LocationKind.SourceFile);
    }

    /// <summary>
    /// The [UseDependencyPropertyTemplate] that names the type is where it is fixed.
    /// </summary>
    [Fact]
    public void TypeThatCannotBeUsedAsAPropertyTemplate_IsReportedAtTheAttributeThatNamesIt()
    {
        var inputCode = AvaloniaHead + "internal abstract class Members { [StyledProperty] private int count; } [UseDependencyPropertyTemplate(typeof(Members))] public partial class MyControl : global::Avalonia.Controls.UserControl { }";

        var diagnostic = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode)
            .Should()
            .ContainSingle(x => x.Id == "AtcXamlToolkit0012")
            .Subject;

        AssertLocatedAt(diagnostic, inputCode, inputCode.IndexOf("UseDependencyPropertyTemplate(", StringComparison.Ordinal), "UseDependencyPropertyTemplate(typeof(Members))");
    }

    /// <summary>
    /// Each [RelayCommand] after the first that generates a command of the same name is
    /// reported, and the message names the command.
    /// </summary>
    [Fact]
    public void RelayCommandsWithTheSameName_AreReportedAtTheAttributesAfterTheFirst()
    {
        var inputCode = AvaloniaHead + "public partial class TestViewModel : ViewModelBase { [RelayCommand(\"Go\")] public void First() { } [RelayCommand(\"Go\")] public void Second() { } [RelayCommand(\"Go\")] public void Third() { } }";

        var diagnostics = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode)
            .Where(x => x.Id == "AtcXamlToolkit0001")
            .OrderBy(x => x.Location.SourceSpan.Start)
            .ToList();

        diagnostics.Should().HaveCount(2);
        AssertLocatedAt(diagnostics[0], inputCode, inputCode.IndexOf("RelayCommand(\"Go\")] public void Second", StringComparison.Ordinal), "RelayCommand(\"Go\")");
        AssertLocatedAt(diagnostics[1], inputCode, inputCode.IndexOf("RelayCommand(\"Go\")] public void Third", StringComparison.Ordinal), "RelayCommand(\"Go\")");
        diagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Contain("'GoCommand'").And.Contain("'TestViewModel'");
    }

    /// <summary>
    /// The static constructor of the class is where the call to OverrideDefaultStyleKey goes.
    /// </summary>
    [Fact]
    public void DefaultStyleKeyNotOverridden_Wpf_IsReportedAtTheStaticConstructor()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            [DefaultStyleKey]
            public partial class MyControl : Control
            {
            #pragma warning disable AtcXamlToolkit0011
                static MyControl()
                {
                }
            #pragma warning restore AtcXamlToolkit0011
            }
            """;

        var diagnostic = RunGenerator<FrameworkElementGenerator>(inputCode).GeneratorResult.Diagnostics
            .Should()
            .ContainSingle(x => x.Id == "AtcXamlToolkit0011")
            .Subject;

        AssertLocatedAt(diagnostic, inputCode, inputCode.IndexOf("static MyControl()", StringComparison.Ordinal) + "static ".Length, "MyControl");
        diagnostic.IsSuppressed.Should().BeTrue();
    }
}