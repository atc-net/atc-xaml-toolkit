namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// The attributes of an [ObservableProperty] field and of a DTO property are copied to the
/// generated property. One whose arguments are all literals is copied as written; any other is
/// written from its values with global:: names, so that it does not depend on the usings, the
/// namespace or the aliases of the file it was written in. An attribute for the field stays there.
/// </summary>
public sealed class ViewModelGeneratorTests_CopiedAttributes : GeneratorTestBase
{
    private const string Contracts =
        """
        namespace Contoso.Contracts;

        public static class Limits
        {
            public const int NameLength = 20;
        }

        public static class Labels
        {
            public const string Name = "Full name";
        }

        public enum Kind
        {
            Person,
            Company,
        }
        """;

    private static string ViewModel(string field)
        => $$"""
             using System.ComponentModel.DataAnnotations;
             using Contoso.Contracts;
             using static Contoso.Contracts.Limits;
             using DA = System.ComponentModel.DataAnnotations;

             namespace Contoso.App;

             public partial class PersonViewModel : ViewModelBase
             {
                 {{field}}
                 private string name = string.Empty;
             }
             """;

    private static string Dto(string attribute)
        => $$"""
             using System.ComponentModel.DataAnnotations;
             using static Contoso.Contracts.Limits;
             using DA = System.ComponentModel.DataAnnotations;

             namespace Contoso.Contracts;

             public class PersonDto
             {
                 {{attribute}}
                 public string Name { get; set; } = string.Empty;

                 public int Age { get; set; }

                 public static ValidationResult? Check(string value) => ValidationResult.Success;
             }
             """;

    private const string DtoViewModel =
        """
        namespace Contoso.App;

        [ObservableDtoViewModel(typeof(Contoso.Contracts.PersonDto))]
        public partial class PersonViewModel : ViewModelBase
        {
        }
        """;

    private static string GeneratedPersonViewModel(params string[] sources)
        => GetSourcesGeneratedForAvaloniaConsumer(sources)
            .Single(x => x.Contains("public partial class PersonViewModel", StringComparison.Ordinal));

    public static TheoryData<string, string> Attributes()
        => new()
        {
            { "[MaxLength(Limits.NameLength)]", "[global::System.ComponentModel.DataAnnotations.MaxLengthAttribute(20)]" },
            { "[MaxLength(NameLength)]", "[global::System.ComponentModel.DataAnnotations.MaxLengthAttribute(20)]" },
            { "[Display(Name = Labels.Name)]", "[global::System.ComponentModel.DataAnnotations.DisplayAttribute(Name = \"Full name\")]" },
            { "[Display(Name = nameof(Labels.Name))]", "[global::System.ComponentModel.DataAnnotations.DisplayAttribute(Name = \"Name\")]" },
            { "[DA.Required]", "[global::System.ComponentModel.DataAnnotations.RequiredAttribute]" },
            { "[DA.StringLength(10, MinimumLength = 2)]", "[global::System.ComponentModel.DataAnnotations.StringLengthAttribute(10, MinimumLength = 2)]" },
            { "[EnumDataType(typeof(Kind))]", "[global::System.ComponentModel.DataAnnotations.EnumDataTypeAttribute(typeof(global::Contoso.Contracts.Kind))]" },
            { "[System.ComponentModel.DefaultValue(Kind.Company)]", "[global::System.ComponentModel.DefaultValueAttribute(global::Contoso.Contracts.Kind.Company)]" },
            { "[AllowedValues(\"a\", \"b\")]", "[AllowedValues(\"a\", \"b\")]" },
            { "[AllowedValues(Labels.Name, \"b\")]", "[global::System.ComponentModel.DataAnnotations.AllowedValuesAttribute(new object[] { \"Full name\", \"b\" })]" },
            { "[Range(-1, 100)]", "[Range(-1, 100)]" },
            { "[Required, MinLength(2)]", "[Required]" },
        };

