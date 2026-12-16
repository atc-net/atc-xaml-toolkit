namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// Two members of a class, or of the property templates it uses, that would generate a
/// property or a routed event of the same name: the first is generated, the others are
/// reported as <c>AtcXamlToolkit0019</c>. The class's own fields come before the templates'.
/// </summary>
public sealed class FrameworkElementGeneratorTests_DuplicateNames : GeneratorTestBase
{
    private const string DuplicateNameDiagnosticId = "AtcXamlToolkit0019";

    private const string AvaloniaHead = "using Atc.XamlToolkit.Controls.Attributes;\r\n\r\nnamespace Contoso.App;\r\n\r\n";

    private static int CountOf(
        string text,
        string value)
        => text.Split(value).Length - 1;

    [Theory]
    [InlineData("public partial class MyControl : global::Avalonia.Controls.UserControl { [StyledProperty(PropertyName = \"Value\")] private int first; [StyledProperty(PropertyName = \"Value\")] private int second; }", "second", "ValueProperty")]
    [InlineData("public partial class MyControl : global::Avalonia.Controls.UserControl { [StyledProperty(PropertyName = \"Value\")] private int first; [StyledProperty] private int value; }", "value", "ValueProperty")]
    [InlineData("public partial class MyHelper : global::Avalonia.AvaloniaObject { [AttachedProperty(PropertyName = \"Value\")] private static int first; [AttachedProperty(PropertyName = \"Value\")] private static int second; }", "second", "ValueProperty")]
    [InlineData("[StyledProperty<int>(\"Value\")] [StyledProperty<int>(\"Value\")] public partial class MyControl : global::Avalonia.Controls.UserControl { }", "StyledProperty<int>(\"Value\")", "ValueProperty")]
    [InlineData("[DependencyPropertyTemplate] internal abstract class Members { [StyledProperty] private int count; } [UseDependencyPropertyTemplate(typeof(Members))] public partial class MyControl : global::Avalonia.Controls.UserControl { [StyledProperty] private int count; }", "UseDependencyPropertyTemplate(typeof(Members))", "CountProperty")]
    [InlineData("[DependencyPropertyTemplate] internal abstract class Members { [StyledProperty] private int count; } [DependencyPropertyTemplate] internal abstract class MoreMembers { [StyledProperty] private int count; } [UseDependencyPropertyTemplate(typeof(Members))] [UseDependencyPropertyTemplate(typeof(MoreMembers))] public partial class MyControl : global::Avalonia.Controls.UserControl { }", "UseDependencyPropertyTemplate(typeof(MoreMembers))", "CountProperty")]
    [InlineData("[DependencyPropertyTemplate] internal abstract class Members<T> { [StyledProperty] private T count; } [UseDependencyPropertyTemplate(typeof(Members<int>))] public partial class MyControl : global::Avalonia.Controls.UserControl { [StyledProperty] private int count; }", "UseDependencyPropertyTemplate(typeof(Members<int>))", "CountProperty")]
    [InlineData("[AttachedProperty<int>(\"Count\")] [StyledProperty<int>(\"Count\")] public partial class MyControl : global::Avalonia.Controls.UserControl { }", "StyledProperty<int>(\"Count\")", "CountProperty")]
    [InlineData("public partial class MyControl : global::Avalonia.Controls.UserControl { [AttachedProperty] private static int count; [StyledProperty(PropertyName = \"Count\")] private int total; }", "total", "CountProperty")]
    [InlineData("[AttachedProperty<int>(\"Count\")] public partial class MyControl : global::Avalonia.Controls.UserControl { [StyledProperty] private int count; }", "count", "CountProperty")]
    public void TwoMembersWithTheSameName_Avalonia_TheSecondIsReportedAndLeftOut(
        string declarations,
        string expectedLocatedText,
        string identifier)
    {
        var inputCode = AvaloniaHead + declarations;

        AssertCompilesWithAllGenerators(inputCode);

        var diagnostic = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode)
            .Should()
            .ContainSingle(x => x.Id == DuplicateNameDiagnosticId)
            .Subject;

