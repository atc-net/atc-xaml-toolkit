namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// The diagnostics that check a name (<c>AtcXamlToolkit0005</c>, <c>AtcXamlToolkit0006</c>) must name a generated
/// property or command exactly as the generator does.
/// </summary>
/// <remarks>
/// Each case runs twice: with the attributes written by name, so they resolve and their arguments are read as a
/// consumer's build reads them, and behind a namespace that does not exist, as in the IDE while a using directive
/// is missing, so the generator reads the attributes' syntax. Only the first compiles.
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
        var prefix = AttributePrefix(attributeResolves);
        var inputCode =
            $$"""
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [{{prefix}}ObservableProperty]
                [{{prefix}}NotifyCanExecuteChangedFor(nameof(SaveCommand))]
                private string firstName;

                [{{prefix}}RelayCommand({{relayCommandArguments}})]
                private void Save()
                {
                }
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.DoesNotContain(diagnostics, d => d.Id == "AtcXamlToolkit0006");

        if (attributeResolves)
        {
            AssertCompilesWithAllGenerators(inputCode);
        }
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
        var prefix = AttributePrefix(attributeResolves);
        var inputCode =
            $$"""
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [{{prefix}}ObservableProperty]
                [{{prefix}}NotifyPropertyChangedFor(nameof(LastName))]
                private string firstName;

                [{{prefix}}ObservableProperty({{observablePropertyArguments}})]
                private string lastName;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.DoesNotContain(diagnostics, d => d.Id == "AtcXamlToolkit0005");

        if (attributeResolves)
        {
            AssertCompilesWithAllGenerators(inputCode);
        }
    }

    /// <summary>
    /// The generators match attributes by simple name, so one behind a namespace that does not exist is still theirs.
    /// </summary>
    private static string AttributePrefix(bool attributeResolves)
        => attributeResolves
            ? string.Empty
            : "Missing.";
}