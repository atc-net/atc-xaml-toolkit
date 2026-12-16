namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// <c>[DependencyProperty]</c> and <c>[StyledProperty]</c> on a partial property: the generator writes the property
/// identifier field and the implementation of the property, which reads and writes the dependency or styled property.
/// </summary>
[SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK.")]
public sealed class FrameworkElementGeneratorTests_PartialProperty : GeneratorTestBase
{
    /// <summary>
    /// The WPF types the generated code uses, declared here because the test project does not reference WPF. They are
    /// oblivious to nullability, as WPF is.
    /// </summary>
    internal const string WpfTypes =
        """
        #nullable disable
        namespace System.Windows
        {
            public class DependencyObject
            {
                public object GetValue(DependencyProperty dp) => null;

                public void SetValue(DependencyProperty dp, object value)
                {
                }

                public void SetValue(DependencyPropertyKey key, object value)
                {
                }
            }

            public class FrameworkElement : DependencyObject
            {
            }

            public sealed class DependencyProperty
            {
                public static DependencyProperty Register(string name, global::System.Type propertyType, global::System.Type ownerType) => new DependencyProperty();

                public static DependencyProperty Register(string name, global::System.Type propertyType, global::System.Type ownerType, PropertyMetadata typeMetadata) => new DependencyProperty();

                public static DependencyPropertyKey RegisterReadOnly(string name, global::System.Type propertyType, global::System.Type ownerType, PropertyMetadata typeMetadata) => new DependencyPropertyKey();

                public DependencyProperty AddOwner(global::System.Type ownerType) => this;

                public DependencyProperty AddOwner(global::System.Type ownerType, PropertyMetadata typeMetadata) => this;
            }

            public sealed class DependencyPropertyKey
            {
                public DependencyProperty DependencyProperty => null;
            }

            public class PropertyMetadata
            {
                public PropertyMetadata()
                {
                }

                public PropertyMetadata(object defaultValue)
                {
                }

                public PropertyMetadata(PropertyChangedCallback propertyChangedCallback)
                {
                }

                public PropertyMetadata(object defaultValue, PropertyChangedCallback propertyChangedCallback)
                {
                }

                public PropertyMetadata(object defaultValue, PropertyChangedCallback propertyChangedCallback, CoerceValueCallback coerceValueCallback)
                {
                }
            }

            public class FrameworkPropertyMetadata : PropertyMetadata
            {
                public FrameworkPropertyMetadata(object defaultValue, FrameworkPropertyMetadataOptions flags, PropertyChangedCallback propertyChangedCallback, CoerceValueCallback coerceValueCallback, bool isAnimationProhibited)
                {
                }
            }

            public delegate void PropertyChangedCallback(DependencyObject d, DependencyPropertyChangedEventArgs e);

            public delegate object CoerceValueCallback(DependencyObject d, object baseValue);

            public readonly struct DependencyPropertyChangedEventArgs
            {
                public object OldValue => null;

                public object NewValue => null;
            }
        }

        namespace System.Windows.Controls
        {
            public class UserControl : System.Windows.FrameworkElement
            {
            }
        }
        """;

    public static TheoryData<string> Declarations
        => new()
        {
            // Types.
            "public partial string Label { get; set; }",
            "public partial string? Label { get; set; }",
            "public partial int Count { get; set; }",
            "public partial int? Count { get; set; }",
            "public partial bool IsOpen { get; set; }",
            "public partial bool? IsOpen { get; set; }",
            "public partial (int Count, string Name) Pair { get; set; }",
            "public partial List<string?> Items { get; set; }",
            "public partial Dictionary<string, List<int>> Map { get; set; }",
            "public partial double[] Numbers { get; set; }",
            "public partial T? Value { get; set; }",
            "public partial Func<int, string>? Format { get; set; }",
            "public partial DateTime When { get; set; }",
            "public partial StringComparison Comparison { get; set; }",
            "public partial object Thing { get; set; }",

            // Modifiers.
            "public required partial string Label { get; set; }",
            "public virtual partial int Count { get; set; }",
            "public override partial string Title { get; set; }",
            "public sealed override partial string Title { get; set; }",
            "public new partial string Caption { get; set; }",
            "protected internal partial int Count { get; set; }",
            "private protected partial int Count { get; set; }",
            "internal partial int Count { get; set; }",
            "protected partial int Count { get; set; }",
            "private partial int Count { get; set; }",
            "partial int Count { get; set; }",

            // Accessors.
            "public partial int Count { get; private set; }",
            "public partial int Count { get; protected set; }",
            "public partial int Count { get; internal set; }",
            "public partial int Count { get; protected internal set; }",
            "public partial int Count { get; private protected set; }",
            "public partial int Count { private get; set; }",
            "public partial int Count { get; }",
            "public partial bool IsOpen { get; private set; }",

            // Nullable annotations disabled where the property is declared.
            """
            #nullable disable
                public partial string Legacy { get; set; }
            #nullable restore
            """,
        };

    [Theory]
    [MemberData(nameof(Declarations))]
    public void Declaration_Wpf_IsImplementedWithoutAWarning(string declaration)
        => AssertNoWarning(GetEveryWarning<FrameworkElementGenerator>(WpfTypes, WpfInput("[DependencyProperty]", declaration)));

    /// <summary>
    /// The implementation keeps no value of its own, so it needs no 'field' keyword: C# 13 has partial properties.
    /// </summary>
    [Fact]
    public void PartialProperty_CSharp13_IsImplementedWithoutAWarning()
        => AssertNoWarning(
            GetEveryWarningWithLanguageVersion<FrameworkElementGenerator>(
                LanguageVersion.CSharp13,
                WpfTypes,
                WpfInput("[DependencyProperty(DefaultValue = 3)]", "public partial int Count { get; private set; }")));

    [Theory]
    [MemberData(nameof(Declarations))]
    public void Declaration_Avalonia_IsImplementedWithoutAWarning(
        string declaration)
        => AssertNoWarning(GetEveryWarningWithAllGenerators(withPlatformPackage: true, AvaloniaInput("[StyledProperty]", declaration)));

    [Theory]
    [InlineData("[DependencyProperty(DefaultValue = 3, PropertyChangedCallback = nameof(OnCountChanged))]", "")]
    [InlineData("[DependencyProperty(GeneratePartialHooks = true)]", "")]
    [InlineData("[DependencyProperty(IsReadOnly = true)]", "")]
    [InlineData("[DependencyProperty(GenerateDocumentation = true)]", "")]
    [InlineData("[DependencyProperty(Category = \"Layout\", Description = \"The count.\")]", "")]
    [InlineData("[DependencyProperty(AddOwnerOf = typeof(CountSource))]", "")]
    [InlineData("[DependencyProperty(Flags = FrameworkPropertyMetadataOptions.AffectsMeasure, IsAnimationProhibited = true)]", "")]
    [InlineData("[DependencyProperty(GenerateCoerceHook = true)]", "private partial int CoerceCount(int value) => value < 0 ? 0 : value;")]
    public void Options_Wpf_AreImplementedWithoutAWarning(
        string attribute,
        string otherMembers)
        => AssertNoWarning(
            GetEveryWarning<FrameworkElementGenerator>(
                WpfTypes,
                WpfInput(
                    attribute,
                    $$"""
                      public partial int Count { get; private set; }

                          private static void OnCountChanged(System.Windows.DependencyObject d, System.Windows.DependencyPropertyChangedEventArgs e)
                          {
                          }

                          {{otherMembers}}
                      """)));

    [Theory]
    [InlineData("[StyledProperty(DefaultValue = 3, PropertyChangedCallback = nameof(OnCountChanged))]")]
    [InlineData("[StyledProperty(GeneratePartialHooks = true)]")]
    [InlineData("[StyledProperty(Inherits = true, DefaultBindingMode = global::Avalonia.Data.BindingMode.TwoWay, EnableDataValidation = true)]")]
    [InlineData("[StyledProperty(GenerateDocumentation = true)]")]
    [InlineData("[StyledProperty(Category = \"Layout\", Description = \"The count.\")]")]
    public void Options_Avalonia_AreImplementedWithoutAWarning(string attribute)
        => AssertNoWarning(
            GetEveryWarningWithAllGenerators(
                withPlatformPackage: true,
                AvaloniaInput(
                    attribute,
                    """
                    public partial int Count { get; private set; }

                        private static void OnCountChanged(TestControl<T> control, global::Avalonia.AvaloniaPropertyChangedEventArgs e)
                        {
                        }
                    """)));

    [Fact]
    public void PartialProperty_Wpf_GeneratesTheIdentifierAndTheImplementation()
    {
        const string inputCode =
            """
            #nullable enable
            namespace TestNamespace;

            public partial class MyControl : UserControl
            {
                [DependencyProperty(DefaultValue = "Hello")]
                public partial string Text { get; set; }

                [DependencyProperty]
                internal partial bool IsOpen { get; private set; }
            }
            """;

        const string expectedCode =
            """
            // <auto-generated>
            #nullable enable
            using System.Windows;

            namespace TestNamespace;

            public partial class MyControl
            {
                public static readonly global::System.Windows.DependencyProperty TextProperty = global::System.Windows.DependencyProperty.Register(
                    nameof(Text),
                    typeof(string),
                    typeof(MyControl),
                    new global::System.Windows.PropertyMetadata(defaultValue: "Hello"));

                public partial string Text
                {
                    get => (string)GetValue(TextProperty);
                    set => SetValue(TextProperty, value);
                }

                internal static readonly global::System.Windows.DependencyProperty IsOpenProperty = global::System.Windows.DependencyProperty.Register(
                    nameof(IsOpen),
                    typeof(bool),
                    typeof(MyControl),
                    new global::System.Windows.PropertyMetadata(defaultValue: global::Atc.XamlToolkit.BooleanBoxes.FalseBox));

                internal partial bool IsOpen
                {
                    get => (bool)GetValue(IsOpenProperty);
                    private set => SetValue(IsOpenProperty, global::Atc.XamlToolkit.BooleanBoxes.Box(value));
                }
            }

            #nullable disable
            """;

        var generatorResult = RunGenerator<FrameworkElementGenerator>(inputCode);

        AssertGeneratorRunResultAsEqual(expectedCode, generatorResult);
    }

    [Fact]
    public void PartialProperty_WinUI_GeneratesTheIdentifierAndTheImplementation()
    {
        const string inputCode =
            """
            #nullable enable
            namespace Microsoft.UI.Xaml
            {
                public class DependencyObject
                {
                }
            }

            namespace TestNamespace
            {
                public partial class MyControl : Microsoft.UI.Xaml.DependencyObject
                {
                    [DependencyProperty(DefaultValue = 2)]
                    public partial int Count { get; protected set; }

                    [DependencyProperty]
                    public partial bool IsOpen { get; set; }
                }
            }
            """;

        var generated = Assert.Single(RunGenerator<FrameworkElementGenerator>(inputCode).GeneratorResult.GeneratedSources).SourceText.ToString();

        generated.Should().Contain("public static readonly global::Microsoft.UI.Xaml.DependencyProperty CountProperty = global::Microsoft.UI.Xaml.DependencyProperty.Register(");
        generated.Should().MatchRegex(@"public partial int Count\s*\{\s*get => \(int\)GetValue\(CountProperty\);\s*protected set => SetValue\(CountProperty, value\);\s*\}");
        generated.Should().MatchRegex(@"public partial bool IsOpen\s*\{\s*get => \(bool\)GetValue\(IsOpenProperty\);\s*set => SetValue\(IsOpenProperty, global::Atc\.XamlToolkit\.BooleanBoxes\.Box\(value\)\);\s*\}");
    }

    [Fact]
    public void PartialProperty_IsReadOnly_Wpf_WritesThroughTheKey()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class MyControl : UserControl
            {
                [DependencyProperty(IsReadOnly = true)]
                public partial int Total { get; private set; }

                [DependencyProperty(IsReadOnly = true)]
                public partial int Hits { get; }
            }
            """;

        var generated = Assert.Single(RunGenerator<FrameworkElementGenerator>(inputCode).GeneratorResult.GeneratedSources).SourceText.ToString();

        generated.Should().Contain("private static readonly global::System.Windows.DependencyPropertyKey TotalPropertyKey = global::System.Windows.DependencyProperty.RegisterReadOnly(");
        generated.Should().Contain("public static readonly global::System.Windows.DependencyProperty TotalProperty = TotalPropertyKey.DependencyProperty;");
        generated.Should().Contain("private set => SetValue(TotalPropertyKey, value);");
        generated.Should().MatchRegex(@"public partial int Hits\s*\{\s*get => \(int\)GetValue\(HitsProperty\);\s*\}");
    }

    [Fact]
    public void PartialProperty_HidingABaseIdentifier_Wpf_GetsNewOnTheIdentifier()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public class BaseControl : System.Windows.Controls.UserControl
            {
                public static readonly System.Windows.DependencyProperty TextProperty = System.Windows.DependencyProperty.Register("Text", typeof(string), typeof(BaseControl));

                public string Text { get; set; } = string.Empty;
            }

            public partial class MyControl : BaseControl
            {
                [DependencyProperty]
                public new partial string Text { get; set; }
            }
            """;

        AssertNoWarning(GetEveryWarning<FrameworkElementGenerator>(WpfTypes, "#nullable enable\r\n" + inputCode));
    }

    [Fact]
    public void PartialProperty_Avalonia_GeneratesTheIdentifierAndTheImplementation()
    {
        const string inputCode =
            """
            using Atc.XamlToolkit.Controls.Attributes;
            using Avalonia.Controls;

            namespace TestNamespace;

            public partial class MyControl : UserControl
            {
                [StyledProperty(DefaultValue = "Hello")]
                public partial string Text { get; set; }
            }
            """;

        var generated = string.Join(Environment.NewLine, GetSourcesGeneratedForAvaloniaConsumer(inputCode));

        generated.Should().Contain("public static readonly global::Avalonia.StyledProperty<string> TextProperty = global::Avalonia.AvaloniaProperty.Register<MyControl, string>(");
        generated.Should().MatchRegex(@"public partial string Text\s*\{\s*get => \(string\)GetValue\(TextProperty\)!;\s*set => SetValue\(TextProperty, value\);\s*\}");
    }

    [Fact]
    public void PartialProperty_Avalonia_KeepsItsValueInTheStyledProperty()
    {
        var assembly = EmitAndLoadForAvaloniaConsumer(
            """
            using Atc.XamlToolkit.Controls.Attributes;
            using Avalonia.Controls;

            namespace TestNamespace;

            public partial class MyControl : UserControl
            {
                [StyledProperty(DefaultValue = 7)]
                public partial int Count { get; set; }
            }
            """);

        var type = assembly.GetType("TestNamespace.MyControl", throwOnError: true)!;
        var control = (global::Avalonia.AvaloniaObject)Activator.CreateInstance(type)!;
        var countProperty = (global::Avalonia.AvaloniaProperty)type.GetField("CountProperty")!.GetValue(obj: null)!;
        var count = type.GetProperty("Count")!;

        count.GetValue(control).Should().Be(7);

        count.SetValue(control, 42);

        control.GetValue(countProperty).Should().Be(42);

        control.SetValue(countProperty, 5);

        count.GetValue(control).Should().Be(5);
    }

    [Fact]
    public void PartialProperty_AndAFieldOfTheSameName_TheFieldIsLeftOut()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class MyControl : UserControl
            {
                [DependencyProperty]
                public partial int Count { get; set; }

                [DependencyProperty]
                private int count;
            }
            """;

        var (generatorResult, diagnostics) = RunGenerator<FrameworkElementGenerator>(inputCode);

        var generated = Assert.Single(generatorResult.GeneratedSources).SourceText.ToString();
        generated.Should().Contain("public partial int Count");
        generated.Should().NotContain("public int Count");
        var diagnostic = diagnostics.Should().ContainSingle().Which;
        diagnostic.Id.Should().Be("AtcXamlToolkit0019");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture)
            .Should().Contain("the field 'count' is left out, because a partial property of that name generates it already");
    }

    [Fact]
    public void PartialProperty_AndAClassAttributeOfTheSameName_TheAttributeIsLeftOut()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            [DependencyProperty<int>("Count")]
            public partial class MyControl : UserControl
            {
                [DependencyProperty]
                public partial int Count { get; set; }
            }
            """;

        var (generatorResult, diagnostics) = RunGenerator<FrameworkElementGenerator>(inputCode);

        var generated = Assert.Single(generatorResult.GeneratedSources).SourceText.ToString();
        generated.Should().Contain("public partial int Count");
        generated.Should().NotContain("public int Count");
        var diagnostic = diagnostics.Should().ContainSingle().Which;
        diagnostic.Id.Should().Be("AtcXamlToolkit0019");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture)
            .Should().Contain("the attribute is left out, because the partial property 'Count' is declared in the class");
    }

    [Fact]
    public void PartialProperty_WithDocumentation_KeepsIt_AndDocumentsTheIdentifier()
    {
        const string inputCode =
            """
            #nullable enable
            namespace TestNamespace;

            public partial class MyControl : UserControl
            {
                /// <summary>The number of items.</summary>
                [DependencyProperty(GenerateDocumentation = true)]
                public partial int Count { get; set; }

                [DependencyProperty(GenerateDocumentation = true)]
                public partial int Total { get; set; }

                /// <summary>The size of an item.</summary>
                [DependencyProperty]
                public partial int Size { get; set; }
            }
            """;

        var generated = Assert.Single(RunGenerator<FrameworkElementGenerator>(inputCode).GeneratorResult.GeneratedSources).SourceText.ToString();

        generated.Should().Contain("/// Identifies the <see cref=\"Count\"/> dependency property.");
        generated.Should().NotContain("The number of items.");
        generated.Should().NotMatchRegex(@"/// <summary>\s*/// Gets or sets the Count\.");
        generated.Should().MatchRegex(@"Gets or sets the Total\.[\s\S]*public partial int Total");
        generated.Should().Contain("/// Identifies the <see cref=\"Size\"/> dependency property.");
        generated.Should().NotContain("The size of an item.");
        generated.Should().NotContain("Gets or sets the Size.");
    }

    private static string WpfInput(
        string attribute,
        string declaration)
        => $$"""
             #nullable enable
             namespace TestNamespace;

             public class BaseControl : System.Windows.Controls.UserControl
             {
                 public virtual string Title { get; set; } = string.Empty;

                 public string Caption { get; set; } = string.Empty;
             }

             public class CountSource : System.Windows.DependencyObject
             {
                 public static readonly System.Windows.DependencyProperty CountProperty = System.Windows.DependencyProperty.Register("Count", typeof(int), typeof(CountSource));
             }

             public partial class TestControl<T> : BaseControl
             {
                 {{attribute}}
                 {{declaration}}
             }
             """;

    private static string AvaloniaInput(
        string attribute,
        string declaration)
        => $$"""
             #nullable enable
             using Atc.XamlToolkit.Controls.Attributes;

             namespace TestNamespace;

             public class BaseControl : global::Avalonia.Controls.UserControl
             {
                 public virtual string Title { get; set; } = string.Empty;

                 public string Caption { get; set; } = string.Empty;
             }

             public partial class TestControl<T> : BaseControl
             {
                 {{attribute}}
                 {{declaration}}
             }
             """;

    private static void AssertNoWarning(IReadOnlyList<string> problems)
    {
        if (problems.Count > 0)
        {
            Assert.Fail(string.Join(Environment.NewLine, problems));
        }
    }
}