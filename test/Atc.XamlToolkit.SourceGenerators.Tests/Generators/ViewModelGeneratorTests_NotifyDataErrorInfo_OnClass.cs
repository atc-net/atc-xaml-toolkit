namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// [NotifyDataErrorInfo] on a class validates, on change, every [ObservableProperty] member of the class and of the
/// classes derived from it that has a validation attribute, and leaves the others alone.
/// </summary>
public sealed class ViewModelGeneratorTests_NotifyDataErrorInfo_OnClass : GeneratorTestBase
{
    private const string NotifyDataErrorInfoRequiresObservableValidatorId = "AtcXamlToolkit0009";

    [Fact]
    public void OnClass_ValidatesTheMembersWithAValidationAttribute_AndNoOther()
    {
        const string inputCode =
            """
            using System.ComponentModel.DataAnnotations;

            namespace TestNamespace;

            public sealed class EvenAttribute : ValidationAttribute
            {
                public override bool IsValid(object? value)
                    => value is int number && number % 2 == 0;
            }

            [NotifyDataErrorInfo]
            public partial class SignUpViewModel : ViewModelBase
            {
                [ObservableProperty]
                [Required]
                [EmailAddress]
                private string email = string.Empty;

                [ObservableProperty]
                [Even]
                private int seats;

                [ObservableProperty]
                [Display(Name = "Notes")]
                private string notes = string.Empty;

                [ObservableProperty]
                private bool subscribe;

                public SignUpViewModel()
                {
                    Password = string.Empty;
                    Nickname = string.Empty;
                }

                [ObservableProperty]
                [MinLength(8)]
                public partial string Password { get; set; }

                [ObservableProperty]
                public partial string Nickname { get; set; }
            }
            """;

        GetEveryWarningWithAllGenerators(withPlatformPackage: true, inputCode).Should().BeEmpty();

        var generated = string.Join(Environment.NewLine, GetSourcesGeneratedForAvaloniaConsumer(inputCode));

        generated.Should().Contain("ValidateProperty(value, nameof(Email));");
        generated.Should().Contain("ValidateProperty(value, nameof(Seats));", "a validation attribute of the user's counts");
        generated.Should().Contain("ValidateProperty(value, nameof(Password));", "a partial property validates as a field does");
        CountValidatePropertyCalls(generated).Should().Be(3, "Notes, Subscribe and Nickname have no validation attribute");
    }

    [Fact]
    public void OnClassAndOnTheMember_ValidatesOnce_AndTheMemberWithoutAValidationAttributeAsBefore()
    {
        const string inputCode =
            """
            using System.ComponentModel.DataAnnotations;

            namespace TestNamespace;

            [NotifyDataErrorInfo]
            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                [NotifyDataErrorInfo]
                [Required]
                private string name = string.Empty;

                [ObservableProperty]
                [NotifyDataErrorInfo]
                private string note = string.Empty;
            }
            """;

        GetEveryWarningWithAllGenerators(withPlatformPackage: true, inputCode).Should().BeEmpty();

        var generated = string.Join(Environment.NewLine, GetSourcesGeneratedForAvaloniaConsumer(inputCode));

        generated.Should().Contain("ValidateProperty(value, nameof(Name));");
        generated.Should().Contain("ValidateProperty(value, nameof(Note));", "the attribute on the member validates it, as before");
        CountValidatePropertyCalls(generated).Should().Be(2);
    }

    [Fact]
    public void OnABaseClass_ValidatesTheMembersOfADerivedClass()
    {
        const string inputCode =
            """
            using System.ComponentModel.DataAnnotations;

            namespace TestNamespace;

            [NotifyDataErrorInfo]
            public abstract class FormViewModelBase : ViewModelBase
            {
            }

            public abstract class OrderViewModelBase : FormViewModelBase
            {
            }

            public partial class OrderViewModel : OrderViewModelBase
            {
                [ObservableProperty]
                [Range(1, 10)]
                private int quantity = 1;

                [ObservableProperty]
                private string comment = string.Empty;
            }
            """;

        GetEveryWarningWithAllGenerators(withPlatformPackage: true, inputCode).Should().BeEmpty();

        var generated = string.Join(Environment.NewLine, GetSourcesGeneratedForAvaloniaConsumer(inputCode));

        generated.Should().Contain("ValidateProperty(value, nameof(Quantity));");
        CountValidatePropertyCalls(generated).Should().Be(1);
    }

    [Fact]
    public void OnAClassThatIsNotPartial_AndHasNoMemberToGenerate_IsNotReportedAsMissingPartial()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            [NotifyDataErrorInfo]
            public abstract class FormViewModelBase : ViewModelBase
            {
                public string Title => "Form";
            }
            """;

        GetGeneratorDiagnosticIdsForAvaloniaConsumer(inputCode).Should().BeEmpty();
    }

    [Fact]
    public void OnABaseClassInAnotherAssembly_ValidatesTheMembersOfADerivedClass()
    {
        const string baseCode =
            """
            using Atc.XamlToolkit.Mvvm;

            namespace Lib;

