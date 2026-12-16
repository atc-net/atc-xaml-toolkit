namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// Framework-element inputs whose generated code did not compile on one platform or another.
/// </summary>
public sealed class FrameworkElementGeneratorTests_InputsThatDidNotCompile : GeneratorTestBase
{
    private const string WpfHead = "namespace Contoso.App;\r\n\r\n";

    private const string AvaloniaHead = "using Atc.XamlToolkit.Controls.Attributes;\r\n\r\nnamespace Contoso.App;\r\n\r\n";

    /// <summary>
    /// The WinUI types the generated code is written for, declared here because the test
    /// project does not reference WinUI.
    /// </summary>
    private const string WinUITypes =
        """
        namespace Microsoft.UI.Xaml
        {
            public class DependencyObject
            {
            }
        }

        namespace Microsoft.UI.Xaml.Media
        {
            public class Brush
            {
            }
        }

        namespace Windows.UI
        {
            public struct Color
            {
            }
        }

        namespace Windows.UI.Text
        {
            public struct FontWeight
            {
            }

            public enum FontStyle
            {
                Normal,
            }

            public enum FontStretch
            {
                Normal,
            }
        }

        """;

    private static string GenerateWinUI(string members)
        => GenerateFrameworkElementCode(
            WinUITypes +
            "namespace Contoso.App\r\n{\r\n    public partial class MyControl : Microsoft.UI.Xaml.DependencyObject\r\n    {\r\n        " +
            members +
            "\r\n    }\r\n}");

    private static string GenerateFrameworkElementCode(string inputCode)
        => Assert.Single(RunGenerator<FrameworkElementGenerator>(inputCode).GeneratorResult.GeneratedSources)
            .SourceText
            .ToString();

    /// <summary>
    /// Avalonia's FontWeight, FontStyle and FontStretch are enums: there is no FontWeights class.
    /// </summary>
    /// <param name="member">The styled property of the Avalonia control, of a type with a platform default value.</param>
    [Theory]
    [InlineData("[StyledProperty] private global::Avalonia.Media.FontWeight weight;")]
    [InlineData("[StyledProperty] private global::Avalonia.Media.FontStyle style;")]
    [InlineData("[StyledProperty] private global::Avalonia.Media.FontStretch stretch;")]
    [InlineData("[StyledProperty(GeneratePartialHooks = true)] private global::Avalonia.Media.Color tint;")]
    [InlineData("[StyledProperty(DefaultValue = \"Red\")] private global::Avalonia.Media.SolidColorBrush? fill;")]
    public void PlatformDefaultValue_Avalonia_Compiles(string member)
        => AssertCompilesWithAllGenerators(
            AvaloniaHead + "public partial class MyControl : global::Avalonia.Controls.UserControl\r\n{\r\n    " + member + "\r\n}");

    /// <summary>
    /// On WinUI, Colors and FontWeights are in Microsoft.UI and Microsoft.UI.Text, not in the
    /// namespaces of Color and FontWeight; FontStyle and FontStretch are enums.
    /// </summary>
    /// <param name="member">The dependency property of the WinUI control.</param>
    /// <param name="expectedDefaultValue">The default value the generated code registers, with its namespace.</param>
    [Theory]
    [InlineData("[DependencyProperty] private Windows.UI.Color tint;", "global::Microsoft.UI.Colors.Transparent")]
    [InlineData("[DependencyProperty(GeneratePartialHooks = true)] private Windows.UI.Color tint;", "global::Microsoft.UI.Colors.Transparent")]
    [InlineData("[DependencyProperty(DefaultValue = \"Red\")] private Windows.UI.Color tint;", "global::Microsoft.UI.Colors.Red")]
    [InlineData("[DependencyProperty(DefaultValue = \"Red\")] private Microsoft.UI.Xaml.Media.Brush? fill;", "new SolidColorBrush(global::Microsoft.UI.Colors.Red)")]
    [InlineData("[DependencyProperty] private Windows.UI.Text.FontWeight weight;", "global::Microsoft.UI.Text.FontWeights.Normal")]
    [InlineData("[DependencyProperty] private Windows.UI.Text.FontStyle style;", "global::Windows.UI.Text.FontStyle.Normal")]
    [InlineData("[DependencyProperty] private Windows.UI.Text.FontStretch stretch;", "global::Windows.UI.Text.FontStretch.Normal")]
    public void PlatformDefaultValue_WinUI_IsWrittenWithItsNamespace(
        string member,
        string expectedDefaultValue)
        => GenerateWinUI(member)
            .Should()
            .Contain(expectedDefaultValue);

