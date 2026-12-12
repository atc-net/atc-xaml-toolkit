namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// Attribute arguments that do not resolve, as while someone types a name that does not exist yet:
/// the generator keeps generating, and copies such a value as it is written.
/// </summary>
public sealed class GeneratorTests_ArgumentsThatDoNotResolve : GeneratorTestBase
{
    [Fact]
    public void RelayCommand_ParameterValues_WithAValueThatDoesNotResolve_CopiesTheValuesAsWritten()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [RelayCommand(ParameterValues = [UndeclaredEnum.Left, 1])]
                public void Turn(UndeclaredEnum direction, int steps)
                {
                }

                [ObservableProperty]
                private string name;
            }
            """;

        var (generatorResult, _) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.Null(generatorResult.Exception);
        var generatedCode = Assert.Single(generatorResult.GeneratedSources).SourceText.ToString();
        Assert.Contains("() => Turn(UndeclaredEnum.Left, 1)", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public string Name", generatedCode, StringComparison.Ordinal);
    }

    [Fact]
    public void RelayCommand_ParameterValue_ThatDoesNotResolve_CopiesTheValueAsWritten()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [RelayCommand(ParameterValue = UndeclaredEnum.Left)]
                public void Turn(UndeclaredEnum direction)
                {
                }
            }
            """;

        var (generatorResult, _) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.Null(generatorResult.Exception);
        var generatedCode = Assert.Single(generatorResult.GeneratedSources).SourceText.ToString();
        Assert.Contains("() => Turn(UndeclaredEnum.Left)", generatedCode, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("ParameterValues = null")]
    [InlineData("ParameterValues = []")]
    public void RelayCommand_ParameterValues_WithoutValues_GeneratesTheSameCodeAsWithoutTheOption(
        string relayCommandArguments)
    {
        const string inputCodeFormat =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [RelayCommand{0}]
                public void Save()
                {
                }
            }
            """;

        var withOption = GenerateCode(inputCodeFormat.Replace("{0}", $"({relayCommandArguments})", StringComparison.Ordinal));
        var withoutOption = GenerateCode(inputCodeFormat.Replace("{0}", string.Empty, StringComparison.Ordinal));

        Assert.Equal(withoutOption, withOption);
    }

    private static string GenerateCode(string inputCode)
    {
        var (generatorResult, _) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.Null(generatorResult.Exception);

        return Assert.Single(generatorResult.GeneratedSources).SourceText.ToString();
    }
}