            [NotifyDataErrorInfo]
            public abstract class FormViewModelBase : ViewModelBase
            {
            }
            """;

        const string inputCode =
            """
            using System.ComponentModel.DataAnnotations;
            using Atc.XamlToolkit.Mvvm;

            namespace TestNamespace;

            public partial class OrderViewModel : Lib.FormViewModelBase
            {
                [ObservableProperty]
                [Range(1, 10)]
                private int quantity = 1;

                [ObservableProperty]
                private string comment = string.Empty;
            }
            """;

        var reference = CreateAssemblyReference(baseCode);

        CompileWithReferencedAssembly<ViewModelGenerator>(reference, inputCode).Should().BeEmpty();

        var generated = Assert.Single(RunGeneratorWithReferencedAssembly<ViewModelGenerator>(reference, inputCode).GeneratorResult.GeneratedSources).SourceText.ToString();

        generated.Should().Contain("ValidateProperty(value, nameof(Quantity));");
        CountValidatePropertyCalls(generated).Should().Be(1);
    }

    [Fact]
    public void OnAClassThatCannotValidate_IsReportedOnceAtTheAttribute_AndNoSetterValidates()
    {
        const string inputCode =
            """
            using System.ComponentModel.DataAnnotations;

            namespace TestNamespace;

            [NotifyDataErrorInfo]
            public partial class TestViewModel : ObservableObject
            {
                [ObservableProperty]
                [Required]
                private string name = string.Empty;
            }

            public partial class TestViewModel
            {
                [ObservableProperty]
                [Range(1, 10)]
                private int count = 1;
            }
            """;

        var (generatorResult, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        var diagnostic = Assert.Single(diagnostics, x => x.Id == NotifyDataErrorInfoRequiresObservableValidatorId);
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken).ToString(diagnostic.Location.SourceSpan).Should().Be("NotifyDataErrorInfo");
        diagnostic
            .GetMessage(System.Globalization.CultureInfo.InvariantCulture)
            .Should()
            .StartWith("'TestViewModel' is decorated with [NotifyDataErrorInfo] but the class 'TestViewModel' does not inherit from ObservableValidator");

        generatorResult.GeneratedSources.Should().NotContain(x => x.SourceText.ToString().Contains("ValidateProperty", StringComparison.Ordinal));

        // The diagnostic is the only problem: no setter calls the ValidateProperty the class lacks (CS0103).
        GetEveryWarningWithAllGenerators(withPlatformPackage: true, inputCode)
            .Where(x => x.StartsWith("Error ", StringComparison.Ordinal) || x.StartsWith("Warning ", StringComparison.Ordinal))
            .Should()
            .ContainSingle()
            .Which.Should().StartWith($"Error {NotifyDataErrorInfoRequiresObservableValidatorId} ");
    }

    [Fact]
    public void OnAClassDeclaredInParts_IsReportedOnce_WhereTheAttributeIs()
    {
        // The second part is looked at for the attribute on its member, and does not report the class's.
        const string inputCode =
            """
            namespace TestNamespace;

            [NotifyDataErrorInfo]
            public partial class TestViewModel : ObservableObject
            {
            }

            public partial class TestViewModel
            {
                [ObservableProperty]
                [NotifyDataErrorInfo]
                private int count;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        diagnostics
            .Where(x => x.Id == NotifyDataErrorInfoRequiresObservableValidatorId)
            .Select(x => x.Location.SourceTree!.GetText(TestContext.Current.CancellationToken).ToString(x.Location.SourceSpan))
            .Should()
            .BeEquivalentTo("NotifyDataErrorInfo", "count");
    }

    [Fact]
    public void OnAClassThatCanValidate_IsNotReported()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            [NotifyDataErrorInfo]
            public partial class TestViewModel : ObservableValidator
            {
                [ObservableProperty]
                private string name = string.Empty;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        diagnostics.Should().NotContain(x => x.Id == NotifyDataErrorInfoRequiresObservableValidatorId);
    }

    [Fact]
    public void OnADtoViewModel_ValidatesItsOwnMembers_AndNotTheWrappedProperties()
    {
        const string inputCode =
            """
            using System.ComponentModel.DataAnnotations;

            namespace TestNamespace;

            public class Person
            {
                [Required]
                public string? Name { get; set; }
            }

            [ObservableDtoViewModel(typeof(Person))]
            [NotifyDataErrorInfo]
            public partial class PersonViewModel : ViewModelBase
            {
                [ObservableProperty]
                [MaxLength(200)]
                private string note = string.Empty;
            }
            """;

        GetEveryWarningWithAllGenerators(withPlatformPackage: true, inputCode).Should().BeEmpty();

        var generated = string.Join(Environment.NewLine, GetSourcesGeneratedForAvaloniaConsumer(inputCode));

        generated.Should().Contain("ValidateProperty(value, nameof(Note));");
        CountValidatePropertyCalls(generated).Should().Be(1, "a wrapped property follows EnableValidationOnPropertyChanged");
    }

    private static int CountValidatePropertyCalls(string generated)
    {
        var count = 0;

        for (var index = generated.IndexOf("ValidateProperty(", StringComparison.Ordinal);
             index >= 0;
             index = generated.IndexOf("ValidateProperty(", index + 1, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }
}