    /// <summary>
    /// BooleanBoxes.Box takes a bool or a bool?, not an array of them.
    /// </summary>
    /// <param name="declarations">The WPF class with a property of type <c>bool[]</c> or <c>bool?</c>.</param>
    /// <param name="expectedSetter">The setter the generated code has for the property.</param>
    [Theory]
    [InlineData("public partial class MyControl { [DependencyProperty] private bool[] flags; }", "set => SetValue(FlagsProperty, value);")]
    [InlineData("public static partial class MyHelper { [AttachedProperty] private static bool[] flags; }", "=> element?.SetValue(FlagsProperty, value);")]
    [InlineData("public partial class MyControl { [DependencyProperty] private bool? flag; }", "set => SetValue(FlagProperty, global::Atc.XamlToolkit.BooleanBoxes.Box(value));")]
    public void BooleanArray_Wpf_IsNotBoxedAsABoolean(
        string declarations,
        string expectedSetter)
        => GenerateFrameworkElementCode(WpfHead + declarations)
            .Should()
            .Contain(expectedSetter);

    /// <summary>
    /// typeof cannot be used on dynamic: a dynamic property is registered as an object.
    /// </summary>
    /// <param name="declarations">The WPF class with a dynamic dependency or attached property.</param>
    [Theory]
    [InlineData("public partial class MyControl { [DependencyProperty] private dynamic data; }")]
    [InlineData("public partial class MyControl { [DependencyProperty] private dynamic? data; }")]
    [InlineData("public static partial class MyHelper { [AttachedProperty] private static dynamic data; }")]
    public void Dynamic_Wpf_IsRegisteredAsAnObject(string declarations)
    {
        var generated = GenerateFrameworkElementCode(WpfHead + declarations);

        generated.Should().Contain("typeof(object),");
        generated.Should().NotContain("typeof(dynamic");
    }

    [Theory]
    [InlineData("public partial class MyControl : global::Avalonia.Controls.UserControl { [StyledProperty] private dynamic data; }")]
    [InlineData("public partial class MyControl : global::Avalonia.Controls.UserControl { [StyledProperty] private bool[] flags; }")]
    [InlineData("public partial class MyControl : global::Avalonia.Controls.UserControl { [StyledProperty(DefaultValue = typeof(string))] private global::System.Type kind; }")]
    [InlineData("public partial class MyControl : global::Avalonia.Controls.UserControl { [StyledProperty(DefaultValue = typeof(string))] private object? kind; }")]
    [InlineData("public partial class MyControl : global::Avalonia.Controls.UserControl { [StyledProperty(DefaultValue = typeof(global::System.Collections.Generic.List<>))] private global::System.Type kind; }")]
    [InlineData("public partial class MyControl : global::Avalonia.Controls.UserControl { [StyledProperty(DefaultValue = typeof(MyControl))] private global::System.Type kind; }")]
    [InlineData("public partial class MyHelper : global::Avalonia.AvaloniaObject { [AttachedProperty(DefaultValue = typeof(string))] private static global::System.Type kind; }")]
    public void TypeOfDefaultValueDynamicAndBooleanArray_Avalonia_Compile(
        string declarations)
        => AssertCompilesWithAllGenerators(AvaloniaHead + declarations);

    /// <summary>
    /// A class can only have one static constructor: with one of its own, the handlers are
    /// subscribed by static field initializers, which run before it.
    /// </summary>
    /// <param name="members">The members of the Avalonia control: its static constructor and the styled properties with a handler.</param>
    [Theory]
    [InlineData("static MyControl() { } [StyledProperty(PropertyChangedCallback = nameof(OnCountChanged))] private int count; private static void OnCountChanged(global::Avalonia.AvaloniaObject d, global::Avalonia.AvaloniaPropertyChangedEventArgs e) { }")]
    [InlineData("static MyControl() { } [StyledProperty(GeneratePartialHooks = true)] private int count;")]
    [InlineData("static MyControl() { } [StyledProperty(GeneratePartialHooks = true)] private int count; [StyledProperty(GeneratePartialHooks = true)] private string? title;")]
    public void StyledPropertyWithAHandler_InAClassWithItsOwnStaticConstructor_Avalonia_Compiles(
        string members)
        => AssertCompilesWithAllGenerators(
            AvaloniaHead + "public partial class MyControl : global::Avalonia.Controls.UserControl\r\n{\r\n    " + members + "\r\n}");

