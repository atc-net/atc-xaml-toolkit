namespace Atc.XamlToolkit.SourceGenerators.Tests.Refactorings;

/// <summary>
/// The refactoring turns a <c>[DependencyProperty]</c> or <c>[StyledProperty]</c> field into a partial property, written
/// from what the generator makes of the field, so the generated code is the same before and after; where that cannot
/// be, it is not offered.
/// </summary>
public sealed class DependencyPropertyFieldToPartialPropertyTests : GeneratorTestBase
{
    private const string WpfTypes = Generators.FrameworkElementGeneratorTests_PartialProperty.WpfTypes;

    private const string WinUITypes =
        """
        #nullable disable
        namespace Microsoft.UI.Xaml
        {
            public class DependencyObject
            {
                public object GetValue(DependencyProperty dp) => null;

                public void SetValue(DependencyProperty dp, object value)
                {
                }
            }

            public class FrameworkElement : DependencyObject
            {
            }

            public sealed class DependencyProperty
            {
                public static DependencyProperty Register(string name, global::System.Type propertyType, global::System.Type ownerType, PropertyMetadata typeMetadata) => new DependencyProperty();
            }

            public class PropertyMetadata
            {
                public PropertyMetadata(object defaultValue)
                {
                }

                public PropertyMetadata(object defaultValue, PropertyChangedCallback propertyChangedCallback)
                {
                }
            }

            public delegate void PropertyChangedCallback(DependencyObject d, DependencyPropertyChangedEventArgs e);

            public sealed class DependencyPropertyChangedEventArgs
            {
            }
        }

        namespace Microsoft.UI.Xaml.Controls
        {
            public class UserControl : Microsoft.UI.Xaml.FrameworkElement
            {
            }
        }
        """;

    /// <summary>
    /// The options a partial property declares itself become the declaration: the name, the accessibility, the setter's
    /// modifier, and no setter for a <c>readonly</c> field; the other options stay on the attribute.
    /// </summary>
    public static TheoryData<string, string> Fields
        => new()
        {
            { "[DependencyProperty(DefaultValue = 0, PropertyChangedCallback = nameof(OnValueChanged))]\n    private double $$value;", "[DependencyProperty(DefaultValue = 0, PropertyChangedCallback = nameof(OnValueChanged))]\n    public partial double Value { get; set; }" },
            { "[DependencyProperty(AccessModifier = PropertyAccessModifier.Internal)]\n    private string $$caption;", "[DependencyProperty]\n    internal partial string Caption { get; set; }" },
            { "[DependencyProperty(IsReadOnly = true)]\n    private double $$percentage;", "[DependencyProperty(IsReadOnly = true)]\n    public partial double Percentage { get; private set; }" },
            { "[DependencyProperty(IsReadOnly = true)]\n    private readonly bool $$isAtMaximum;", "[DependencyProperty(IsReadOnly = true)]\n    public partial bool IsAtMaximum { get; }" },
            { "[DependencyProperty(PropertyName = \"State\", SetterAccessModifier = PropertyAccessModifier.Private)]\n    private int $$stateValue;", "[DependencyProperty]\n    public partial int State { get; private set; }" },
            { "[DependencyProperty(Category = \"rows\", Description = \"The rows property\")]\n    private int $$rows;", "[DependencyProperty(Category = \"rows\", Description = \"The rows property\")]\n    public partial int Rows { get; set; }" },
            { "[DependencyProperty(Description = \"The spacing between rows\")]\n    public partial int Spacing { get; set; }\n\n    [DependencyProperty]\n    private int $$rows;", "[DependencyProperty(Description = \"The spacing between rows\")]\n    public partial int Spacing { get; set; }\n\n    [DependencyProperty]\n    public partial int Rows { get; set; }" },
        };

    /// <summary>
    /// Where the conversion cannot compile or would change what the code does, it is not offered.
    /// </summary>
    public static TheoryData<string> FieldsThatStayFields
        => new()
        {
            "[DependencyProperty]\n    private global::System.Collections.Generic.List<int> $$items = [];",
            "[DependencyProperty(GenerateClrAccessors = false)]\n    private int $$count;",
            "[DependencyProperty(GenerateClrAccessors = false)]\n    private int $$count;\n\n    public int Count\n    {\n        get => (int)GetValue(CountProperty);\n        set => SetValue(CountProperty, value);\n    }",
            "[DependencyProperty, global::System.ComponentModel.Category(\"Layout\")]\n    private int $$count;",
            "[DependencyProperty]\n    [global::System.NonSerialized]\n    private int $$count;",
            "[DependencyProperty(IsReadOnly = true, SetterAccessModifier = PropertyAccessModifier.Public)]\n    private int $$total;",
            "[DependencyProperty]\n    private double $$value;\n\n    public double Read() => value;",
            "[DependencyProperty]\n    private volatile int $$count;",
            "[DependencyProperty]\n    private int $$first, second;",
            "[field: DependencyProperty]\n    private int $$count;",
            "[DependencyProperty]\n    private int $$count;\n\n    [DependencyProperty]\n    private int _count;",
            "[DependencyProperty]\n    private string $$caption;\n\n    [DependencyProperty(DefaultValueExpression = \"nameof(caption)\")]\n    private string title;",
        };

