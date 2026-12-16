namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// A <c>DefaultValue</c> that names a <c>PropertyDefaultValueConstants</c> constant the property
/// type does not have, such as <c>NaN</c> on a <c>uint</c>, is reported where it is written.
/// </summary>
public sealed class FrameworkElementGeneratorTests_DefaultValueConstants : GeneratorTestBase
{
    private const string Head = "using Atc.XamlToolkit;\r\nusing Atc.XamlToolkit.Controls.Attributes;\r\n\r\nnamespace Contoso.App;\r\n\r\n";

    [Theory]
    [InlineData("public partial class MyControl : global::Avalonia.Controls.UserControl { [StyledProperty(DefaultValue = PropertyDefaultValueConstants.NaN)] private uint count; }", "PropertyDefaultValueConstants.NaN")]
    [InlineData("public partial class MyControl : global::Avalonia.Controls.UserControl { [StyledProperty(DefaultValue = PropertyDefaultValueConstants.Pi)] private ulong count; }", "PropertyDefaultValueConstants.Pi")]
    [InlineData("public partial class MyControl : global::Avalonia.Controls.UserControl { [StyledProperty(DefaultValue = PropertyDefaultValueConstants.NaN)] private int count; }", "PropertyDefaultValueConstants.NaN")]
    [InlineData("public partial class MyControl : global::Avalonia.Controls.UserControl { [StyledProperty(DefaultValue = PropertyDefaultValueConstants.NaN)] private int? count; }", "PropertyDefaultValueConstants.NaN")]
    [InlineData("public partial class MyControl : global::Avalonia.Controls.UserControl { [StyledProperty(DefaultValue = PropertyDefaultValueConstants.Epsilon)] private decimal amount; }", "PropertyDefaultValueConstants.Epsilon")]
    [InlineData("public partial class MyControl : global::Avalonia.Controls.UserControl { [StyledProperty(DefaultValue = PropertyDefaultValueConstants.Zero)] private double width; }", "PropertyDefaultValueConstants.Zero")]
    [InlineData("public partial class MyControl : global::Avalonia.Controls.UserControl { [StyledProperty(DefaultValue = \"NaN\")] private byte count; }", "\"NaN\"")]
    [InlineData("[StyledProperty<uint>(\"Count\", DefaultValue = PropertyDefaultValueConstants.NaN)] public partial class MyControl : global::Avalonia.Controls.UserControl { }", "PropertyDefaultValueConstants.NaN")]
    public void ConstantTheTypeDoesNotHave_IsReportedAtTheDefaultValue(
        string declarations,
        string expectedLocatedText)
    {
        // Arrange
        var inputCode = Head + declarations;

        // Act
        var diagnostics = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode);

        // Assert
        var diagnostic = diagnostics
            .Should()
            .ContainSingle(x => x.Id == "AtcXamlToolkit0028")
            .Subject;

        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.Location.Kind.Should().Be(LocationKind.SourceFile);
        inputCode.Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length).Should().Be(expectedLocatedText);
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().StartWith("DefaultValue '");
    }

    [Theory]
    [InlineData("[StyledProperty(DefaultValue = PropertyDefaultValueConstants.NaN)] private double width;")]
    [InlineData("[StyledProperty(DefaultValue = PropertyDefaultValueConstants.Tau)] private float angle;")]
    [InlineData("[StyledProperty(DefaultValue = PropertyDefaultValueConstants.MaxValue)] private uint count;")]
    [InlineData("[StyledProperty(DefaultValue = PropertyDefaultValueConstants.MinValue)] private short count;")]
    [InlineData("[StyledProperty(DefaultValue = PropertyDefaultValueConstants.MaxValue)] private byte count;")]
    [InlineData("[StyledProperty(DefaultValue = PropertyDefaultValueConstants.MinValue)] private sbyte count;")]
    [InlineData("[StyledProperty(DefaultValue = PropertyDefaultValueConstants.MaxValue)] private ushort count;")]
    [InlineData("[StyledProperty(DefaultValue = PropertyDefaultValueConstants.MaxValue)] private long count;")]
    [InlineData("[StyledProperty(DefaultValue = PropertyDefaultValueConstants.MaxValue)] private ulong count;")]
    [InlineData("[StyledProperty(DefaultValue = PropertyDefaultValueConstants.MinValue)] private nint count;")]
    [InlineData("[StyledProperty(DefaultValue = PropertyDefaultValueConstants.MaxValue)] private nuint count;")]
    [InlineData("[StyledProperty(DefaultValue = PropertyDefaultValueConstants.MaxValue)] private int? count;")]
    [InlineData("[StyledProperty(DefaultValue = PropertyDefaultValueConstants.One)] private decimal amount;")]
    [InlineData("[StyledProperty(DefaultValue = PropertyDefaultValueConstants.NaN)] private string title;")]
    [InlineData("[StyledProperty(DefaultValue = 42)] private int count;")]
    public void ConstantTheTypeHas_IsNotReportedAndCompiles(string field)
    {
        // Arrange
        var inputCode = Head + "public partial class MyControl : global::Avalonia.Controls.UserControl { " + field + " }";

        // Act
        var ids = GetGeneratorDiagnosticIdsForAvaloniaConsumer(inputCode);

        // Assert
        ids.Should().NotContain("AtcXamlToolkit0028");
        AssertCompilesWithAllGenerators(inputCode);
    }

    /// <summary>
    /// The generated code takes the default of the type instead, so the error above is the only one.
    /// </summary>
    [Fact]
    public void ConstantTheTypeDoesNotHave_GeneratesCodeThatCompiles()
    {
        // Arrange
        var inputCode = Head + "public partial class MyControl : global::Avalonia.Controls.UserControl { [StyledProperty(DefaultValue = PropertyDefaultValueConstants.NaN)] private uint count; }";

        // Act
        var problems = CompileWithAllGenerators(inputCode);

        // Assert
        problems.Should().NotContain(x => x.Contains("CS0117", StringComparison.Ordinal) || x.Contains("CS0103", StringComparison.Ordinal));
    }
}