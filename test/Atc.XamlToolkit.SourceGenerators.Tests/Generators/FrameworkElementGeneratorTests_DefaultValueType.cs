namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// WPF checks the default value when it registers a property: the value, as boxed, must be an instance of the
/// property type, or WPF throws and the class cannot be used. A default value the generated code writes as another
/// type is reported where it is written, as AtcXamlToolkit0040.
/// </summary>
public sealed class FrameworkElementGeneratorTests_DefaultValueType : GeneratorTestBase
{
    private const string DiagnosticId = "AtcXamlToolkit0040";

    private const string MediaTypes =
        """
        namespace System.Windows.Media
        {
            public class Brush
            {
            }

            public class SolidColorBrush : Brush
            {
            }

            public static class Brushes
            {
                public static SolidColorBrush Red => new SolidColorBrush();
            }
        }
        """;

    [Theory]
    [InlineData("[DependencyProperty(DefaultValue = 1)] private Shade shade;", "1", "int", "Shade")]
    [InlineData("[DependencyProperty(DefaultValue = 0)] private Shade shade;", "0", "int", "Shade")]
    [InlineData("[DependencyProperty(DefaultValue = \"1\")] private Shade shade;", "\"1\"", "int", "Shade")]
    [InlineData("[DependencyProperty(DefaultValue = 1)] private Margin margin;", "1", "int", "Margin")]
    [InlineData("[DependencyProperty(DefaultValue = 1)] private bool isOpen;", "1", "int", "bool")]
    [InlineData("[DependencyProperty(DefaultValue = 1.5)] private int count;", "1.5", "double", "int")]
    [InlineData("[DependencyProperty(DefaultValueExpression = \"5\")] private double width;", "\"5\"", "int", "double")]
    [InlineData("[DependencyProperty(DefaultValueExpression = \"1L\")] private int? count;", "\"1L\"", "long", "int?")]
    [InlineData("[DependencyProperty(DefaultValueExpression = \"\\\"Red\\\"\")] private Brush background;", "\"\\\"Red\\\"\"", "string", "Brush")]
    [InlineData("[DependencyProperty(DefaultValueExpression = \"new object()\")] private Brush background;", "\"new object()\"", "object", "Brush")]
    [InlineData("[DependencyProperty(DefaultValue = \"1;2\")] private IReadOnlyList<int> numbers;", "\"1;2\"", "List<string>", "IReadOnlyList<int>")]
    public void DefaultValueOfAnotherType_IsReportedWhereItIsWritten(
        string member,
        string expectedLocatedText,
        string expectedValueType,
        string expectedPropertyType)
    {
        var inputCode = CreateInput("public partial class TestControl : UserControl { " + member + " }");

        var diagnostic = Assert.Single(GetDiagnostics(inputCode), x => x.Id == DiagnosticId);

        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Equal(expectedLocatedText, GetLocatedText(diagnostic));
        var message = diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture);
        Assert.Contains($"is written as a value of type '{expectedValueType}', not '{expectedPropertyType}'", message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("[DependencyProperty<Shade>(\"Shade\", DefaultValue = 1)] public partial class TestControl : UserControl { }")]
    [InlineData("[AttachedProperty<Shade>(\"Shade\", DefaultValue = 1)] public static partial class TestHelper { }")]
    [InlineData("public static partial class TestHelper { [AttachedProperty(DefaultValue = 1)] private static Shade shade; }")]
    public void DefaultValueOfAnotherType_OnAClassAttributeOrAnAttachedProperty_IsReported(
        string declaration)
    {
        var inputCode = CreateInput(declaration);

        var diagnostic = Assert.Single(GetDiagnostics(inputCode), x => x.Id == DiagnosticId);

        Assert.Equal("1", GetLocatedText(diagnostic));
    }

