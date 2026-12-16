namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// The members a DTO inherits from its base classes in its own assembly are wrapped as its own;
/// a member of a more derived class wins. An inherited member the view model cannot wrap is
/// left out without a warning, because it was never wrapped before.
/// </summary>
public sealed class ViewModelGeneratorTests_ObservableDtoToViewModel_InheritedMembers : GeneratorTestBase
{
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
        string viewModel = DefaultViewModel)
        => GetSourcesGeneratedForAvaloniaConsumer(Sources(dto, viewModel))
            .Single(x => x.Contains("public partial class DtoViewModel", StringComparison.Ordinal));

    private static int CountOf(
        string text,
        string value)
        => text.Split(value).Length - 1;

    [Theory]
    [InlineData("public class DtoBase { public int Id { get; set; } public void Touch() { } } public class Dto : DtoBase { public string Name { get; set; } = string.Empty; }", DefaultViewModel)]
    [InlineData("public class DtoBase { public int Id { get; set; } } public class DtoMiddle : DtoBase { public string Code { get; set; } = string.Empty; } public class Dto : DtoMiddle { public string Name { get; set; } = string.Empty; }", DefaultViewModel)]
    [InlineData("public class DtoBase { public virtual string Name { get; set; } = string.Empty; public virtual void Save() { } } public class Dto : DtoBase { public override string Name { get; set; } = string.Empty; public override void Save() { } }", DefaultViewModel)]
    [InlineData("public class DtoBase { public virtual string Name { get; set; } = string.Empty; } public class Dto : DtoBase { public override string Name { set { } } public int Age { get; set; } }", DefaultViewModel)]
    [InlineData("public class DtoBase { public int Code { get; set; } public void Save(int count) { } } public class Dto : DtoBase { public new string Code { get; set; } = string.Empty; public new void Save(int count) { } }", DefaultViewModel)]
    [InlineData("public class DtoBase { public int Size { get; set; } } public class Dto : DtoBase { public string Name { get; set; } = string.Empty; public new int Size() => 1; }", DefaultViewModel)]
    [InlineData("public class DtoBase { public void Save(object value) { } } public class Dto : DtoBase { public string Name { get; set; } = string.Empty; public void Save(string value) { } }", DefaultViewModel)]
    [InlineData("public record PersonDto(string Name); public record Dto(string Name, int Number) : PersonDto(Name);", DefaultViewModel)]
    [InlineData("public class EntityBase<TKey> { public TKey Id { get; set; } = default!; } public class Dto : EntityBase<int> { public string Name { get; set; } = string.Empty; }", DefaultViewModel)]
    [InlineData("public class Dto : global::System.Collections.Generic.List<int> { public string Name { get; set; } = string.Empty; }", DefaultViewModel)]
    [InlineData("public class Dto : global::System.Exception { public string Name { get; set; } = string.Empty; }", DefaultViewModel)]
    [InlineData("public class DtoBase { public bool IsSelected { get; set; } public bool IsBusy() => false; public string Secret { set { } } } public class Dto : DtoBase { public string Name { get; set; } = string.Empty; }", DefaultViewModel)]
    [InlineData("public class DtoBase { public int Id { get; set; } } public class Dto : DtoBase { public string Name { get; set; } = string.Empty; }", "[ObservableDtoViewModel(typeof(Dto))] public partial class DtoViewModel : ViewModelBase { public int Id => InnerModel.Id; }")]
    public void DtoWithInheritedMembers_Compiles(
        string dto,
        string viewModel)
        => AssertCompilesWithAllGenerators(Sources(dto, viewModel));

    [Fact]
    public void InheritedPropertiesAndMethods_AreWrapped()
    {
        const string dto = "public class DtoBase { public int Id { get; set; } public void Touch() { } } public class DtoMiddle : DtoBase { public string Code { get; set; } = string.Empty; } public class Dto : DtoMiddle { public string Name { get; set; } = string.Empty; }";

        var generated = GeneratedDtoViewModel(dto);

        generated.Should().Contain("public string Name");
        generated.Should().Contain("public string Code");
        generated.Should().Contain("public int Id");
        generated.Should().Contain("=> dto.Touch();");
        generated.Should().Contain("{nameof(Name)}: {Name}, {nameof(Code)}: {Code}, {nameof(Id)}: {Id}");
    }

    [Theory]
    [InlineData("public class DtoBase { public virtual string Name { get; set; } = string.Empty; public virtual void Save() { } } public class Dto : DtoBase { public override string Name { get; set; } = string.Empty; public override void Save() { } }", "public string Name", "public void Save()")]
    [InlineData("public class DtoBase { public int Code { get; set; } public void Save(int count) { } } public class Dto : DtoBase { public new string Code { get; set; } = string.Empty; public new void Save(int count) { } }", "public string Code", "public void Save(int count)")]
    public void MemberOfAMoreDerivedClass_IsWrappedOnce(
        string dto,
        string property,
        string method)
    {
        var generated = GeneratedDtoViewModel(dto);

        CountOf(generated, property).Should().Be(1);
        CountOf(generated, method).Should().Be(1);
        generated.Should().NotContain("public int Code");
    }

    /// <summary>
    /// A method hides a base property of the same name; a method with other parameters overloads.
    /// </summary>
    [Fact]
    public void BaseMembersHiddenOrOverloaded_AreWrappedAsTheDtoShowsThem()
    {
        const string dto = "public class DtoBase { public int Size { get; set; } public void Save(object value) { } } public class Dto : DtoBase { public string Name { get; set; } = string.Empty; public new int Size() => 1; public void Save(string value) { } }";

        var generated = GeneratedDtoViewModel(dto);

        CountOf(generated, "public int Size").Should().Be(1);
        generated.Should().Contain("public int Size()");
        generated.Should().Contain("public void Save(object value)");
        generated.Should().Contain("public void Save(string value)");
    }

    /// <summary>
    /// An override that only declares a set accessor still has the base class's get accessor.
    /// </summary>
    [Fact]
    public void OverrideWithOnlyASetAccessor_IsWrappedAndNotReported()
    {
        const string dto = "public class DtoBase { public virtual string Name { get; set; } = string.Empty; } public class Dto : DtoBase { public override string Name { set { } } public int Age { get; set; } }";

        GetGeneratorDiagnosticIdsForAvaloniaConsumer(Sources(dto, DefaultViewModel))
            .Should()
            .NotContain(DtoMemberNotWrappedDiagnosticId);

        GeneratedDtoViewModel(dto).Should().Contain("get => dto.Name;");
    }

    [Fact]
    public void RecordParameterOfABaseRecord_IsSetWithAWithExpression()
    {
        const string dto = "public record PersonDto(string Name); public record Dto(string Name, int Number) : PersonDto(Name);";

        var generated = GeneratedDtoViewModel(dto);

        generated.Should().Contain("dto = dto with { Name = value };");
        generated.Should().Contain("dto = dto with { Number = value };");
    }

    [Fact]
    public void PropertyOfAGenericBaseClass_IsWrappedWithItsTypeArgument()
        => GeneratedDtoViewModel("public class EntityBase<TKey> { public TKey Id { get; set; } = default!; } public class Dto : EntityBase<int> { public string Name { get; set; } = string.Empty; }")
            .Should()
            .Contain("public int Id");

    /// <summary>
    /// A base class from another assembly is not the DTO's own data.
    /// </summary>
    /// <param name="dto">The DTO, which derives from a class of another assembly.</param>
    /// <param name="memberName">The name of a member of that base class, which is not wrapped.</param>
    [Theory]
    [InlineData("public class Dto : global::System.Collections.Generic.List<int> { public string Name { get; set; } = string.Empty; }", "Count")]
    [InlineData("public class Dto : global::System.Collections.Generic.List<int> { public string Name { get; set; } = string.Empty; }", "Capacity")]
    [InlineData("public class Dto : global::System.Exception { public string Name { get; set; } = string.Empty; }", "HResult")]
    [InlineData("public class Dto : global::System.Exception { public string Name { get; set; } = string.Empty; }", "Message")]
    public void MemberOfABaseClassInAnotherAssembly_IsNotWrapped(
        string dto,
        string memberName)
        => GeneratedDtoViewModel(dto)
            .Should()
            .NotContain($"dto.{memberName}");

    /// <summary>
    /// These members were never wrapped, so leaving them out is not reported.
    /// </summary>
    /// <param name="dto">The DTO, whose base class has a member the view model cannot wrap.</param>
    /// <param name="viewModel">The view model that wraps the DTO.</param>
    /// <param name="wrapperCall">The call of the inherited member that a wrapper would make, which the generated code does not have.</param>
    [Theory]
    [InlineData("public class DtoBase { public bool IsSelected { get; set; } } public class Dto : DtoBase { public string Name { get; set; } = string.Empty; }", DefaultViewModel, "dto.IsSelected")]
    [InlineData("public class DtoBase { public bool IsBusy() => false; } public class Dto : DtoBase { public string Name { get; set; } = string.Empty; }", DefaultViewModel, "dto.IsBusy(")]
    [InlineData("public class DtoBase { public string Secret { set { } } } public class Dto : DtoBase { public string Name { get; set; } = string.Empty; }", DefaultViewModel, "dto.Secret")]
    [InlineData("public class DtoBase { public string InnerModel { get; set; } = string.Empty; } public class Dto : DtoBase { public string Name { get; set; } = string.Empty; }", DefaultViewModel, "dto.InnerModel")]
    [InlineData("public class DtoBase { public int Id { get; set; } } public class Dto : DtoBase { public string Name { get; set; } = string.Empty; }", "[ObservableDtoViewModel(typeof(Dto))] public partial class DtoViewModel : ViewModelBase { public int Id => InnerModel.Id; }", "dto.Id")]
    public void InheritedMemberTheViewModelCannotWrap_IsLeftOutWithoutAWarning(
        string dto,
        string viewModel,
        string wrapperCall)
    {
        GetGeneratorDiagnosticIdsForAvaloniaConsumer(Sources(dto, viewModel))
            .Should()
            .NotContain(DtoMemberNotWrappedDiagnosticId);

        GeneratedDtoViewModel(dto, viewModel).Should().NotContain(wrapperCall);
    }

    [Fact]
    public void InheritedMember_IsLeftOutByIgnorePropertyNames()
    {
        const string dto = "public class DtoBase { public int Id { get; set; } } public class Dto : DtoBase { public string Name { get; set; } = string.Empty; }";

        GeneratedDtoViewModel(dto, "[ObservableDtoViewModel(typeof(Dto), IgnorePropertyNames = [\"Id\"])] public partial class DtoViewModel : ViewModelBase { }")
            .Should()
            .NotContain("dto.Id");
    }

    /// <summary>
    /// As before, a DTO that declares no property of its own gets no view model: one written by
    /// hand around such a DTO would otherwise get a second constructor and InnerModel.
    /// </summary>
    [Fact]
    public void DtoWithOnlyInheritedProperties_GetsNoViewModel()
        => GetSourcesGeneratedForAvaloniaConsumer(Sources("public class DtoBase { public int Id { get; set; } } public class Dto : DtoBase { }", DefaultViewModel))
            .Should()
            .NotContain(x => x.Contains("InnerModel", StringComparison.Ordinal));
}