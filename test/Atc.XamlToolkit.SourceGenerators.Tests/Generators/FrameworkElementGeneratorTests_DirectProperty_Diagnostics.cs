namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// What the generators report for <c>[DirectProperty]</c>: a class that is not an <c>AvaloniaObject</c>
/// (AtcXamlToolkit0039), a field the setter cannot write or another property attribute beside it (AtcXamlToolkit0013),
/// a partial property it cannot implement (AtcXamlToolkit0030) or before C# 14 (AtcXamlToolkit0031), a direct property
/// in a property template (AtcXamlToolkit0020), names that clash (AtcXamlToolkit0019) and an unset value constant the
/// type does not have (AtcXamlToolkit0028).
/// </summary>
public sealed class FrameworkElementGeneratorTests_DirectProperty_Diagnostics : GeneratorTestBase
{
    [Theory]
    [InlineData("[DirectProperty] private int count;", "count")]
    [InlineData("[DirectProperty] public partial int Count { get; set; }", "Count")]
    public void InAClassThatIsNotAnAvaloniaObject_IsReported_AndGeneratesNothing(
        string member,
        string memberName)
    {
        var inputCode = CreateInput(
            $$"""
              public partial class Settings
              {
                  {{member}}
              }
              """);

        var diagnostic = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode).Should().ContainSingle().Which;

