namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// The diagnostics that check a name (<c>AtcXamlToolkit0005</c>, <c>AtcXamlToolkit0006</c>) must name a generated
/// property or command exactly as the generator does.
/// </summary>
/// <remarks>
/// Each case runs twice: with the toolkit namespace imported, so the attribute resolves and its arguments are read
/// as a consumer's build reads them, and without, so the generator falls back to reading the attribute's text.
/// </remarks>
public sealed class ViewModelGeneratorTests_GeneratedNames : GeneratorTestBase
{
    [Theory]
    [InlineData("\" \"", true)]
    [InlineData("\" \"", false)]
    [InlineData("\"\"", true)]
    [InlineData("\"\"", false)]
    [InlineData("commandName: \" \"", true)]
    public void NotifyCanExecuteChangedFor_ACommandWithoutAUsableName_IsKnownByTheNameOfItsMethod(
        string relayCommandArguments,
        bool attributeResolves)
    {
        var inputCode =
            $$"""
            {{(attributeResolves ? "using Atc.XamlToolkit.Mvvm;" : string.Empty)}}

            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
                private string firstName;

                [RelayCommand({{relayCommandArguments}})]
                private void Save()
                {
                }
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.DoesNotContain(diagnostics, d => d.Id == "AtcXamlToolkit0006");
        AssertCompilesWithAllGenerators(inputCode);
    }

    [Theory]
    [InlineData("\" \"", true)]
    [InlineData("\" \"", false)]
    [InlineData("\"\"", true)]
    [InlineData("\"\"", false)]
    public void NotifyPropertyChangedFor_APropertyWithoutAUsableName_IsKnownByTheNameOfItsField(
        string observablePropertyArguments,
        bool attributeResolves)
    {
        var inputCode =
            $$"""
            {{(attributeResolves ? "using Atc.XamlToolkit.Mvvm;" : string.Empty)}}

            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                [NotifyPropertyChangedFor(nameof(LastName))]
                private string firstName;

                [ObservableProperty({{observablePropertyArguments}})]
                private string lastName;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.DoesNotContain(diagnostics, d => d.Id == "AtcXamlToolkit0005");
        AssertCompilesWithAllGenerators(inputCode);
    }
}