    [Fact]
    public void StyledPropertyWithACallback_InAClassWithItsOwnStaticConstructor_Avalonia_IsSubscribedByAFieldInitializer()
    {
        var generated = GeneratedAvaloniaControl("static MyControl() { } [StyledProperty(PropertyChangedCallback = nameof(OnCountChanged))] private int count; private static void OnCountChanged(global::Avalonia.AvaloniaObject d, global::Avalonia.AvaloniaPropertyChangedEventArgs e) { }");

        generated.Should().Contain("private static readonly global::System.IDisposable countPropertyChangedSubscription = CountProperty.Changed.AddClassHandler<MyControl>(OnCountChanged);");
        generated.Should().NotContain("static MyControl()");
    }

    [Fact]
    public void StyledPropertyWithACallback_InAClassWithoutAStaticConstructor_Avalonia_IsSubscribedInAStaticConstructor()
    {
        var generated = GeneratedAvaloniaControl("[StyledProperty(PropertyChangedCallback = nameof(OnCountChanged))] private int count; private static void OnCountChanged(global::Avalonia.AvaloniaObject d, global::Avalonia.AvaloniaPropertyChangedEventArgs e) { }");

        generated.Should().Contain("static MyControl()");
        generated.Should().Contain("CountProperty.Changed.AddClassHandler<MyControl>(OnCountChanged);");
        generated.Should().NotContain("PropertyChangedSubscription");
    }

    /// <summary>
    /// On Avalonia a static field keeps the subscription of a changed handler; a member of the
    /// class, or of a base class, with its name must not make the generated code fail to compile.
    /// </summary>
    [Fact]
    public void StyledPropertyWithACallback_InAClassWithAMemberNamedLikeTheSubscriptionField_Avalonia_TakesAnotherName()
    {
        var generated = GeneratedAvaloniaControl("static MyControl() { } private int countPropertyChangedSubscription; [StyledProperty(PropertyChangedCallback = nameof(OnCountChanged))] private int count; private static void OnCountChanged(global::Avalonia.AvaloniaObject d, global::Avalonia.AvaloniaPropertyChangedEventArgs e) { }");

        generated.Should().Contain("private static readonly global::System.IDisposable countPropertyChangedSubscription2 = CountProperty.Changed.AddClassHandler<MyControl>(OnCountChanged);");
    }

    [Theory]
    [InlineData("public partial class MyControl : global::Avalonia.Controls.UserControl\r\n{\r\n    static MyControl() { }\r\n    private int countPropertyChangedSubscription;\r\n    private static string countPropertyChangedSubscription2 => \"\";\r\n    [StyledProperty(PropertyChangedCallback = nameof(OnCountChanged))] private int count;\r\n    private static void OnCountChanged(global::Avalonia.AvaloniaObject d, global::Avalonia.AvaloniaPropertyChangedEventArgs e) { }\r\n}")]
    [InlineData("public class ControlBase : global::Avalonia.Controls.UserControl\r\n{\r\n    protected int countPropertyChangedSubscription;\r\n}\r\n\r\npublic partial class MyControl : ControlBase\r\n{\r\n    static MyControl() { }\r\n    [StyledProperty(PropertyChangedCallback = nameof(OnCountChanged))] private int count;\r\n    private static void OnCountChanged(global::Avalonia.AvaloniaObject d, global::Avalonia.AvaloniaPropertyChangedEventArgs e) { }\r\n}")]
    [InlineData("public partial class DragBehavior : global::Avalonia.AvaloniaObject\r\n{\r\n    private static int isDraggablePropertyChangedSubscription;\r\n    [AttachedProperty(PropertyChangedCallback = nameof(OnIsDraggableChanged))] private static bool isDraggable;\r\n    private static void OnIsDraggableChanged(global::Avalonia.AvaloniaObject d, global::Avalonia.AvaloniaPropertyChangedEventArgs e) { }\r\n}")]
    public void PropertyWithACallback_NextToAMemberNamedLikeTheSubscriptionField_Avalonia_Compiles(
        string declarations)
        => AssertCompilesWithAllGenerators(AvaloniaHead + declarations);

    private static string GeneratedAvaloniaControl(string members)
        => GetSourcesGeneratedForAvaloniaConsumer(
                AvaloniaHead + "public partial class MyControl : global::Avalonia.Controls.UserControl\r\n{\r\n    " + members + "\r\n}")
            .Single(x => x.Contains("CountProperty", StringComparison.Ordinal));
}