    [Theory]
    [MemberData(nameof(Fields))]
    public async Task Convert_WritesTheFieldAsAPartialProperty(
        string field,
        string expectedProperty)
    {
        var fixedSources = await ApplyAsync(WpfControl(field), WpfTypes);

        fixedSources[0].Should().Be(WpfControl(expectedProperty));
    }

    [Fact]
    public async Task Convert_KeepsTheDocumentationRegionAndTrailingComment()
    {
        var fixedSources = await ApplyAsync(
            WpfControl("/// <summary>The value.</summary>\n    #region Values\n    [DependencyProperty]\n    private double $$value; // the value\n    #endregion"),
            WpfTypes);

        fixedSources[0].Should().Be(
            WpfControl("/// <summary>The value.</summary>\n    #region Values\n    [DependencyProperty]\n    public partial double Value { get; set; } // the value\n    #endregion"));
    }

    [Fact]
    public async Task Convert_OfANonNullableReferenceTypeWithoutInitializer_AddsNoWarning()
    {
        var fixedSources = await ApplyAsync(WpfControl("[DependencyProperty]\n    private string $$caption;"), WpfTypes);

        fixedSources[0].Should().Be(WpfControl("[DependencyProperty]\n    public partial string Caption { get; set; }"));
    }

    [Fact]
    public async Task Convert_InAGenericControl_Compiles()
    {
        var fixedSources = await ApplyAsync(
            WpfControl("[DependencyProperty]\n    private T $$value;", "public partial class Gauge<T> : System.Windows.Controls.UserControl"),
            WpfTypes);

        fixedSources[0].Should().Be(
            WpfControl("[DependencyProperty]\n    public partial T Value { get; set; }", "public partial class Gauge<T> : System.Windows.Controls.UserControl"));
    }

    /// <summary>
    /// A sealed class has no derived class for <c>protected</c> to open the property to; the generator narrows it as it
    /// does for the field, and the declaration has what the generator gives.
    /// </summary>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Fact]
    public async Task Convert_InASealedClass_NarrowsAsTheGeneratorDoes()
    {
        var fixedSources = await ApplyAsync(
            WpfControl("[DependencyProperty(AccessModifier = PropertyAccessModifier.Protected)]\n    private int $$count;", "public sealed partial class TestControl : System.Windows.Controls.UserControl"),
            WpfTypes);

        fixedSources[0].Should().Be(
            WpfControl("[DependencyProperty]\n    private partial int Count { get; set; }", "public sealed partial class TestControl : System.Windows.Controls.UserControl"));
        GetGeneratedSources(fixedSources).Should().ContainSingle().Which.Should().Contain("private static readonly global::System.Windows.DependencyProperty CountProperty");
    }

    [Fact]
    public async Task Convert_WithABasePropertyOfTheName_IsNew()
    {
        var fixedSources = await ApplyAsync(
            WpfControl("[DependencyProperty]\n    private double $$value;", "public partial class TestControl : BaseControl"),
            WpfTypes,
            "namespace TestNamespace;\n\npublic class BaseControl : System.Windows.Controls.UserControl\n{\n    public double Value { get; set; }\n}");

        fixedSources[0].Should().Be(
            WpfControl("[DependencyProperty]\n    public new partial double Value { get; set; }", "public partial class TestControl : BaseControl"));
    }

    [Fact]
    public async Task Convert_RenamesACref()
    {
        var fixedSources = await ApplyAsync(
            WpfControl("[DependencyProperty]\n    private double $$value;\n\n    /// <summary>Shows <see cref=\"value\"/>.</summary>\n    public void Show()\n    {\n    }"),
            WpfTypes);

        fixedSources[0].Should().Be(
            WpfControl("[DependencyProperty]\n    public partial double Value { get; set; }\n\n    /// <summary>Shows <see cref=\"Value\"/>.</summary>\n    public void Show()\n    {\n    }"));
    }

    [Fact]
    public async Task Convert_DependencyProperty_OnWinUI()
    {
        var fixedSources = await ApplyAsync(
            WinUIControl("[DependencyProperty]\n    private double $$value;"),
            WinUITypes);

        fixedSources[0].Should().Be(WinUIControl("[DependencyProperty]\n    public partial double Value { get; set; }"));
    }

    [Fact]
    public async Task Convert_StyledProperty_OnAvalonia()
    {
        var fixedSources = await CodeActionTestRunner.ApplyRefactoringForAvaloniaConsumerAsync<FieldToPartialPropertyRefactoringProvider>(
            AvaloniaControl("[StyledProperty]\n    private double $$value;"));

        fixedSources[0].Should().Be(AvaloniaControl("[StyledProperty]\n    public partial double Value { get; set; }"));
        GetEveryWarningWithAllGenerators(withPlatformPackage: true, fixedSources).Should().BeEmpty();
        Normalize(GetSourcesGeneratedForAvaloniaConsumer(fixedSources))
            .Should()
            .Equal(Normalize(GetSourcesGeneratedForAvaloniaConsumer(AvaloniaControl("[StyledProperty]\n    private double value;"))));
    }