    [Theory]
    [InlineData("[DependencyProperty(DefaultValue = 5)] private double width;")]
    [InlineData("[DependencyProperty(DefaultValue = 5)] private float width;")]
    [InlineData("[DependencyProperty(DefaultValue = 5)] private decimal amount;")]
    [InlineData("[DependencyProperty(DefaultValue = 5)] private long count;")]
    [InlineData("[DependencyProperty(DefaultValue = 5)] private long? count;")]
    [InlineData("[DependencyProperty(DefaultValue = 5)] private uint count;")]
    [InlineData("[DependencyProperty(DefaultValue = 5)] private ulong count;")]
    [InlineData("[DependencyProperty(DefaultValue = 5)] private byte count;")]
    [InlineData("[DependencyProperty(DefaultValue = 5)] private sbyte count;")]
    [InlineData("[DependencyProperty(DefaultValue = 5)] private short count;")]
    [InlineData("[DependencyProperty(DefaultValue = 5)] private ushort count;")]
    [InlineData("[DependencyProperty(DefaultValue = 5)] private nint count;")]
    [InlineData("[DependencyProperty(DefaultValue = 5)] private int count;")]
    [InlineData("[DependencyProperty(DefaultValue = 5)] private int? count;")]
    [InlineData("[DependencyProperty(DefaultValue = 5)] private object value;")]
    [InlineData("[DependencyProperty(DefaultValue = 5)] private IComparable value;")]
    [InlineData("[DependencyProperty(DefaultValue = 5)] private string title;")]
    [InlineData("[DependencyProperty(DefaultValue = 'a')] private char letter;")]
    [InlineData("[DependencyProperty(DefaultValue = true)] private bool isOpen;")]
    [InlineData("[DependencyProperty(DefaultValue = false)] private bool? isOpen;")]
    [InlineData("[DependencyProperty(DefaultValue = Shade.Dark)] private Shade shade;")]
    [InlineData("[DependencyProperty(DefaultValue = null)] private string title;")]
    [InlineData("[DependencyProperty(DefaultValue = \"a;b\")] private IReadOnlyList<string> names;")]
    [InlineData("[DependencyProperty(DefaultValueExpression = \"Brushes.Red\")] private Brush background;")]
    [InlineData("[DependencyProperty(DefaultValueExpression = \"new SolidColorBrush()\")] private Brush background;")]
    [InlineData("[DependencyProperty(DefaultValueExpression = \"null\")] private Brush background;")]
    [InlineData("[DependencyProperty(DefaultValueExpression = \"DefaultMargin\")] private Margin margin;")]
    [InlineData("[DependencyProperty(DefaultValueExpression = \"Missing.Value\")] private Margin margin;")]
    [InlineData("[DependencyProperty(DefaultValueExpression = \"(Brush)Brushes.Red\")] private SolidColorBrush background;")]
    public void DefaultValueThePropertyCanHold_OrOfATypeNotKnown_IsNotReported(
        string member)
    {
        var inputCode = CreateInput(
            "public partial class TestControl : UserControl { private static readonly Margin DefaultMargin = new(); " + member + " }");

        Assert.DoesNotContain(GetDiagnostics(inputCode), x => x.Id == DiagnosticId);
    }

    /// <summary>
    /// The generated code is inside the class. An attribute on the class sees the members of the class too, so a
    /// static member of the class is found where the attribute is.
    /// </summary>
    [Fact]
    public void DefaultValueExpression_NamingAStaticMemberOfTheClass_OnAClassAttribute_IsNotReported()
    {
        var inputCode = CreateInput(
            "[DependencyProperty<Margin>(\"Margin\", DefaultValueExpression = \"DefaultMargin\")] public partial class TestControl : UserControl { private static readonly Margin DefaultMargin = new(); }");

        Assert.DoesNotContain(GetDiagnostics(inputCode), x => x.Id == DiagnosticId);
    }

    [Fact]
    public void DefaultValueExpression_NamingAStaticMemberOfAnotherType_OnAClassAttribute_IsReported()
    {
        var inputCode = CreateInput(
            "[DependencyProperty<Shade>(\"Shade\", DefaultValueExpression = \"DefaultShadeNumber\")] public partial class TestControl : UserControl { private const int DefaultShadeNumber = 1; }");

        var diagnostic = Assert.Single(GetDiagnostics(inputCode), x => x.Id == DiagnosticId);

        Assert.Equal("\"DefaultShadeNumber\"", GetLocatedText(diagnostic));
    }

