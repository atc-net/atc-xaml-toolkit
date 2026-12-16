namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// DTO members and options the [ObservableDtoViewModel] wrapper did not handle: the wrapper
/// compiles, and a member it cannot wrap is skipped, reported where the user can act on it.
/// </summary>
public sealed class ViewModelGeneratorTests_ObservableDtoToViewModel_EdgeCases : GeneratorTestBase
{
    private const string IgnoredOptionDiagnosticId = "AtcXamlToolkit0013";
    private const string DtoMemberNotWrappedDiagnosticId = "AtcXamlToolkit0018";

    private const string DefaultViewModel = "[ObservableDtoViewModel(typeof(Dto))] public partial class DtoViewModel : ViewModelBase { }";

    private static string[] Sources(
        string dto,
        string viewModel)
        =>
        [
            "namespace Contoso.App;\r\n\r\n" + dto,
            "namespace Contoso.App;\r\n\r\n" + viewModel,
        ];

    private static string GeneratedDtoViewModel(
        string dto,
        string viewModel)
        => GetSourcesGeneratedForAvaloniaConsumer(Sources(dto, viewModel))
            .Single(x => x.Contains("public partial class DtoViewModel", StringComparison.Ordinal));

    /// <summary>
    /// The location is made from plain values, so it has no syntax tree: the text is read from
    /// the view model's source, the second one.
    /// </summary>
    private static string LocatedText(
        Diagnostic diagnostic,
        string viewModelSource)
        => viewModelSource.Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length);

    [Theory]
    [InlineData("public class Dto { public string Name { get; set; } = string.Empty; public int this[int i] { get => i; set { } } }", DefaultViewModel)]
    [InlineData("public class Dto { public string Name { get; set; } = string.Empty; public string Secret { set { } } }", DefaultViewModel)]
    [InlineData("public class Dto { public string Name { get; set; } = string.Empty; public string Secret { private get; set; } = string.Empty; }", DefaultViewModel)]
    [InlineData("public struct Dto { public string Name { get; set; } }", DefaultViewModel)]
    [InlineData("public struct Dto { public string Name { get; set; } public void Rename(string name) => Name = name; public override string ToString() => Name; }", DefaultViewModel)]
    [InlineData("public record struct Dto(string Name);", DefaultViewModel)]
    [InlineData("public class Dto { public string Name { get; set; } = string.Empty; public void @event(int @class) { } }", DefaultViewModel)]
    [InlineData("public class Dto { public string @class { get; set; } = string.Empty; }", DefaultViewModel)]
    [InlineData("public class Dto { public int[,] Grid { get; set; } = new int[1, 1]; }", DefaultViewModel)]
    [InlineData("public class Dto { public string Name { get; set; } = string.Empty; public string InnerModel { get; set; } = string.Empty; }", DefaultViewModel)]
    [InlineData("public class Dto { public string Name { get; set; } = string.Empty; public string dto { get; set; } = string.Empty; }", DefaultViewModel)]
    [InlineData("public class Dto { public string Name { get; set; } = string.Empty; public bool IsDirty { get; set; } }", DefaultViewModel)]
    [InlineData("public class Dto { public string Name { get; set; } = string.Empty; public bool IsBusy() => false; public void Broadcast() { } }", DefaultViewModel)]
    [InlineData("public class Dto { public string Name { get; set; } = string.Empty; public string DtoViewModel { get; set; } = string.Empty; }", DefaultViewModel)]
    [InlineData("public class Dto { public string Name { get; set; } = string.Empty; [global::System.Obsolete(\"Gone.\", true)] public void Old() { } }", DefaultViewModel)]
    [InlineData("public class Dto { public string Name { get; set; } = string.Empty; [global::System.Obsolete(\"Gone.\", true)] public string Old { get; set; } = string.Empty; }", DefaultViewModel)]
    [InlineData("public class Dto { public string Name { get; set; } = string.Empty; [global::System.Obsolete(\"Going.\")] public void Old() { } }", DefaultViewModel)]
    [InlineData("public class Dto { public string Name { get; set; } = string.Empty; [global::System.Obsolete(\"Going.\")] public string Old { get; set; } = string.Empty; }", DefaultViewModel)]
    [InlineData("public class Dto { public string Name { get; set; } = string.Empty; public override string ToString() => Name; }", DefaultViewModel)]
    [InlineData("public class Dto { public string Name { get; set; } = string.Empty; public string Id { get; set; } = string.Empty; }", "[ObservableDtoViewModel(typeof(Dto))] public partial class DtoViewModel : ViewModelBase { public string Id => InnerModel.Id; }")]
    [InlineData("public class Dto { public string Name { get; set; } = string.Empty; public string Note { get; set; } = string.Empty; }", "[ObservableDtoViewModel(typeof(Dto))] public partial class DtoViewModel : ViewModelBase { [ObservableProperty] private string note = string.Empty; }")]
    [InlineData("public class Dto { public string Name { get; set; } = string.Empty; public void Save() { } }", "[ObservableDtoViewModel(typeof(Dto))] public partial class DtoViewModel : ViewModelBase { [RelayCommand] private void Save() { } }")]
    [InlineData("public class Dto { public string Name { get; set; } = string.Empty; }", "[ObservableDtoViewModel(typeof(Dto), EnableValidationOnPropertyChanged = true)] public partial class DtoViewModel : ObservableObject { }")]
    [InlineData("public class Dto { public string Name { get; set; } = string.Empty; }", "[ObservableDtoViewModel(typeof(Dto), EnableValidationOnInit = true)] public partial class DtoViewModel : ObservableObject { }")]
    public void DtoWithAMemberOrOptionTheWrapperDidNotHandle_Compiles(
        string dto,
        string viewModel)
        => AssertCompilesWithAllGenerators(Sources(dto, viewModel));

    /// <summary>
    /// The view model already has a member of that name that is not its own: the DTO member
    /// is not wrapped, and the warning says why. IgnorePropertyNames or IgnoreMethodNames
    /// silences it.
    /// </summary>
    /// <param name="dtoMember">The member of the DTO that the view model cannot wrap.</param>
    /// <param name="memberName">The name of that member, as the warning quotes it.</param>
    /// <param name="wrapper">The declaration of the wrapper, which the generated view model does not have.</param>
    [Theory]
    [InlineData("public string InnerModel { get; set; } = string.Empty;", "InnerModel", "public string InnerModel")]
    [InlineData("public string dto { get; set; } = string.Empty;", "dto", "public string dto")]
    [InlineData("public string DtoViewModel { get; set; } = string.Empty;", "DtoViewModel", "public string DtoViewModel")]
    [InlineData("public bool IsDirty { get; set; }", "IsDirty", "public bool IsDirty")]
    [InlineData("public bool IsBusy() => false;", "IsBusy", "public bool IsBusy()")]
    [InlineData("public string Secret { set { } }", "Secret", "public string Secret")]
    [InlineData("public string Secret { private get; set; } = string.Empty;", "Secret", "public string Secret")]
    public void DtoMemberTheViewModelCannotWrap_IsReportedAndNotWrapped(
        string dtoMember,
        string memberName,
        string wrapper)
    {
        var dto = $"public class Dto {{ public string Name {{ get; set; }} = string.Empty; {dtoMember} }}";
        var sources = Sources(dto, DefaultViewModel);

        var diagnostic = GetGeneratorDiagnosticsForAvaloniaConsumer(sources)
            .Should()
            .ContainSingle(x => x.Id == DtoMemberNotWrappedDiagnosticId)
            .Subject;

        LocatedText(diagnostic, sources[1]).Should().Be("ObservableDtoViewModel(typeof(Dto))");
        diagnostic.GetMessage(global::System.Globalization.CultureInfo.InvariantCulture).Should().Contain($"'{memberName}'");

        GeneratedDtoViewModel(dto, DefaultViewModel).Should().NotContain(wrapper);
    }

    [Theory]
    [InlineData("public string InnerModel { get; set; } = string.Empty;", "IgnorePropertyNames = [\"InnerModel\"]")]
    [InlineData("public bool IsBusy() => false;", "IgnoreMethodNames = [\"IsBusy\"]")]
    public void DtoMemberTheViewModelCannotWrap_WhenIgnored_IsNotReported(
        string dtoMember,
        string ignoreArgument)
    {
        var dto = $"public class Dto {{ public string Name {{ get; set; }} = string.Empty; {dtoMember} }}";
        var viewModel = $"[ObservableDtoViewModel(typeof(Dto), {ignoreArgument})] public partial class DtoViewModel : ViewModelBase {{ }}";

        GetGeneratorDiagnosticIdsForAvaloniaConsumer(Sources(dto, viewModel))
            .Should()
            .NotContain(DtoMemberNotWrappedDiagnosticId);
    }

    /// <summary>
    /// The view model's own members win, without a warning: the user wrote them.
    /// </summary>
    /// <param name="dtoMember">The member of the DTO that the view model declares itself.</param>
    /// <param name="viewModelClass">The view model class without its <c>[ObservableDtoViewModel]</c> attribute, which declares a member of that name.</param>
    /// <param name="wrapperCall">The call of the DTO member that a wrapper would make, which the generated code does not have.</param>
    [Theory]
    [InlineData("public string Id { get; set; } = string.Empty;", "public partial class DtoViewModel : ViewModelBase { public string Id => InnerModel.Id; }", "dto.Id")]
    [InlineData("public string Note { get; set; } = string.Empty;", "public partial class DtoViewModel : ViewModelBase { [ObservableProperty] private string note = string.Empty; }", "dto.Note")]
    [InlineData("public void Save() { }", "public partial class DtoViewModel : ViewModelBase { [RelayCommand] private void Save() { } }", "dto.Save(")]
    public void DtoMemberTheViewModelDeclares_IsNotWrappedAndNotReported(
        string dtoMember,
        string viewModelClass,
        string wrapperCall)
    {
        var dto = $"public class Dto {{ public string Name {{ get; set; }} = string.Empty; {dtoMember} }}";
        var viewModel = "[ObservableDtoViewModel(typeof(Dto))] " + viewModelClass;

        GetGeneratorDiagnosticIdsForAvaloniaConsumer(Sources(dto, viewModel))
            .Should()
            .NotContain(DtoMemberNotWrappedDiagnosticId);

        GeneratedDtoViewModel(dto, viewModel).Should().NotContain(wrapperCall);
    }

    /// <summary>
    /// A DTO whose properties are all left out still gets its view model: the constructor and
    /// InnerModel, which the user's code calls.
    /// </summary>
    /// <param name="dto">The DTO, whose properties are all left out.</param>
    /// <param name="viewModel">The view model that wraps the DTO.</param>
    /// <param name="isReported">True when a property left out is reported as not wrapped; otherwise, false.</param>
    [Theory]
    [InlineData("public class Dto { public bool IsDirty { get; set; } }", DefaultViewModel, true)]
    [InlineData("public class Dto { public string Secret { set { } } }", DefaultViewModel, true)]
    [InlineData("public class Dto { public string Id { get; set; } = string.Empty; }", "[ObservableDtoViewModel(typeof(Dto))] public partial class DtoViewModel : ViewModelBase { public string Id => InnerModel.Id; }", false)]
    public void DtoWhosePropertiesAreAllLeftOut_StillGetsItsViewModel(
        string dto,
        string viewModel,
        bool isReported)
    {
        var sources = Sources(dto, viewModel);

        AssertCompilesWithAllGenerators([.. sources, "namespace Contoso.App; public static class Usage { public static DtoViewModel Create(Dto dto) => new DtoViewModel(dto); }"]);

        GetGeneratorDiagnosticIdsForAvaloniaConsumer(sources)
            .Contains(DtoMemberNotWrappedDiagnosticId, StringComparer.Ordinal)
            .Should()
            .Be(isReported);

        GeneratedDtoViewModel(dto, viewModel).Should().Contain("public global::Contoso.App.Dto InnerModel => dto;");
    }

    /// <summary>
    /// An indexer has no name to bind to or to list in IgnorePropertyNames: it is left out.
    /// </summary>
    [Fact]
    public void Indexer_IsNotWrappedAndNotReported()
    {
        const string dto = "public class Dto { public string Name { get; set; } = string.Empty; public int this[int i] { get => i; set { } } }";

        GetGeneratorDiagnosticIdsForAvaloniaConsumer(Sources(dto, DefaultViewModel))
            .Should()
            .NotContain(DtoMemberNotWrappedDiagnosticId);

        GeneratedDtoViewModel(dto, DefaultViewModel).Should().NotContain("this[");
    }

    /// <summary>
    /// A method overload of an inherited method is no clash: it compiled before, and still does.
    /// </summary>
    [Fact]
    public void DtoMethodThatOverloadsAnInheritedMethod_IsWrapped()
    {
        const string dto = "public class Dto { public string Name { get; set; } = string.Empty; public void Broadcast() { } }";

        GetGeneratorDiagnosticIdsForAvaloniaConsumer(Sources(dto, DefaultViewModel))
            .Should()
            .NotContain(DtoMemberNotWrappedDiagnosticId);

        GeneratedDtoViewModel(dto, DefaultViewModel).Should().Contain("public void Broadcast()");
    }

    /// <summary>
    /// A struct is held in a field that is not readonly, so the setters change the view
    /// model's copy instead of a defensive copy, and ToString needs no null check.
    /// </summary>
    [Fact]
    public void StructDto_IsHeldInAFieldThatIsNotReadOnly()
    {
        const string dto = "public struct Dto { public string Name { get; set; } public override string ToString() => Name; }";

        var generated = GeneratedDtoViewModel(dto, DefaultViewModel);

        generated.Should().Contain("private global::Contoso.App.Dto dto;");
        generated.Should().Contain("=> dto.ToString()");
    }

    [Fact]
    public void DtoMethodWithKeywordNames_IsWrappedWithEscapedNames()
    {
        const string dto = "public class Dto { public string Name { get; set; } = string.Empty; public void @event(int @class) { } }";

        var generated = GeneratedDtoViewModel(dto, DefaultViewModel);

        generated.Should().Contain("public void @event(int @class)");
        generated.Should().Contain("dto.@event(@class);");
    }

    /// <summary>
    /// An obsolete method stays obsolete in the wrapper, and an obsolete property is not
    /// read by the generated ToString.
    /// </summary>
    /// <param name="obsoleteAttribute">The <see cref="ObsoleteAttribute"/> on the DTO's method and property.</param>
    /// <param name="expectedAttribute">The attribute the wrapper method has in the generated code.</param>
    [Theory]
    [InlineData("[global::System.Obsolete(\"Going.\")]", "[global::System.Obsolete(\"Going.\")]")]
    [InlineData("[global::System.Obsolete(\"Gone.\", true)]", "[global::System.Obsolete(\"Gone.\", true)]")]
    [InlineData("[global::System.Obsolete]", "[global::System.Obsolete]")]
    public void ObsoleteDtoMembers_StayObsoleteAndAreLeftOutOfToString(
        string obsoleteAttribute,
        string expectedAttribute)
    {
        var dto = $"public class Dto {{ public string Name {{ get; set; }} = string.Empty; {obsoleteAttribute} public void Old() {{ }} {obsoleteAttribute} public string Former {{ get; set; }} = string.Empty; }}";

        var generated = GeneratedDtoViewModel(dto, DefaultViewModel);

        generated.Should().Contain($"{expectedAttribute}{Environment.NewLine}    public void Old()");
        generated.Should().NotContain("{Former}");
    }

    /// <summary>
    /// InitializeValidation is a method of ObservableValidator, which ViewModelBase derives from.
    /// </summary>
    /// <param name="option">The validation option set on the <c>[ObservableDtoViewModel]</c> attribute of a class derived from <c>ObservableObject</c>.</param>
    [Theory]
    [InlineData("EnableValidationOnPropertyChanged = true")]
    [InlineData("EnableValidationOnInit = true")]
    public void ValidationOption_InAClassWithoutValidation_IsReportedAndIgnored(
        string option)
    {
        const string dto = "public class Dto { public string Name { get; set; } = string.Empty; }";
        var viewModel = $"[ObservableDtoViewModel(typeof(Dto), {option})] public partial class DtoViewModel : ObservableObject {{ }}";

        var sources = Sources(dto, viewModel);

        var diagnostic = GetGeneratorDiagnosticsForAvaloniaConsumer(sources)
            .Should()
            .ContainSingle(x => x.Id == IgnoredOptionDiagnosticId)
            .Subject;

        LocatedText(diagnostic, sources[1]).Should().Be(option);

        GeneratedDtoViewModel(dto, viewModel).Should().NotContain("InitializeValidation");
    }
}