    [Theory]
    [MemberData(nameof(Attributes))]
    public void AttributeOfAnObservablePropertyField_IsCopiedSoThatItCompiles(
        string attribute,
        string expected)
    {
        var viewModel = ViewModel($"[ObservableProperty]\r\n    {attribute}");

        AssertCompilesWithAllGenerators(Contracts, viewModel);

        GeneratedPersonViewModel(Contracts, viewModel).Should().Contain(expected);
    }

    [Theory]
    [MemberData(nameof(Attributes))]
    public void AttributeOfADtoProperty_IsCopiedSoThatItCompiles(
        string attribute,
        string expected)
    {
        var dto = Dto(attribute);

        AssertCompilesWithAllGenerators(Contracts, dto, DtoViewModel);

        GeneratedPersonViewModel(Contracts, dto, DtoViewModel).Should().Contain(expected);
    }

    // The property of a base DTO is wrapped too, with its attributes.
    [Fact]
    public void AttributeOfAnInheritedDtoProperty_IsCopiedSoThatItCompiles()
    {
        const string dto =
            """
            using System.ComponentModel.DataAnnotations;

            namespace Contoso.Contracts;

            public class EntityDto
            {
                [MaxLength(Limits.NameLength)]
                public string Code { get; set; } = string.Empty;
            }

            public class PersonDto : EntityDto
            {
                public string Name { get; set; } = string.Empty;
            }
            """;

        AssertCompilesWithAllGenerators(Contracts, dto, DtoViewModel);

        GeneratedPersonViewModel(Contracts, dto, DtoViewModel)
            .Should()
            .Contain("[global::System.ComponentModel.DataAnnotations.MaxLengthAttribute(20)]");
    }

    [Fact]
    public void CustomValidationNamingAMethodOfTheDto_IsCopiedSoThatItCompiles()
    {
        var dto = Dto("[CustomValidation(typeof(PersonDto), nameof(PersonDto.Check))]");

        AssertCompilesWithAllGenerators(Contracts, dto, DtoViewModel);

        GeneratedPersonViewModel(Contracts, dto, DtoViewModel)
            .Should()
            .Contain("[global::System.ComponentModel.DataAnnotations.CustomValidationAttribute(typeof(global::Contoso.Contracts.PersonDto), \"Check\")]");
    }

    // An attribute that cannot be put on a property stays on the field.
    [Theory]
    [InlineData("[field: System.NonSerialized]")]
    [InlineData("[System.NonSerialized]")]
    public void AttributeThatCannotBePutOnAProperty_IsNotCopiedToTheProperty(
        string attribute)
    {
        var viewModel = ViewModel($"[ObservableProperty]\r\n    {attribute}");

        AssertCompilesWithAllGenerators(Contracts, viewModel);

        GeneratedPersonViewModel(Contracts, viewModel).Should().NotContain("NonSerialized");
    }

    // On a field, field: is the target an attribute has anyway, so it is copied like any other.
    [Fact]
    public void FieldTargetOnAnObservablePropertyField_IsCopiedLikeAnyOtherAttribute()
    {
        var viewModel = ViewModel("[ObservableProperty]\r\n    [field: System.ComponentModel.Browsable(false)]");

        AssertCompilesWithAllGenerators(Contracts, viewModel);

        GeneratedPersonViewModel(Contracts, viewModel)
            .Should()
            .Contain("[global::System.ComponentModel.BrowsableAttribute(false)]");
    }

    // A callback is copied as text, so the namespaces of every attribute of the field stay
    // imported, as before, also when an attribute is written with global:: names.
    [Fact]
    public void CallbackThatNeedsTheNamespaceOfARebuiltAttribute_StillCompiles()
        => AssertCompilesWithAllGenerators(
            Contracts,
            ViewModel("[ObservableProperty(AfterChangedCallback = \"global::System.Console.WriteLine(Labels.Name);\")]\r\n    [EnumDataType(typeof(Kind))]"));

    [Fact]
    public void AttributeForTheBackingFieldOfADtoProperty_IsNotCopiedToTheWrapper()
    {
        var dto = Dto("[field: System.NonSerialized]");

        AssertCompilesWithAllGenerators(Contracts, dto, DtoViewModel);

        GeneratedPersonViewModel(Contracts, dto, DtoViewModel).Should().NotContain("NonSerialized");
    }
}