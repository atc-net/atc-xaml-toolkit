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

    /// <summary>
    /// The property of a base DTO is wrapped too, with its attributes.
    /// </summary>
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

    /// <summary>
    /// An attribute that cannot be put on a property stays on the field.
    /// </summary>
    /// <param name="attribute">The <see cref="NonSerializedAttribute"/> on the <c>[ObservableProperty]</c> field, with or without the <c>field:</c> target.</param>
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

    /// <summary>
    /// On a field, field: is the target an attribute has anyway, so it is copied like any other.
    /// </summary>
    [Fact]
    public void FieldTargetOnAnObservablePropertyField_IsCopiedLikeAnyOtherAttribute()
    {
        var viewModel = ViewModel("[ObservableProperty]\r\n    [field: System.ComponentModel.Browsable(false)]");

        AssertCompilesWithAllGenerators(Contracts, viewModel);

        GeneratedPersonViewModel(Contracts, viewModel)
            .Should()
            .Contain("[global::System.ComponentModel.BrowsableAttribute(false)]");
    }

    /// <summary>
    /// A callback is copied as text, so the namespaces of every attribute of the field stay
    /// imported, as before, also when an attribute is written with global:: names.
    /// </summary>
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

    /// <summary>
    /// A short name finds a type of the view model's scope before the usings: one nested in the
    /// view model or a base class, or one in its namespace or an enclosing one. A DTO's attribute
    /// is written in another scope, so it is then written with global:: names.
    /// </summary>
    /// <param name="type">A source file that gives the short name <c>Required</c> another type in the view model's scope.</param>
    [Theory]
    [InlineData("namespace Contoso.App; [System.AttributeUsage(System.AttributeTargets.Class)] public sealed class RequiredAttribute : System.Attribute { }")]
    [InlineData("namespace Contoso.App; public sealed class RequiredAttribute : System.Attribute { }")]
    [InlineData("namespace Contoso.App; public sealed class Required : System.Attribute { }")]
    [InlineData("namespace Contoso.App; public partial class PersonViewModel { private sealed class RequiredAttribute : System.Attribute { } }")]
    public void AttributeOfADtoProperty_WhoseNameTheViewModelGivesAnotherType_IsWrittenWithGlobalNames(
        string type)
    {
        var dto = Dto("[Required]");

        AssertCompilesWithAllGenerators(Contracts, dto, DtoViewModel, type);

        GeneratedPersonViewModel(Contracts, dto, DtoViewModel, type)
            .Should()
            .Contain("[global::System.ComponentModel.DataAnnotations.RequiredAttribute]");
    }

    [Fact]
    public void AttributeOfADtoProperty_WhoseNameABaseClassGivesANestedType_IsWrittenWithGlobalNames()
    {
        const string viewModel =
            """
            namespace Contoso.App;

            public class AppViewModelBase : ViewModelBase
            {
                protected sealed class RequiredAttribute : System.Attribute
                {
                }
            }

            [ObservableDtoViewModel(typeof(Contoso.Contracts.PersonDto))]
            public partial class PersonViewModel : AppViewModelBase
            {
            }
            """;

        var dto = Dto("[Required]");

        AssertCompilesWithAllGenerators(Contracts, dto, viewModel);

        GeneratedPersonViewModel(Contracts, dto, viewModel)
            .Should()
            .Contain("[global::System.ComponentModel.DataAnnotations.RequiredAttribute]");
    }

    /// <summary>
    /// A type nested in the class that contains the view model.
    /// </summary>
    [Fact]
    public void AttributeOfADtoProperty_WhoseNameTheContainingClassGivesANestedType_IsWrittenWithGlobalNames()
    {
        const string viewModel =
            """
            namespace Contoso.App;

            public partial class Screens
            {
                private sealed class RequiredAttribute : System.Attribute
                {
                }

                [ObservableDtoViewModel(typeof(Contoso.Contracts.PersonDto))]
                public partial class PersonViewModel : ViewModelBase
                {
                }
            }
            """;

        var dto = Dto("[Required]");

        AssertCompilesWithAllGenerators(Contracts, dto, viewModel);

        GeneratedPersonViewModel(Contracts, dto, viewModel)
            .Should()
            .Contain("[global::System.ComponentModel.DataAnnotations.RequiredAttribute]");
    }

    /// <summary>
    /// A namespace that encloses the view model's, but not the DTO's.
    /// </summary>
    [Fact]
    public void AttributeOfADtoProperty_WhoseNameAnEnclosingNamespaceGivesAnotherType_IsWrittenWithGlobalNames()
    {
        const string viewModel =
            """
            namespace Contoso.App.Views;

            [ObservableDtoViewModel(typeof(Contoso.Contracts.PersonDto))]
            public partial class PersonViewModel : ViewModelBase
            {
            }
            """;

        const string type = "namespace Contoso.App; public sealed class RequiredAttribute : System.Attribute { }";
        var dto = Dto("[Required]");

        AssertCompilesWithAllGenerators(Contracts, dto, viewModel, type);

        GeneratedPersonViewModel(Contracts, dto, viewModel, type)
            .Should()
            .Contain("[global::System.ComponentModel.DataAnnotations.RequiredAttribute]");
    }

    /// <summary>
    /// The type the view model's scope finds is the attribute itself.
    /// </summary>
    [Fact]
    public void AttributeOfADtoProperty_DeclaredInANamespaceThatEnclosesTheViewModel_IsCopiedAsWritten()
    {
        const string type = "namespace Contoso; public sealed class MarkAttribute : System.Attribute { }";
        var dto = Dto("[Mark]");

        AssertCompilesWithAllGenerators(Contracts, dto, DtoViewModel, type);

        GeneratedPersonViewModel(Contracts, dto, DtoViewModel, type)
            .Should()
            .Contain("[Mark]");
    }

    /// <summary>
    /// A type of that name elsewhere does not change how the attribute is written.
    /// </summary>
    [Fact]
    public void AttributeOfADtoProperty_WhoseNameOnlyAnotherNamespaceGivesAType_IsCopiedAsWritten()
    {
        const string type = "namespace Contoso.Other; public sealed class RequiredAttribute : System.Attribute { }";
        var dto = Dto("[Required]");

        AssertCompilesWithAllGenerators(Contracts, dto, DtoViewModel, type);

        GeneratedPersonViewModel(Contracts, dto, DtoViewModel, type)
            .Should()
            .Contain("[Required]");
    }
}