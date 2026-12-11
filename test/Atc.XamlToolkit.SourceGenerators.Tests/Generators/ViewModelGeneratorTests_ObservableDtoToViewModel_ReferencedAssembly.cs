namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// A DTO declared in another assembly, as in a Contracts project: the generator sees it through
/// metadata only, without syntax, and must wrap it as it wraps the same DTO declared in the project.
/// </summary>
public sealed class ViewModelGeneratorTests_ObservableDtoToViewModel_ReferencedAssembly : GeneratorTestBase
{
    private const string ViewModelCode =
        """
        using Atc.XamlToolkit.Mvvm;
        using Contracts;

        namespace TestNamespace;

        [ObservableDtoViewModel(typeof(Person))]
        public partial class PersonViewModel : ViewModelBase
        {
        }
        """;

    [Theory]
    [InlineData("public record Person(string FirstName, int Age);")]
    [InlineData("public record Person(string FirstName, int Age) { public string Note { get; init; } = string.Empty; public string City { get; set; } = string.Empty; }")]
    [InlineData("public record class Person { public string FirstName { get; init; } = string.Empty; public int Age { get; set; } }")]
    [InlineData("public sealed record Person(string FirstName) { public Person() : this(string.Empty) { } }")]
    [InlineData("public record struct Person(string FirstName, int Age);")]
    [InlineData("public class Person { public string FirstName { get; set; } = string.Empty; public int Age { get; init; } }")]
    public void ObservableDtoViewModel_WithADtoFromAnotherAssembly_GeneratesWhatTheSameDtoInTheProjectGets(
        string dtoDeclaration)
    {
        var dtoCode = $"namespace Contracts;{Environment.NewLine}{Environment.NewLine}{dtoDeclaration}";

        var expectedCode = GeneratedCode(RunGenerator<ObservableDtoViewModelGenerator>(dtoCode, ViewModelCode));
        var generatedCode = GeneratedCode(RunGeneratorWithReferencedAssembly<ObservableDtoViewModelGenerator>(dtoCode, ViewModelCode));

        expectedCode.Should().Contain("public string FirstName");
        generatedCode.Should().Be(expectedCode);
    }

    [Fact]
    public void ObservableDtoViewModel_WithARecordFromAnotherAssembly_SetsItsParametersWithAWithExpression()
    {
        const string dtoCode =
            """
            namespace Contracts;

            public record Person(string FirstName, int Age);
            """;

        var generatedCode = GeneratedCode(RunGeneratorWithReferencedAssembly<ObservableDtoViewModelGenerator>(dtoCode, ViewModelCode));

        generatedCode.Should().Contain("private global::Contracts.Person dto;");
        generatedCode.Should().Contain("dto = dto with { FirstName = value };");
        generatedCode.Should().Contain("dto = dto with { Age = value };");
    }

    private static string GeneratedCode(
        (GeneratorRunResult GeneratorResult, ImmutableArray<Diagnostic> Diagnostics) generatorResult)
        => generatorResult.GeneratorResult.GeneratedSources
            .Should()
            .ContainSingle()
            .Subject
            .SourceText
            .ToString();
}