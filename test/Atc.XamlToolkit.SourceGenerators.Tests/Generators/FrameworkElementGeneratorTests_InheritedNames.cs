namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// A generated member is declared <c>new</c> when a base class has an accessible member of its name: the CLR property
/// of a field for a base class property of its name, and the <c>{Name}Property</c> identifier for a base class member
/// of the identifier's own name. A base class may have the one and not the other.
/// </summary>
public sealed class FrameworkElementGeneratorTests_InheritedNames : GeneratorTestBase
{
    private const string BaseProperty = "public int Count { get; set; }";
    private const string BaseIdentifier = "public static readonly object CountProperty = new();";
    private const string WpfIdentifier = "readonly global::System.Windows.DependencyProperty CountProperty";

    [Theory]
    [InlineData("", "[DependencyProperty] private int count;", BaseProperty, "public new int Count", "public static " + WpfIdentifier)]
    [InlineData("", "[DependencyProperty] private int count;", BaseIdentifier, "public int Count", "public static new " + WpfIdentifier)]
    [InlineData("[DependencyProperty<int>(\"Count\")]", "", BaseProperty, "public new int Count", "public static " + WpfIdentifier)]
    [InlineData("[DependencyProperty<int>(\"Count\")]", "", BaseIdentifier, "public int Count", "public static new " + WpfIdentifier)]
    public void Wpf_OnlyTheMemberWhoseNameABaseClassHas_IsDeclaredNew(
        string classAttribute,
        string member,
        string baseMember,
        string expectedProperty,
        string expectedIdentifier)
    {
        var inputCode =
            $$"""
              using Atc.XamlToolkit.Controls.Attributes;

              namespace TestNamespace;

              public class ControlBase : System.Windows.Controls.UserControl
              {
                  {{baseMember}}
              }

              {{classAttribute}}
              public partial class TestControl : ControlBase
              {
                  {{member}}
              }
              """;

        var (generatorResult, _) = RunGenerator<FrameworkElementGenerator>(FrameworkElementGeneratorTests_PartialProperty.WpfTypes, inputCode);
        var generatedCode = string.Concat(generatorResult.GeneratedSources.Select(x => x.SourceText.ToString())).ReplaceLineEndings("\n");

        // The marker field is never read; the compiler's warning about it is suppressed in a build.
        Assert.DoesNotContain(
            GetEveryWarning<FrameworkElementGenerator>(FrameworkElementGeneratorTests_PartialProperty.WpfTypes, inputCode),
            x => (x.StartsWith("Warning", StringComparison.Ordinal) || x.StartsWith("Error", StringComparison.Ordinal)) &&
                 !x.Contains("CS0169", StringComparison.Ordinal));
        Assert.Contains(expectedProperty + "\n", generatedCode, StringComparison.Ordinal);
        Assert.Contains(expectedIdentifier + " = ", generatedCode, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(BaseProperty, "public static readonly global::Avalonia.AvaloniaProperty CountProperty")]
    [InlineData(BaseIdentifier, "public static new readonly global::Avalonia.AvaloniaProperty CountProperty")]
    public void Avalonia_AttachedPropertyIdentifier_IsDeclaredNewOnlyOverABaseClassIdentifier(
        string baseMember,
        string expectedIdentifier)
    {
        var inputCode =
            $$"""
              using Atc.XamlToolkit.Controls.Attributes;
              using Avalonia.Controls;

              namespace TestNamespace;

              public class ControlBase : Control
              {
                  {{baseMember}}
              }

              public partial class TestControl : ControlBase
              {
                  [AttachedProperty]
                  private static int count;
              }
              """;

        // The marker field is never read; the compiler's warning about it is suppressed in a build.
        Assert.DoesNotContain(
            GetEveryWarningWithAllGenerators(withPlatformPackage: true, inputCode),
            x => (x.StartsWith("Warning", StringComparison.Ordinal) || x.StartsWith("Error", StringComparison.Ordinal)) &&
                 !x.Contains("CS0169", StringComparison.Ordinal));
        Assert.Contains(
            expectedIdentifier,
            string.Concat(GetSourcesGeneratedForAvaloniaConsumer(inputCode)),
            StringComparison.Ordinal);
    }

    /// <summary>
    /// An internal member of a base class in another assembly is not accessible, so nothing hides it. (A compilation
    /// does not import the internal members of a referenced assembly that gives it no access.)
    /// </summary>
    [Fact]
    public void InternalMembersOfABaseClassInAnotherAssembly_AreNotHidden()
    {
        var reference = CreateAssemblyReference(
            """
            namespace Library;

            public class ControlBase : Avalonia.Controls.Control
            {
                internal static readonly object LevelProperty = new();

                internal static readonly object SelectedIndexProperty = new();

                internal int Level { get; set; }

                internal int SelectedIndex { get; set; }
            }
            """);

        var problems = CompileWithReferencedAssembly<FrameworkElementGenerator>(
            reference,
            """
            using Atc.XamlToolkit.Controls.Attributes;

            namespace TestNamespace;

            public partial class TestControl : Library.ControlBase
            {
                [StyledProperty]
                private int level;

                [DirectProperty]
                private int selectedIndex;
            }
            """);

        Assert.Empty(problems);
    }
}