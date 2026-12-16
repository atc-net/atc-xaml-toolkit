namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// What the generators report for <c>[DependencyProperty]</c> and <c>[StyledProperty]</c> on a property: a property
/// they cannot implement (AtcXamlToolkit0030), an option or an initializer with no effect (AtcXamlToolkit0013), a
/// partial property in a property template (AtcXamlToolkit0020), a missing default value constant
/// (AtcXamlToolkit0028), and <c>[ObservableProperty]</c> beside them (AtcXamlToolkit0013).
/// </summary>
public sealed class FrameworkElementGeneratorTests_PartialProperty_Diagnostics : GeneratorTestBase
{
    [Theory]
    [InlineData("public int Count { get; set; }", "it is not partial")]
    [InlineData("public partial int Count { get; set; } public partial int Count { get => 0; set { } }", "its implementation is written in the class")]
    [InlineData("public static partial int Count { get; set; }", "it is static, and a dependency property belongs to an instance")]
    [InlineData("public partial int this[int index] { get; set; }", "it is an indexer")]
    [InlineData("public partial ref int Count { get; }", "it returns a reference")]
    [InlineData("public partial int Count { set; }", "it has no get accessor")]
    [InlineData("public partial int Count { get; init; }", "its set accessor is 'init'")]
    public void PropertyTheGeneratorCannotImplement_Wpf_IsReported(
        string declaration,
        string expectedReason)
    {
        var inputCode =
            $$"""
              namespace TestNamespace;

              public partial class MyControl : UserControl
              {
                  [DependencyProperty]
                  {{declaration}}
              }
              """;

        var (generatorResult, diagnostics) = RunGenerator<FrameworkElementGenerator>(inputCode);

        var diagnostic = diagnostics.Should().ContainSingle().Which;
        diagnostic.Id.Should().Be("AtcXamlToolkit0030");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture)
            .Should().StartWith("Property '")
            .And.Contain("is decorated with [DependencyProperty], but no implementation is generated for it: " + expectedReason);
        generatorResult.GeneratedSources
            .Select(x => x.SourceText.ToString())
            .Should().NotContain(x => x.Contains("CountProperty", StringComparison.Ordinal));
    }

    [Fact]
    public void PropertyTheGeneratorCannotImplement_Avalonia_IsReportedAsAStyledProperty()
    {
        const string inputCode =
            """
            using Atc.XamlToolkit.Controls.Attributes;

            namespace TestNamespace;

            public partial class MyControl : global::Avalonia.Controls.UserControl
            {
                [StyledProperty]
                public static partial int Count { get; set; }
            }
            """;

        var diagnostic = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode).Should().ContainSingle().Which;

        diagnostic.Id.Should().Be("AtcXamlToolkit0030");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture)
            .Should().Be("Property 'Count' is decorated with [StyledProperty], but no implementation is generated for it: it is static, and a styled property belongs to an instance. For a value set on other objects, put [AttachedProperty] on a private static field");
        diagnostic.Location.GetLineSpan().StartLinePosition.Line.Should().Be(7);
    }

    [Fact]
    public void Initializer_IsReported_AndThePropertyIsStillImplemented()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class MyControl : UserControl
            {
                [DependencyProperty]
                public partial int Count { get; set; } = 5;
            }
            """;

        var (generatorResult, diagnostics) = RunGenerator<FrameworkElementGenerator>(inputCode);

        var diagnostic = diagnostics.Should().ContainSingle().Which;
        diagnostic.Id.Should().Be("AtcXamlToolkit0013");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture)
            .Should().Be("'initializer' on 'Count' in 'MyControl' has no effect: the property system keeps the value of a dependency property, so the implementation has no field for an initializer to set, and the compiler refuses it (CS8050). Remove the initializer, and set DefaultValue on [DependencyProperty] instead.");
        diagnostic.Location.SourceTree!.ToString().Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length)
            .Should().Be("= 5");
        Assert.Single(generatorResult.GeneratedSources).SourceText.ToString()
            .Should().Contain("public partial int Count");
    }

    [Theory]
    [InlineData("PropertyName = \"Total\"", "PropertyName", "a partial property has the name it is declared with")]
    [InlineData("AccessModifier = PropertyAccessModifier.Internal", "AccessModifier", "a partial property has the accessibility it is declared with, which its identifier field takes too")]
    [InlineData("SetterAccessModifier = PropertyAccessModifier.Private", "SetterAccessModifier", "a partial property declares the accessibility of its accessors")]
    [InlineData("GenerateClrAccessors = false", "GenerateClrAccessors", "a partial property is declared, so its implementation is always generated")]
    public void OptionThatThePartialPropertyDeclares_IsReported_AndTheDeclarationIsTaken(
        string option,
        string optionName,
        string expectedReason)
    {
        var inputCode =
            $$"""
              namespace TestNamespace;

              public partial class MyControl : UserControl
              {
                  [DependencyProperty({{option}})]
                  protected partial int Count { get; set; }
              }
              """;

        var (generatorResult, diagnostics) = RunGenerator<FrameworkElementGenerator>(inputCode);

        var diagnostic = diagnostics.Should().ContainSingle().Which;
        diagnostic.Id.Should().Be("AtcXamlToolkit0013");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture)
            .Should().Be($"'{optionName}' on 'Count' in 'MyControl' has no effect: {expectedReason}");

        var generated = Assert.Single(generatorResult.GeneratedSources).SourceText.ToString();
        generated.Should().Contain("protected static readonly global::System.Windows.DependencyProperty CountProperty = global::System.Windows.DependencyProperty.Register(");
        generated.Should().Contain("nameof(Count),");
        generated.Should().MatchRegex(@"protected partial int Count\s*\{\s*get => \(int\)GetValue\(CountProperty\);\s*set => SetValue\(CountProperty, value\);\s*\}");
    }

    [Fact]
    public void PartialPropertyInAPropertyTemplate_IsReported()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            [DependencyPropertyTemplate]
            internal abstract partial class SizeMembers
            {
                [DependencyProperty]
                private double width;

                [DependencyProperty]
                public partial double Size { get; set; }
            }

            [UseDependencyPropertyTemplate(typeof(SizeMembers))]
            public partial class MyControl : UserControl
            {
            }
            """;

        var diagnostics = RunGenerator<FrameworkElementGenerator>(inputCode).Diagnostics;

        var diagnostic = diagnostics.Should().ContainSingle().Which;
        diagnostic.Id.Should().Be("AtcXamlToolkit0020");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture)
            .Should().Be("[DependencyProperty] in the property template 'SizeMembers' has no effect: a template gives the classes that use it its attributed fields only, and the template itself gets no code. Make the property 'Size' a private field, or declare it in the classes.");
    }

    [Fact]
    public void DefaultValueConstantTheTypeLacks_OnAPartialProperty_IsReported()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class MyControl : UserControl
            {
                [DependencyProperty(DefaultValue = PropertyDefaultValueConstants.NaN)]
                public partial uint Count { get; set; }
            }
            """;

        var diagnostics = RunGenerator<FrameworkElementGenerator>(inputCode).Diagnostics;

        var diagnostic = diagnostics.Should().ContainSingle().Which;
        diagnostic.Id.Should().Be("AtcXamlToolkit0028");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Contain("'Count'");
    }

    /// <summary>
    /// A partial property left out would have no implementation, so the member of the other kind is left out.
    /// </summary>
    /// <param name="declarations">The Avalonia classes, with a partial styled property and a member of another kind of the same name.</param>
    /// <param name="expectedReason">The reason the AtcXamlToolkit0019 message gives for the member left out.</param>
    [Theory]
    [InlineData(
        "public partial class Item : global::Avalonia.Controls.UserControl { [AttachedProperty] private static bool isOpen; [StyledProperty] public partial bool IsOpen { get; set; } }",
        "the field 'isOpen' is left out, because the partial property 'IsOpen' generates it already")]
    [InlineData(
        "[AttachedProperty<bool>(\"IsOpen\")] public partial class Item : global::Avalonia.Controls.UserControl { [StyledProperty] public partial bool IsOpen { get; set; } }",
        "the attribute is left out, because the partial property 'IsOpen' generates it already")]
    [InlineData(
        "[DependencyPropertyTemplate] internal abstract class Members { [StyledProperty] private int count; } [UseDependencyPropertyTemplate(typeof(Members))] public partial class Item : global::Avalonia.Controls.UserControl { [StyledProperty] public partial int Count { get; set; } }",
        "the field 'count' of the template 'Members' is left out, because a partial property of that name generates it already")]
    public void PartialProperty_WinsOverAMemberOfAnotherKind_AndCompiles(
        string declarations,
        string expectedReason)
    {
        var problems = GetEveryWarningWithAllGenerators(
                withPlatformPackage: true,
                "#nullable enable\r\nusing Atc.XamlToolkit.Controls.Attributes;\r\n\r\nnamespace TestNamespace;\r\n\r\n" + declarations)
            .Where(x => !x.StartsWith(Environment.NewLine, StringComparison.Ordinal))
            .ToList();

        problems.Should().NotContain(x => x.StartsWith("Error", StringComparison.Ordinal));
        problems.Should().ContainSingle(x => x.Contains("AtcXamlToolkit0019", StringComparison.Ordinal))
            .Which.Should().Contain(expectedReason);
    }

    [Theory]
    [InlineData("public partial int Total { get; set; }", true)]
    [InlineData("protected partial int Total { get; set; }", true)]
    [InlineData("public partial int Total { get; private set; }", false)]
    [InlineData("public partial int Total { get; protected set; }", false)]
    [InlineData("public partial int Total { get; }", false)]
    [InlineData("private partial int Total { get; set; }", false)]
    public void IsReadOnly_WithASetterAsAccessibleAsTheProperty_IsReported(
        string declaration,
        bool isReported)
    {
        var inputCode =
            $$"""
              namespace TestNamespace;

              public partial class MyControl : UserControl
              {
                  [DependencyProperty(IsReadOnly = true)]
                  {{declaration}}
              }
              """;

        var (generatorResult, diagnostics) = RunGenerator<FrameworkElementGenerator>(inputCode);

        Assert.Single(generatorResult.GeneratedSources).SourceText.ToString()
            .Should().Contain("TotalPropertyKey = global::System.Windows.DependencyProperty.RegisterReadOnly(");

        if (!isReported)
        {
            diagnostics.Should().BeEmpty();
            return;
        }

        var diagnostic = diagnostics.Should().ContainSingle().Which;
        diagnostic.Id.Should().Be("AtcXamlToolkit0013");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture)
            .Should().Be("'IsReadOnly' on 'Total' in 'MyControl' has no effect: the set accessor is as accessible as the property and writes through the key, so any code that can read 'Total' can set it too; only bindings and styles are kept out. Declare 'private set', or another accessibility narrower than the property's, or leave the set accessor out");
    }

    [Fact]
    public void NotifyPropertyChangedFor_OnADependencyProperty_PointsToTheCallback()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class MyControl : UserControl
            {
                [DependencyProperty]
                [NotifyPropertyChangedFor(nameof(Twice))]
                public partial int Count { get; set; }

                public int Twice => Count * 2;
            }
            """;

        var diagnostic = RunGenerator<ViewModelGenerator>(inputCode).Diagnostics.Should().ContainSingle().Which;

        diagnostic.Id.Should().Be("AtcXamlToolkit0032");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture)
            .Should().Be("[NotifyPropertyChangedFor] on 'Count' has no effect: only the setter generated for an [ObservableProperty] field or partial property reads it, and [DependencyProperty] makes 'Count' a property the property system sets. React to the change in a PropertyChangedCallback or with GeneratePartialHooks, and remove [NotifyPropertyChangedFor].");
    }

    [Theory]
    [InlineData("[ObservableProperty, DependencyProperty] public partial int Count { get; set; }", "Count")]
    [InlineData("[ObservableProperty, DependencyProperty] private int count;", "count")]
    public void ObservablePropertyBesideDependencyProperty_ViewModelGeneratorLeavesItOut_AndReportsIt(
        string member,
        string memberName)
    {
        var inputCode =
            $$"""
              namespace TestNamespace;

              public partial class MyViewModel : ViewModelBase
              {
                  {{member}}
              }
              """;

        var (generatorResult, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        var diagnostic = diagnostics.Should().ContainSingle().Which;
        diagnostic.Id.Should().Be("AtcXamlToolkit0013");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture)
            .Should().Be($"'[ObservableProperty]' on '{memberName}' in 'MyViewModel' has no effect: [DependencyProperty] makes it a dependency property, which the property system notifies the changes of. Remove [ObservableProperty].");
        generatorResult.GeneratedSources
            .Select(x => x.SourceText.ToString())
            .Should().NotContain(x => x.Contains(" Count", StringComparison.Ordinal));
    }

    [Fact]
    public void ObservablePropertyBesideStyledProperty_Avalonia_CompilesWithTheOneWarning()
    {
        const string inputCode =
            """
            #nullable enable
            using Atc.XamlToolkit.Controls.Attributes;

            namespace TestNamespace;

            public partial class MyControl : global::Avalonia.Controls.UserControl
            {
                [ObservableProperty]
                [StyledProperty]
                public partial int Count { get; set; }
            }
            """;

        var problems = GetEveryWarningWithAllGenerators(withPlatformPackage: true, inputCode);

        problems
            .Where(x => !x.StartsWith(Environment.NewLine, StringComparison.Ordinal))
            .Should().ContainSingle()
            .Which.Should().StartWith("Warning AtcXamlToolkit0013 '[ObservableProperty]' on 'Count' in 'MyControl' has no effect: [StyledProperty] makes it a styled property");
    }
}