    [Fact]
    public void DefaultValueOfTheTypeParameter_IsNotReported()
    {
        var inputCode = CreateInput("public partial class TestControl<T> : UserControl { [DependencyProperty(DefaultValue = 1)] private T value; }");

        Assert.DoesNotContain(GetDiagnostics(inputCode), x => x.Id == DiagnosticId);
    }

    /// <summary>
    /// The generated code takes the default of the type for a constant the type does not have, so only that is reported.
    /// </summary>
    [Fact]
    public void ConstantTheTypeDoesNotHave_IsReportedAsThatOnly()
    {
        var inputCode = CreateInput("public partial class TestControl : UserControl { [DependencyProperty(DefaultValue = PropertyDefaultValueConstants.NaN)] private uint count; }");

        var ids = GetDiagnostics(inputCode).Select(x => x.Id).ToList();

        Assert.Contains("AtcXamlToolkit0028", ids, StringComparer.Ordinal);
        Assert.DoesNotContain(DiagnosticId, ids, StringComparer.Ordinal);
    }

    /// <summary>
    /// Avalonia's registration takes a value of the property type, so the compiler converts it or reports it.
    /// </summary>
    [Fact]
    public void OnAvalonia_IsNotReported()
    {
        const string inputCode =
            """
            using Atc.XamlToolkit.Controls.Attributes;

            namespace TestNamespace;

            public enum Shade
            {
                None,
                Dark,
            }

            public partial class TestControl : global::Avalonia.Controls.Control
            {
                [StyledProperty(DefaultValue = 5)]
                private double width;

                [StyledProperty(DefaultValue = 0)]
                private Shade shade;
            }
            """;

        Assert.DoesNotContain(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode), x => x.Id == DiagnosticId);
    }

    /// <summary>
    /// The generator fits a DefaultValue to the type where it can; one it cannot fit can be a DefaultValueExpression.
    /// </summary>
    /// <param name="member">The attributed field.</param>
    /// <param name="expectedMessage">The message.</param>
    [Theory]
    [InlineData(
        "[DependencyProperty(DefaultValue = 1)] private Shade shade;",
        "DefaultValue = 1 on 'shade' is written as a value of type 'int', not 'Shade'. WPF throws when it registers the property, so the class fails the first time it is used. Give a value of type 'Shade', or a DefaultValueExpression of that type.")]
    [InlineData(
        "[DependencyProperty(DefaultValueExpression = \"5\")] private double width;",
        "DefaultValueExpression = \"5\" on 'width' is written as a value of type 'int', not 'double'. WPF throws when it registers the property, so the class fails the first time it is used. Give a value of type 'double'.")]
    public void Message_NamesTheOptionTheMemberAndBothTypes(
        string member,
        string expectedMessage)
    {
        var inputCode = CreateInput("public partial class TestControl : UserControl { " + member + " }");

        var diagnostic = Assert.Single(GetDiagnostics(inputCode), x => x.Id == DiagnosticId);

        Assert.Equal(expectedMessage, diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture));
    }

    private static string CreateInput(string declarations)
        => $$"""
             using System;
             using System.Collections.Generic;
             using System.Windows.Controls;
             using System.Windows.Media;
             using Atc.XamlToolkit;
             using Atc.XamlToolkit.Controls.Attributes;

             namespace TestNamespace;

             public enum Shade
             {
                 None,
                 Dark,
             }

             public struct Margin
             {
                 public int Value;
             }

             {{declarations}}
             """;

    private static IReadOnlyList<Diagnostic> GetDiagnostics(string inputCode)
        => RunGenerator<FrameworkElementGenerator>(FrameworkElementGeneratorTests_PartialProperty.WpfTypes, MediaTypes, inputCode)
            .GeneratorResult
            .Diagnostics;

    private static string GetLocatedText(Diagnostic diagnostic)
        => diagnostic.Location.SourceTree!.ToString().Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length);
}