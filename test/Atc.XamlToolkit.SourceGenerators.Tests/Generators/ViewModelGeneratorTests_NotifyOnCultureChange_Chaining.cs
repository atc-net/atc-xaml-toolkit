namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

[SuppressMessage("Design", "MA0048:File name must match type name", Justification = "OK.")]
public sealed partial class ViewModelGeneratorTests
{
    private const string CultureBaseClassesInAnotherAssembly =
        """
        using Atc.XamlToolkit.Mvvm;

        namespace Lib;

        [INotifyPropertyChanged]
        public partial class ItemBase
        {
            [ObservableProperty]
            [NotifyOnCultureChange]
            private string caption = string.Empty;
        }

        public partial class PageBase : ViewModelBase
        {
            [ObservableProperty]
            [NotifyOnCultureChange]
            private string heading = string.Empty;
        }
        """;

    private const string CultureClassesDerivedFromAnotherAssembly =
        """
        using Atc.XamlToolkit.Mvvm;
        using Lib;

        namespace TestNamespace;

        public partial class Item : ItemBase
        {
            [NotifyOnCultureChange]
            public string Title => "x";
        }

        public partial class Page : PageBase
        {
            [NotifyOnCultureChange]
            public string Text => "y";
        }
        """;

    [Fact]
    public void NotifyOnCultureChange_OnDerivedClassOfAFollowingBaseInAnotherAssembly_ReportsNothing()
    {
        var reference = CreateGeneratedAssemblyReference<ViewModelGenerator>(CultureBaseClassesInAnotherAssembly);

        var generatorResult = RunGeneratorWithReferencedAssembly<ViewModelGenerator>(reference, CultureClassesDerivedFromAnotherAssembly);

        generatorResult.Diagnostics.Select(x => x.Id).Should().NotContain("AtcXamlToolkit0023");
    }

    [Fact]
    public void NotifyOnCultureChange_OnDerivedClassOfAFollowingBaseInAnotherAssembly_OverridesAndCallsTheBaseFirst()
    {
        var reference = CreateGeneratedAssemblyReference<ViewModelGenerator>(CultureBaseClassesInAnotherAssembly);

        var generatorResult = RunGeneratorWithReferencedAssembly<ViewModelGenerator>(reference, CultureClassesDerivedFromAnotherAssembly);
        var problems = CompileWithReferencedAssembly<ViewModelGenerator>(reference, CultureClassesDerivedFromAnotherAssembly);

        problems.Should().BeEmpty();

        foreach (var hintName in new[] { "TestNamespace.Item.g.cs", "TestNamespace.Page.g.cs" })
        {
            var generatedCode = generatorResult.GeneratorResult.GeneratedSources
                .Should()
                .ContainSingle(x => x.HintName == hintName)
                .Subject
                .SourceText
                .ToString();

            generatedCode.Should().Contain("protected override void RaiseCultureDependentPropertiesCore()");
            generatedCode.Should().Contain("base.RaiseCultureDependentPropertiesCore();");
        }
    }

    [Fact]
    public void NotifyOnCultureChange_OnObservablePropertyFieldsTheGeneratorSkips_DoesNotRaiseThem()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class FieldsViewModel : ViewModelBase
            {
                [ObservableProperty]
                [NotifyOnCultureChange]
                protected string title = string.Empty;

                [ObservableProperty]
                [NotifyOnCultureChange]
                private string Heading = string.Empty;

                [ObservableProperty]
                [NotifyOnCultureChange]
                private string name = string.Empty;
            }
            """;

        var generatorResult = RunGenerator<ViewModelGenerator>(inputCode);
        var generatedCode = string.Concat(generatorResult.GeneratorResult.GeneratedSources.Select(x => x.SourceText.ToString()));

        generatedCode.Should().Contain("RaisePropertyChanged(nameof(Name));");
        generatedCode.Should().NotContain("nameof(Title)");
        generatedCode.Should().NotContain("nameof(Heading)");
        AssertCompilesWithAllGenerators(inputCode);
    }

    [Fact]
    public void NotifyOnCultureChange_OnDerivedClassOfAnObservableDtoViewModel_Compiles()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public class PersonDto
            {
                public string Name { get; set; } = string.Empty;
            }

            [ObservableDtoViewModel(typeof(PersonDto))]
            [NotifyOnCultureChange]
            public partial class PersonViewModel : ViewModelBase
            {
            }

            public partial class EmployeeViewModel : PersonViewModel
            {
                public EmployeeViewModel(PersonDto dto)
                    : base(dto)
                {
                }

                [NotifyOnCultureChange]
                public string Title => "t";
            }
            """;

        AssertCompilesWithAllGenerators(inputCode);
    }
}