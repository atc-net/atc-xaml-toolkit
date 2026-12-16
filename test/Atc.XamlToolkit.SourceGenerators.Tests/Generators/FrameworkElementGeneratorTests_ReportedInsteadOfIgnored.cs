namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// Framework-element inputs the generator leaves out. They were left out without a word; now
/// each one is reported where it is written.
/// </summary>
public sealed class FrameworkElementGeneratorTests_ReportedInsteadOfIgnored : GeneratorTestBase
{
    private const string AvaloniaHead = "using Atc.XamlToolkit.Controls.Attributes;\r\n\r\nnamespace Contoso.App;\r\n\r\n";

    /// <summary>
    /// The WPF attributes and the type a property or a routed event is generated from, declared
    /// here because the test project does not reference WPF.
    /// </summary>
    private const string WpfTypes =
        """
        namespace Atc.XamlToolkit.Controls.Attributes
        {
            [System.AttributeUsage(System.AttributeTargets.Field)]
            public sealed class DependencyPropertyAttribute : System.Attribute
            {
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

        """;

    private static void AssertReportedAt(
        IEnumerable<Diagnostic> diagnostics,
        string id,
        string inputCode,
        string expectedLocatedText)
    {
        var diagnostic = diagnostics
            .Should()
            .ContainSingle(x => x.Id == id)
            .Subject;

        diagnostic.Location.Kind.Should().Be(LocationKind.SourceFile);
        diagnostic.Location.SourceSpan.Start.Should().Be(inputCode.LastIndexOf(expectedLocatedText, StringComparison.Ordinal));
        inputCode.Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length).Should().Be(expectedLocatedText);
    }

    /// <summary>
    /// A field the generator cannot take is reported with the rule it breaks, also in a class
    /// with nothing else to generate, and in a property template, once.
    /// </summary>
    /// <param name="declarations">The Avalonia classes, with a field that the generator cannot take.</param>
    /// <param name="expectedId">The id of the diagnostic for the rule the field breaks.</param>
    /// <param name="expectedLocatedText">The text the diagnostic points to: the name of the field.</param>
    [Theory]
    [InlineData("public partial class MyControl : global::Avalonia.Controls.UserControl { [StyledProperty] public int count; }", "AtcXamlToolkit0003", "count")]
    [InlineData("public partial class MyControl : global::Avalonia.Controls.UserControl { [StyledProperty] protected int count; [StyledProperty] private int title; }", "AtcXamlToolkit0003", "count")]
    [InlineData("public partial class MyControl : global::Avalonia.Controls.UserControl { [StyledProperty] private int Count; }", "AtcXamlToolkit0004", "Count")]
    [InlineData("public partial class MyHelper : global::Avalonia.AvaloniaObject { [AttachedProperty] internal static int count; }", "AtcXamlToolkit0003", "count")]
    [InlineData("[DependencyPropertyTemplate] internal abstract class Members { [StyledProperty] public int count; [StyledProperty] private int title; } [UseDependencyPropertyTemplate(typeof(Members))] public partial class MyControl : global::Avalonia.Controls.UserControl { } [UseDependencyPropertyTemplate(typeof(Members))] public partial class OtherControl : global::Avalonia.Controls.UserControl { }", "AtcXamlToolkit0003", "count")]
    public void FieldTheGeneratorCannotTake_Avalonia_IsReported(
        string declarations,
        string expectedId,
        string expectedLocatedText)
    {
        var inputCode = AvaloniaHead + declarations;

        AssertReportedAt(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode), expectedId, inputCode, expectedLocatedText);
    }

    /// <summary>
    /// An attribute of the same name from another library is none of the generator's business.
    /// </summary>
    [Fact]
    public void FieldWithAnAttributeOfTheSameNameFromAnotherLibrary_Avalonia_IsNotReported()
    {
        var inputCode = "namespace Other { [System.AttributeUsage(System.AttributeTargets.Field)] public sealed class StyledPropertyAttribute : System.Attribute { } }\r\n\r\nnamespace Contoso.App;\r\n\r\npublic partial class MyControl : global::Avalonia.Controls.UserControl { [Other.StyledProperty] public int Count; }";

        GetGeneratorDiagnosticIdsForAvaloniaConsumer(inputCode)
            .Should()
            .NotContain(["AtcXamlToolkit0003", "AtcXamlToolkit0004"]);
    }

    /// <summary>
    /// A routed event on another platform is reported as AtcXamlToolkit0010 only.
    /// </summary>
    [Fact]
    public void NonPrivateRoutedEventField_Avalonia_IsOnlyReportedAsNotSupported()
    {
        var inputCode = "namespace Atc.XamlToolkit.Controls.Attributes { [System.AttributeUsage(System.AttributeTargets.Field)] public sealed class RoutedEventAttribute : System.Attribute { } }\r\n\r\nnamespace Contoso.App;\r\n\r\npublic partial class MyControl : global::Avalonia.Controls.UserControl { [Atc.XamlToolkit.Controls.Attributes.RoutedEvent] public static readonly object tap = new(); }";

        var ids = GetGeneratorDiagnosticIdsForAvaloniaConsumer(inputCode);

        ids.Should().Contain("AtcXamlToolkit0010");
        ids.Should().NotContain("AtcXamlToolkit0003");
    }

    /// <summary>
    /// On WPF a routed event field must also be a RoutedEvent, and must not end with Event:
    /// the generated field adds it.
    /// </summary>
    /// <param name="member">The field of the WPF control that the generator cannot take.</param>
    /// <param name="expectedId">The id of the diagnostic for the rule the field breaks.</param>
    /// <param name="expectedLocatedText">The text the diagnostic points to: the name of the field.</param>
    [Theory]
    [InlineData("[DependencyProperty] public int count;", "AtcXamlToolkit0003", "count")]
    [InlineData("[DependencyProperty] private int Count;", "AtcXamlToolkit0004", "Count")]
    [InlineData("[RoutedEvent] public static readonly System.Windows.RoutedEvent valueChanged;", "AtcXamlToolkit0003", "valueChanged")]
    [InlineData("[RoutedEvent] private static readonly System.Windows.RoutedEvent ValueChanged;", "AtcXamlToolkit0004", "ValueChanged")]
    [InlineData("[RoutedEvent] private static readonly System.Windows.RoutedEvent valueChangedEvent;", "AtcXamlToolkit0013", "valueChangedEvent")]
    [InlineData("[RoutedEvent] private static readonly object valueChanged;", "AtcXamlToolkit0013", "valueChanged")]
    public void FieldTheGeneratorCannotTake_Wpf_IsReported(
        string member,
        string expectedId,
        string expectedLocatedText)
    {
        var inputCode = WpfTypes + "namespace Contoso.App\r\n{\r\n    using Atc.XamlToolkit.Controls.Attributes;\r\n\r\n    public partial class MyControl\r\n    {\r\n        " + member + "\r\n    }\r\n}";

        AssertReportedAt(RunGenerator<FrameworkElementGenerator>(inputCode).GeneratorResult.Diagnostics, expectedId, inputCode, expectedLocatedText);
    }

    /// <summary>
    /// A property template gives the classes that use it its attributed fields, nothing else.
    /// What else it carries is reported once, where it is written.
    /// </summary>
    /// <param name="template">The property template, with an attribute that has no effect there.</param>
    /// <param name="expectedLocatedText">The text the diagnostic points to: the attribute without effect.</param>
    [Theory]
    [InlineData("[DependencyPropertyTemplate] [StyledProperty<int>(\"Value\")] internal abstract class Members { [StyledProperty] private int count; }", "StyledProperty<int>(\"Value\")")]
    [InlineData("[DependencyPropertyTemplate] [AttachedProperty<int>(\"Value\")] internal abstract class Members { [StyledProperty] private int count; }", "AttachedProperty<int>(\"Value\")")]
    [InlineData("[DependencyPropertyTemplate] internal abstract class Inner { [StyledProperty] private int title; } [DependencyPropertyTemplate] [UseDependencyPropertyTemplate(typeof(Inner))] internal abstract class Members { [StyledProperty] private int count; }", "UseDependencyPropertyTemplate(typeof(Inner))")]
    [InlineData("[DependencyPropertyTemplate] [DefaultStyleKey(typeof(string))] internal abstract class Members { [StyledProperty] private int count; }", "DefaultStyleKey(typeof(string))")]
    [InlineData("[DependencyPropertyTemplate] internal abstract class Members { [StyledProperty] private int count; [RelayCommand] private void Save() { } }", "RelayCommand")]
    [InlineData("[DependencyPropertyTemplate] internal abstract class Members { [StyledProperty] private int count; [TemplatePartField(\"PART_Root\")] private global::Avalonia.Controls.Border? partRoot; }", "TemplatePartField(\"PART_Root\")")]
    public void AttributeWithoutEffectInAPropertyTemplate_Avalonia_IsReportedOnce(
        string template,
        string expectedLocatedText)
    {
        var inputCode = AvaloniaHead + template + " [UseDependencyPropertyTemplate(typeof(Members))] public partial class MyControl : global::Avalonia.Controls.Primitives.TemplatedControl { } [UseDependencyPropertyTemplate(typeof(Members))] public partial class OtherControl : global::Avalonia.Controls.Primitives.TemplatedControl { }";

        AssertCompilesWithAllGenerators(inputCode);

        var diagnostics = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode);

        AssertReportedAt(diagnostics, "AtcXamlToolkit0020", inputCode, expectedLocatedText);
        diagnostics.Select(x => x.Id).Should().NotContain("AtcXamlToolkit0002");
    }

    /// <summary>
    /// A name in Exclude that is not a member of the template leaves nothing out.
    /// </summary>
    /// <param name="exclude">The Exclude argument of the <c>[UseDependencyPropertyTemplate]</c>.</param>
    /// <param name="expectedCount">The number of names in Exclude that are reported as no member of the template.</param>
    [Theory]
    [InlineData("Exclude = [\"Nope\"]", 1)]
    [InlineData("Exclude = [\"Count\", \"Nope\", \"Other\"]", 2)]
    [InlineData("Exclude = [\"Count\"]", 0)]
    [InlineData("Exclude = [\"count\", \"Title\"]", 0)]
    public void ExcludedNameThatIsNotATemplateMember_Avalonia_IsReported(
        string exclude,
        int expectedCount)
    {
        var inputCode = AvaloniaHead + "[DependencyPropertyTemplate] internal abstract class Members { [StyledProperty] private int count; [StyledProperty(PropertyName = \"Title\")] private string? caption; } [UseDependencyPropertyTemplate(typeof(Members), " + exclude + ")] public partial class MyControl : global::Avalonia.Controls.UserControl { }";

        AssertCompilesWithAllGenerators(inputCode);

        var diagnostics = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode)
            .Where(x => x.Id == "AtcXamlToolkit0013")
            .ToList();

        diagnostics.Should().HaveCount(expectedCount);

        foreach (var diagnostic in diagnostics)
        {
            inputCode.Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length).Should().StartWith("UseDependencyPropertyTemplate(typeof(Members)");
        }
    }

    /// <summary>
    /// A template that cannot be applied is reported as AtcXamlToolkit0012 only.
    /// </summary>
    [Fact]
    public void ExcludedNameOfATemplateThatCannotBeApplied_Avalonia_IsNotReported()
    {
        var inputCode = AvaloniaHead + "internal abstract class Members { [StyledProperty] private int count; } [UseDependencyPropertyTemplate(typeof(Members), Exclude = [\"Nope\"])] public partial class MyControl : global::Avalonia.Controls.UserControl { }";

        var ids = GetGeneratorDiagnosticIdsForAvaloniaConsumer(inputCode);

        ids.Should().Contain("AtcXamlToolkit0012");
        ids.Should().NotContain("AtcXamlToolkit0013");
    }

    /// <summary>
    /// A field with the name of a property the class's own attribute declares is left out.
    /// </summary>
    [Fact]
    public void FieldWithTheNameOfAClassLevelProperty_Avalonia_IsReportedAndLeftOut()
    {
        var inputCode = AvaloniaHead + "[StyledProperty<int>(\"Value\")] public partial class MyControl : global::Avalonia.Controls.UserControl { [StyledProperty] private int value; }";

        AssertCompilesWithAllGenerators(inputCode);

        AssertReportedAt(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode), "AtcXamlToolkit0019", inputCode, "value");
    }
}