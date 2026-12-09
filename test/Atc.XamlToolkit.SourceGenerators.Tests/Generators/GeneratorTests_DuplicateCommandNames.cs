namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// Two <c>[RelayCommand]</c> that generate a command of the same name, in a view model, a DTO view
/// model and a control: the first is generated, the others are left out and reported as
/// <c>AtcXamlToolkit0001</c>, and the other commands of the class are generated as usual.
/// A view model named like a helper is seen by both generators and reported once.
/// </summary>
public sealed class GeneratorTests_DuplicateCommandNames : GeneratorTestBase
{
    private const string AvaloniaHead = "using Atc.XamlToolkit.Controls.Attributes;\r\n\r\nnamespace Contoso.App;\r\n\r\n";
    private const string DuplicateCommandNameDiagnosticId = "AtcXamlToolkit0001";

    private const string Members =
        """

        {
            [RelayCommand("Go")]
            public void GoAlpha() { }

            [RelayCommand("Go")]
            public void GoBeta() { }

            [RelayCommand]
            public void Save() { }

            [RelayCommand("Fetch", SupportsCancellation = true)]
            public async System.Threading.Tasks.Task FetchGammaAsync(System.Threading.CancellationToken cancellationToken)
                => await System.Threading.Tasks.Task.Delay(1, cancellationToken);

            [RelayCommand("Fetch", SupportsCancellation = true)]
            public async System.Threading.Tasks.Task FetchDeltaAsync(System.Threading.CancellationToken cancellationToken)
                => await System.Threading.Tasks.Task.Delay(1, cancellationToken);
        }
        """;

    private static int CountOf(
        string text,
        string value)
        => text.Split(value).Length - 1;

    [Theory]
    [InlineData("public partial class TestViewModel : ViewModelBase")]
    [InlineData("public partial class MyControl : global::Avalonia.Controls.UserControl")]
    [InlineData("public partial class ToolbarHelper : ViewModelBase")]
    [InlineData("public class PersonDto { public string Name { get; set; } = \"\"; }\r\n\r\n[ObservableDtoViewModel(typeof(PersonDto))]\r\npublic partial class PersonViewModel : ViewModelBase")]
    public void TwoCommandsWithTheSameName_TheFirstIsGeneratedAndTheOtherIsReported(
        string classDeclaration)
    {
        // Arrange
        var inputCode = AvaloniaHead + classDeclaration + Members;

        // Act
        var diagnostics = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode)
            .Where(x => x.Id == DuplicateCommandNameDiagnosticId)
            .OrderBy(x => x.Location.SourceSpan.Start)
            .ToList();
        var generated = string.Join(Environment.NewLine, GetSourcesGeneratedForAvaloniaConsumer(inputCode));

        // Assert
        AssertCompilesWithAllGenerators(inputCode);

        diagnostics.Should().HaveCount(2);
        diagnostics[0].Location.SourceSpan.Start.Should().Be(inputCode.IndexOf("RelayCommand(\"Go\")]\r\n    public void GoBeta", StringComparison.Ordinal));
        diagnostics[1].Location.SourceSpan.Start.Should().Be(inputCode.IndexOf("RelayCommand(\"Fetch\", SupportsCancellation = true)]\r\n    public async System.Threading.Tasks.Task FetchDeltaAsync", StringComparison.Ordinal));

        generated.Should().Contain("GoAlpha").And.NotContain("GoBeta");
        generated.Should().Contain("FetchGammaAsync").And.NotContain("FetchDeltaAsync");
        generated.Should().Contain("SaveCommand");
        CountOf(generated, "void CancelFetch(").Should().Be(1);
        CountOf(generated, "FetchCommand.Dispose();").Should().Be(1);
    }
}