        diagnostic.Location.Kind.Should().Be(LocationKind.SourceFile);
        diagnostic.Location.SourceSpan.Start.Should().Be(inputCode.LastIndexOf(expectedLocatedText, StringComparison.Ordinal));
        inputCode.Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length).Should().Be(expectedLocatedText);

        var generated = string.Join(Environment.NewLine, GetSourcesGeneratedForAvaloniaConsumer(inputCode));
        CountOf(generated, $" {identifier} = ").Should().Be(1);
    }

    /// <summary>
    /// The class's own field is generated, not the template's; the fix is to leave the
    /// template's member out.
    /// </summary>
    [Fact]
    public void TemplateMemberWithTheNameOfAFieldOfTheClass_Avalonia_IsLeftOutAndTheMessageNamesExclude()
    {
        var inputCode = AvaloniaHead + "[DependencyPropertyTemplate] internal abstract class Members { [StyledProperty(DefaultValue = 7)] private int count; } [UseDependencyPropertyTemplate(typeof(Members))] public partial class MyControl : global::Avalonia.Controls.UserControl { [StyledProperty(DefaultValue = 3)] private int count; }";

        var diagnostic = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode)
            .Should()
            .ContainSingle(x => x.Id == DuplicateNameDiagnosticId)
            .Subject;

        diagnostic.GetMessage(global::System.Globalization.CultureInfo.InvariantCulture).Should().Contain("Exclude = [\"Count\"]");

        var generated = string.Join(Environment.NewLine, GetSourcesGeneratedForAvaloniaConsumer(inputCode));
        generated.Should().Contain("defaultValue: 3");
        generated.Should().NotContain("defaultValue: 7");
    }

    /// <summary>
    /// A template's styled property that clashes with an attached property of the class on its
    /// identifier field is left out by its own name.
    /// </summary>
    [Fact]
    public void TemplateStyledPropertyWithTheNameOfAnAttachedProperty_Avalonia_TheMessageNamesTheClashAndExcludeByTheMembersName()
    {
        var inputCode = AvaloniaHead + "[DependencyPropertyTemplate] internal abstract class Members { [StyledProperty] private int count; } [AttachedProperty<int>(\"Count\")] [UseDependencyPropertyTemplate(typeof(Members))] public partial class MyControl : global::Avalonia.Controls.UserControl { }";

        AssertCompilesWithAllGenerators(inputCode);

        var diagnostic = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode)
            .Should()
            .ContainSingle(x => x.Id == DuplicateNameDiagnosticId)
            .Subject;

        diagnostic.Location.SourceSpan.Start.Should().Be(inputCode.IndexOf("UseDependencyPropertyTemplate(typeof(Members))", StringComparison.Ordinal));
        diagnostic.GetMessage(global::System.Globalization.CultureInfo.InvariantCulture)
            .Should()
            .Contain("'CountProperty'")
            .And.Contain("the attached property 'Count'")
            .And.Contain("Exclude = [\"Count\"]");
    }

    /// <summary>
    /// The documentation values of the template whose member is generated fill its placeholders.
    /// </summary>
    [Fact]
    public void TwoTemplatesWithTheSameMember_Avalonia_TheFirstTemplatesDocumentationValuesAreUsed()
    {
        var inputCode = AvaloniaHead + "[DependencyPropertyTemplate] internal abstract class Members { /// <summary>The {0} count.</summary>\r\n [StyledProperty] private int count; } [DependencyPropertyTemplate] internal abstract class MoreMembers { /// <summary>The {0} count.</summary>\r\n [StyledProperty] private int count; } [UseDependencyPropertyTemplate(typeof(Members), DocumentationValues = [\"first\"])] [UseDependencyPropertyTemplate(typeof(MoreMembers), DocumentationValues = [\"second\"])] public partial class MyControl : global::Avalonia.Controls.UserControl { }";

        var generated = string.Join(Environment.NewLine, GetSourcesGeneratedForAvaloniaConsumer(inputCode));

        generated.Should().Contain("The first count.");
        generated.Should().NotContain("The second count.");
    }

    /// <summary>
    /// A field of the class that generates nothing does not take the template's documentation
    /// values from its member.
    /// </summary>
    [Fact]
    public void FieldOfTheClassThatGeneratesNothing_Avalonia_DoesNotTakeTheTemplatesDocumentationValues()
    {
        var inputCode = AvaloniaHead + "[DependencyPropertyTemplate] internal abstract class Members { /// <summary>The {0} count.</summary>\r\n [StyledProperty] private int count; } [UseDependencyPropertyTemplate(typeof(Members), DocumentationValues = [\"drive\"])] public partial class MyControl : global::Avalonia.Controls.UserControl { [global::System.Diagnostics.CodeAnalysis.SuppressMessage(\"Usage\", \"CA0000\")] private int count; }";

        string.Join(Environment.NewLine, GetSourcesGeneratedForAvaloniaConsumer(inputCode))
            .Should()
            .Contain("The drive count.");
    }

    /// <summary>
    /// Routed events are WPF only. The attribute classes are declared here, because the test
    /// project does not reference WPF.
    /// </summary>
    [Fact]
    public void TwoTemplatesWithTheSameRoutedEvent_Wpf_TheSecondIsReportedAndLeftOut()
    {
        const string inputCode =
            """
            namespace Atc.XamlToolkit.Controls.Attributes
            {
                [System.AttributeUsage(System.AttributeTargets.Class)]
                public sealed class DependencyPropertyTemplateAttribute : System.Attribute
                {
                }

                [System.AttributeUsage(System.AttributeTargets.Class, AllowMultiple = true)]
                public sealed class UseDependencyPropertyTemplateAttribute : System.Attribute
                {
                    public UseDependencyPropertyTemplateAttribute(System.Type templateType)
                    {
                    }
                }

                [System.AttributeUsage(System.AttributeTargets.Field)]
                public sealed class RoutedEventAttribute : System.Attribute
                {
                }
            }

            namespace System.Windows
            {
                public sealed class RoutedEvent
                {
                }
            }

            namespace Contoso.App
            {
                using Atc.XamlToolkit.Controls.Attributes;

                [DependencyPropertyTemplate]
                internal abstract class Members
                {
                    [RoutedEvent]
                    private static readonly System.Windows.RoutedEvent valueChanged;
                }

                [DependencyPropertyTemplate]
                internal abstract class MoreMembers
                {
                    [RoutedEvent]
                    private static readonly System.Windows.RoutedEvent valueChanged;
                }

                [UseDependencyPropertyTemplate(typeof(Members))]
                [UseDependencyPropertyTemplate(typeof(MoreMembers))]
                public partial class MyControl
                {
                }
            }
            """;

        var result = RunGenerator<FrameworkElementGenerator>(inputCode).GeneratorResult;

        var diagnostic = result.Diagnostics
            .Should()
            .ContainSingle(x => x.Id == DuplicateNameDiagnosticId)
            .Subject;

        diagnostic.Location.SourceSpan.Start.Should().Be(inputCode.IndexOf("UseDependencyPropertyTemplate(typeof(MoreMembers))", StringComparison.Ordinal));

        var generated = Assert.Single(result.GeneratedSources).SourceText.ToString();
        CountOf(generated, " ValueChangedEvent = ").Should().Be(1);
    }

    /// <summary>
    /// A dependency property and a routed event of the same name would both generate a member with
    /// that name: the property is generated, the routed event is reported and left out.
    /// </summary>
    [Fact]
    public void DependencyPropertyAndRoutedEventWithTheSameName_Wpf_TheRoutedEventIsReportedAndLeftOut()
    {
        const string inputCode =
            """
            namespace Atc.XamlToolkit.Controls.Attributes
            {
                [System.AttributeUsage(System.AttributeTargets.Field)]
                public sealed class DependencyPropertyAttribute : System.Attribute
                {
                    public string? PropertyName { get; set; }
                }

                [System.AttributeUsage(System.AttributeTargets.Field)]
                public sealed class RoutedEventAttribute : System.Attribute
                {
                }
            }

            namespace System.Windows
            {
                public sealed class RoutedEvent
                {
                }
            }

            namespace Contoso.App
            {
                using Atc.XamlToolkit.Controls.Attributes;

                public partial class MyControl
                {
                    [DependencyProperty(PropertyName = "ValueChanged")]
                    private bool hasChanged;

                    [RoutedEvent]
                    private static readonly System.Windows.RoutedEvent valueChanged;
                }
            }
            """;

        var result = RunGenerator<FrameworkElementGenerator>(inputCode).GeneratorResult;

        var diagnostic = result.Diagnostics
            .Should()
            .ContainSingle(x => x.Id == DuplicateNameDiagnosticId)
            .Subject;

        diagnostic.Location.SourceSpan.Start.Should().Be(inputCode.IndexOf("valueChanged;", StringComparison.Ordinal));

        var generated = Assert.Single(result.GeneratedSources).SourceText.ToString();
        CountOf(generated, " ValueChangedProperty = ").Should().Be(1);
        CountOf(generated, " ValueChangedEvent = ").Should().Be(0);
    }
}