        diagnostic.Id.Should().Be("AtcXamlToolkit0039");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().StartWith(
            $"'{memberName}' is decorated with [DirectProperty], but 'Settings' does not derive from AvaloniaObject");
        GetLocationText(diagnostic).Should().Be(memberName);
        GetSourcesGeneratedForAvaloniaConsumer(inputCode).Should().NotContain(x => x.Contains("CountProperty", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("private readonly int count;", "Remove 'readonly'.")]
    [InlineData("private static int count;", "Remove 'static'; for a value set on other objects, use [AttachedProperty].")]
    [InlineData("private volatile int count;", "Remove 'volatile'.")]
    [InlineData("private const int count = 1;", "Declare it as an instance field, without 'const'.")]
    public void OnAFieldTheSetterCannotWrite_IsReported_AndTheFieldIsLeftOut(
        string field,
        string expectedAdvice)
    {
        var inputCode = CreateInput(
            $$"""
              public partial class Picker : Control
              {
                  [DirectProperty]
                  {{field}}
              }
              """);

        var diagnostic = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode).Should().ContainSingle().Which;

        diagnostic.Id.Should().Be("AtcXamlToolkit0013");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().StartWith("'[DirectProperty]' on 'count' in 'Picker' has no effect: ").And.EndWith(expectedAdvice);
        GetSourcesGeneratedForAvaloniaConsumer(inputCode).Should().NotContain(x => x.Contains("CountProperty", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("public int count;", "AtcXamlToolkit0003")]
    [InlineData("internal int count;", "AtcXamlToolkit0003")]
    [InlineData("private int Count;", "AtcXamlToolkit0004")]
    public void OnAFieldThatIsNotPrivateOrCamelCase_IsReported_AndTheFieldIsLeftOut(
        string field,
        string expectedId)
    {
        var inputCode = CreateInput(
            $$"""
              public partial class Picker : Control
              {
                  [DirectProperty]
                  {{field}}
              }
              """);

        GetGeneratorDiagnosticIdsForAvaloniaConsumer(inputCode).Should().Equal(expectedId);
        GetSourcesGeneratedForAvaloniaConsumer(inputCode).Should().NotContain(x => x.Contains("RegisterDirect", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("public int Count { get; set; }", "it is not partial")]
    [InlineData("public static partial int Count { get; set; }", "it is static, and a direct property belongs to an instance")]
    [InlineData("public partial int Count { get; }", "it has no set accessor, which the implementation sets the value with")]
    [InlineData("public partial int Count { get; init; }", "its set accessor is 'init'")]
    [InlineData("public partial int Count { set; }", "it has no get accessor")]
    public void OnAPropertyTheGeneratorCannotImplement_IsReported(
        string declaration,
        string expectedReason)
    {
        var inputCode = CreateInput(
            $$"""
              public partial class Picker : Control
              {
                  [DirectProperty]
                  {{declaration}}
              }
              """);

        var diagnostic = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode).Should().ContainSingle().Which;

        diagnostic.Id.Should().Be("AtcXamlToolkit0030");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Contain(
            "is decorated with [DirectProperty], but no implementation is generated for it: " + expectedReason);
    }

    [Fact]
    public void OnAPartialPropertyBeforeCSharp14_IsReported()
    {
        const string inputCode =
            """
            namespace Avalonia
            {
                public class AvaloniaObject
                {
                }
            }

            namespace TestNamespace
            {
                using Atc.XamlToolkit.Controls.Attributes;

                public partial class Picker : Avalonia.AvaloniaObject
                {
                    [DirectProperty]
                    public partial int Count { get; set; }
                }
            }
            """;

        var (generatorResult, diagnostics) = RunGeneratorWithLanguageVersion<FrameworkElementGenerator>(LanguageVersion.CSharp13, inputCode);

        var diagnostic = diagnostics.Should().ContainSingle().Which;
        diagnostic.Id.Should().Be("AtcXamlToolkit0031");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Be(
            "Partial property 'Count' is decorated with [DirectProperty], but its file is compiled with a C# version before 14. The generated implementation keeps the value in the backing field of the 'field' keyword, which C# 14 introduced, so none is generated. Set LangVersion to 14 or later, or put [DirectProperty] on a private field.");
        generatorResult.GeneratedSources.Should().NotContain(x => x.SourceText.ToString().Contains("CountProperty", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("[StyledProperty] [DirectProperty]", "private int count;", "styled")]
    [InlineData("[DirectProperty] [StyledProperty]", "public partial int Count { get; set; }", "styled")]
    public void BesideAnotherPropertyAttribute_IsLeftOut_ForThatOne(
        string attributes,
        string member,
        string expectedKind)
    {
        var inputCode = CreateInput(
            $$"""
              public partial class Picker : Control
              {
                  {{attributes}}
                  {{member}}
              }
              """);

        var diagnostic = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode).Should().ContainSingle().Which;

        diagnostic.Id.Should().Be("AtcXamlToolkit0013");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().EndWith(
            $"has no effect: [StyledProperty] makes it a {expectedKind} property, and a member is one kind of property. Remove one of the attributes.");
        GetLocationText(diagnostic).Should().Be("DirectProperty");
        GetSourcesGeneratedForAvaloniaConsumer(inputCode).Should().Contain(x => x.Contains("global::Avalonia.StyledProperty<int> CountProperty", StringComparison.Ordinal))
            .And.NotContain(x => x.Contains("RegisterDirect", StringComparison.Ordinal));
    }

    [Fact]
    public void BesideObservableProperty_ObservablePropertyIsLeftOut()
    {
        var inputCode = CreateInput(
            """
            public partial class Picker : Control
            {
                [ObservableProperty]
                [DirectProperty]
                private int count;
            }
            """);

        var diagnostic = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode).Should().ContainSingle().Which;

        diagnostic.Id.Should().Be("AtcXamlToolkit0013");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Contain("[DirectProperty] makes it a direct property");
        AssertCompilesWithAllGenerators(inputCode);
    }

    [Fact]
    public void IsReadOnly_OnAPartialPropertyWithASetterAsAccessibleAsTheProperty_IsReported()
    {
        var inputCode = CreateInput(
            """
            public partial class Picker : Control
            {
                [DirectProperty(IsReadOnly = true)]
                public partial int Count { get; set; }
            }
            """);

        var diagnostic = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode).Should().ContainSingle().Which;

        diagnostic.Id.Should().Be("AtcXamlToolkit0013");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Contain(
            "the set accessor is as accessible as the property, so any code that can read 'Count' can set it too; only bindings and SetValue are kept out");
        GetSourcesGeneratedForAvaloniaConsumer(inputCode).Should().Contain(x => x.Contains("static o => o.Count);", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("PropertyName = \"Total\"")]
    [InlineData("AccessModifier = PropertyAccessModifier.Internal")]
    [InlineData("SetterAccessModifier = PropertyAccessModifier.Private")]
    public void AnOptionThePartialPropertyDeclares_IsReported(string option)
    {
        var inputCode = CreateInput(
            $$"""
              public partial class Picker : Control
              {
                  [DirectProperty({{option}})]
                  public partial int Count { get; set; }
              }
              """);

        GetGeneratorDiagnosticIdsForAvaloniaConsumer(inputCode).Should().Equal("AtcXamlToolkit0013");
    }

    [Fact]
    public void InAPropertyTemplate_IsReportedAtTheTemplate_AndNotGivenToTheClasses()
    {
        var inputCode = CreateInput(
            """
            [DependencyPropertyTemplate]
            public sealed class SelectionTemplate
            {
                [DirectProperty]
                private int selectedIndex;
            }

            [UseDependencyPropertyTemplate(typeof(SelectionTemplate))]
            public partial class Picker : Control
            {
            }
            """);

        var diagnostic = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode).Should().ContainSingle().Which;

        diagnostic.Id.Should().Be("AtcXamlToolkit0020");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Contain("a direct property keeps its value in a field of the class itself");
        GetSourcesGeneratedForAvaloniaConsumer(inputCode).Should().NotContain(x => x.Contains("SelectedIndexProperty", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(
        "[StyledProperty] public partial string Title { get; set; }",
        "[DirectProperty] private string title = string.Empty;",
        "title")]
    [InlineData(
        "[DirectProperty] public partial string Title { get; set; } = string.Empty;",
        "[StyledProperty] private string title = string.Empty;",
        "title")]
    [InlineData(
        "[StyledProperty] private string? caption; [StyledProperty(PropertyName = \"Title\")] private string? heading;",
        "[DirectProperty] private string title = string.Empty;",
        "title")]
    public void ANameAnotherPropertyGenerates_IsLeftOut_ForTheField(
        string first,
        string second,
        string expectedMemberLeftOut)
    {
        var inputCode = CreateInput(
            $$"""
              public partial class Picker : Control
              {
                  {{first}}

                  {{second}}
              }
              """);

        var diagnostic = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode)
            .Where(x => x.Id == "AtcXamlToolkit0019")
            .Should().ContainSingle().Which;

        GetLocationText(diagnostic).Should().Be(expectedMemberLeftOut);
    }

    [Fact]
    public void UnsetValue_NamingAConstantTheTypeDoesNotHave_IsReported()
    {
        var inputCode = CreateInput(
            """
            public partial class Picker : Control
            {
                [DirectProperty(UnsetValue = PropertyDefaultValueConstants.NaN)]
                private int selectedIndex;
            }
            """);

        var diagnostic = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode).Should().ContainSingle().Which;

        diagnostic.Id.Should().Be("AtcXamlToolkit0028");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().StartWith("UnsetValue 'NaN' of 'selectedIndex' names a constant that 'int' does not have.");
        AssertCompilesWithAllGenerators(inputCode);
    }

    private static string GetLocationText(Diagnostic diagnostic)
        => diagnostic.Location.SourceTree!.GetText().ToString(diagnostic.Location.SourceSpan);

    private static string CreateInput(string classCode)
        => $$"""
             using Atc.XamlToolkit;
             using Atc.XamlToolkit.Controls.Attributes;
             using Avalonia;
             using Avalonia.Controls;

             namespace TestNamespace;

             {{classCode}}
             """;
}