    [Theory]
    [MemberData(nameof(FieldsThatStayFields))]
    public async Task Convert_IsNotOffered(string field)
    {
        var titles = await CodeActionTestRunner.GetRefactoringTitlesAsync<FieldToPartialPropertyRefactoringProvider>(
            WpfControl(field),
            WpfTypes);

        titles.Should().BeEmpty();
    }

    /// <summary>
    /// Of two members that give one name the generator makes the first (<c>AtcXamlToolkit0019</c>); a partial property
    /// would win the clash, and the class attribute's default would be lost.
    /// </summary>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Fact]
    public async Task Convert_OfAFieldWhoseNameAClassAttributeGives_IsNotOffered()
    {
        var titles = await CodeActionTestRunner.GetRefactoringTitlesAsync<FieldToPartialPropertyRefactoringProvider>(
            WpfControl("[DependencyProperty]\n    private int $$level;", "[DependencyProperty<int>(\"Level\", DefaultValue = 5)]\npublic partial class TestControl : System.Windows.Controls.UserControl"),
            WpfTypes);

        titles.Should().BeEmpty();
    }

    [Fact]
    public async Task Convert_BeforeCSharp13_IsNotOffered()
    {
        var titles = await CodeActionTestRunner.GetRefactoringTitlesForLanguageVersionAsync<FieldToPartialPropertyRefactoringProvider>(
            LanguageVersion.CSharp12,
            WpfControl("[DependencyProperty]\n    private double $$value;"),
            WpfTypes);

        titles.Should().BeEmpty();
    }

    [Fact]
    public async Task Convert_InAPropertyTemplate_IsNotOffered()
    {
        var titles = await CodeActionTestRunner.GetRefactoringTitlesAsync<FieldToPartialPropertyRefactoringProvider>(
            "namespace TestNamespace;\n\n[DependencyPropertyTemplate]\npublic class Template\n{\n    [DependencyProperty]\n    private int $$count;\n}\n\n[UseDependencyPropertyTemplate(typeof(Template))]\npublic partial class TestControl : System.Windows.Controls.UserControl\n{\n}",
            WpfTypes);

        titles.Should().BeEmpty();
    }

    /// <summary>
    /// Applies the refactoring at the caret, and checks the result: it compiles with the generator without a warning,
    /// and the generator makes the same code of it, but for the doc comments and <c>partial</c>.
    /// </summary>
    private static async Task<string[]> ApplyAsync(params string[] sources)
    {
        var fixedSources = await CodeActionTestRunner.ApplyRefactoringAsync<FieldToPartialPropertyRefactoringProvider>(sources);

        // The WPF and WinUI types are stubs, which the platform's compilation needs; the other generators make nothing of a control.
        GetEveryWarning<FrameworkElementGenerator>(fixedSources).Should().BeEmpty();

        var sourcesWithoutCaret = sources
            .Select(x => x.Replace(CodeActionTestRunner.Caret, string.Empty, StringComparison.Ordinal))
            .ToArray();
        Normalize(GetGeneratedSources(fixedSources)).Should().Equal(Normalize(GetGeneratedSources(sourcesWithoutCaret)));

        return fixedSources;
    }

    private static IReadOnlyList<string> GetGeneratedSources(string[] sources)
        => RunGenerator<FrameworkElementGenerator>(sources)
            .GeneratorResult
            .GeneratedSources
            .Select(x => x.SourceText.ToString())
            .ToList();

    /// <summary>
    /// The generated code without the lines that differ by design: the doc comments, which the field form copies onto
    /// the property and the partial form leaves on the declaration, and <c>partial</c>.
    /// </summary>
    private static IReadOnlyList<string> Normalize(
        IReadOnlyList<string> generatedSources)
        => generatedSources
            .SelectMany(x => x.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
            .Where(x => !x.TrimStart().StartsWith("///", StringComparison.Ordinal))
            .Select(x => x.Replace("partial ", string.Empty, StringComparison.Ordinal))
            .ToList();

    private static string WpfControl(
        string members,
        string classDeclaration = "public partial class TestControl : System.Windows.Controls.UserControl")
        => $$"""
             #nullable enable
             namespace TestNamespace;

             {{classDeclaration}}
             {
                 {{members}}

                 private static void OnValueChanged(System.Windows.DependencyObject d, System.Windows.DependencyPropertyChangedEventArgs e)
                 {
                 }
             }
             """;

    private static string WinUIControl(string members)
        => $$"""
             #nullable enable
             namespace TestNamespace;

             public partial class TestControl : Microsoft.UI.Xaml.Controls.UserControl
             {
                 {{members}}
             }
             """;

    private static string AvaloniaControl(string members)
        => $$"""
             #nullable enable
             using Atc.XamlToolkit.Controls.Attributes;

             namespace TestNamespace;

             public partial class TestControl : global::Avalonia.Controls.UserControl
             {
                 {{members}}
             }
             """;
}