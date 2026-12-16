namespace Atc.XamlToolkit.SourceGenerators.Tests.Analyzers;

/// <summary>
/// <c>AtcXamlToolkit0033</c> for the field of a <c>[DirectProperty]</c>: the field is the value of the property, and its
/// generated setter tells Avalonia's property system with <c>SetAndRaise</c>, which a write of the field skips.
/// </summary>
public sealed class ObservablePropertyFieldWriteAnalyzerTests_DirectProperty : GeneratorTestBase
{
    [Theory]
    [InlineData("public void Select(int index) => selectedIndex = index;", "SelectedIndex")]
    [InlineData("public void Select(int index) => this.selectedIndex = index;", "SelectedIndex")]
    [InlineData("public void Next() => selectedIndex++;", "SelectedIndex")]
    [InlineData("public void Next() => selectedIndex += 2;", "SelectedIndex")]
    [InlineData("public void Rename() => title ??= \"x\";", "Title")]
    [InlineData("public void Next() => global::System.Threading.Interlocked.Increment(ref selectedIndex);", null)]
    [InlineData("public void Parse(string text) => int.TryParse(text, out selectedIndex);", null)]
    public async Task Write_OutsideAConstructor_IsReported_AndNamesThePropertyWhereItCanTakeTheWrite(
        string members,
        string? expectedPropertyToSet)
    {
        var (diagnostics, errors) = await RunAnalyzerAfterGeneratorsForAvaloniaConsumerAsync<ObservablePropertyFieldWriteAnalyzer>(Picker(members));

        errors.Should().BeEmpty();
        var diagnostic = diagnostics.Should().ContainSingle().Which;
        diagnostic.Id.Should().Be("AtcXamlToolkit0033");
        diagnostic.Properties.GetValueOrDefault(ObservablePropertyFieldWriteAnalyzer.PropertyToSetKey).Should().Be(expectedPropertyToSet);
    }

    [Fact]
    public async Task Write_OfADeconstruction_IsReportedForEachField()
    {
        var (diagnostics, errors) = await RunAnalyzerAfterGeneratorsForAvaloniaConsumerAsync<ObservablePropertyFieldWriteAnalyzer>(
            Picker("public void Set() => (selectedIndex, title) = (1, \"x\");"));

        errors.Should().BeEmpty();
        diagnostics
            .Select(x => x.Properties.GetValueOrDefault(ObservablePropertyFieldWriteAnalyzer.PropertyToSetKey))
            .Should().Equal("SelectedIndex", "Title");
    }

    [Fact]
    public async Task Write_HasAMessageThatNamesTheDirectProperty()
    {
        var (diagnostics, _) = await RunAnalyzerAfterGeneratorsForAvaloniaConsumerAsync<ObservablePropertyFieldWriteAnalyzer>(
            Picker("public void Reset() => selectedIndex = -1;"));

        var diagnostic = diagnostics.Should().ContainSingle().Which;
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Warning);
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture)
            .Should().Be("Writing the field 'selectedIndex' skips the setter of the [DirectProperty] 'SelectedIndex': SetAndRaise is not called, so PropertyChanged is not raised, and bindings and the change callback do not see the new value. Set 'SelectedIndex' instead.");
    }

    [Theory]
    [InlineData("public Picker() { selectedIndex = 0; }")]
    [InlineData("public static Picker Create() => new Picker { selectedIndex = 0 };")]
    [InlineData("public void Select(int index) => SetAndRaise(SelectedIndexProperty, ref selectedIndex, index);")]
    [InlineData("public bool Select(int index) { return SetAndRaise(SelectedIndexProperty, ref selectedIndex, index); }")]
    [InlineData("public int Current() => selectedIndex;")]
    [InlineData("public void Select(int index) => SelectedIndex = index;")]
    public async Task ConstructorSetAndRaiseReadOrProperty_IsNotReported(
        string members)
    {
        var (diagnostics, errors) = await RunAnalyzerAfterGeneratorsForAvaloniaConsumerAsync<ObservablePropertyFieldWriteAnalyzer>(Picker(members));

        errors.Should().BeEmpty();
        diagnostics.Should().BeEmpty();
    }

    /// <summary>
    /// The change callback and the partial hooks run in SetAndRaise, so setting the property there would set it again
    /// while it raises; the write is reported, without a property to set.
    /// </summary>
    /// <param name="attribute">The attribute of the field.</param>
    /// <param name="members">The members with the write.</param>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Theory]
    [InlineData(
        "[DirectProperty(GeneratePartialHooks = true)]",
        "partial void OnSelectedIndexChanged(int oldValue, int newValue) { if (newValue < -1) selectedIndex = -1; }")]
    [InlineData(
        "[DirectProperty(PropertyChangedCallback = nameof(OnSelected))]",
        "private static void OnSelected(Picker sender, AvaloniaPropertyChangedEventArgs e) => sender.selectedIndex = 0;")]
    public async Task Write_InTheCodeTheSetterRuns_IsReported_WithoutAPropertyToSet(
        string attribute,
        string members)
    {
        var inputCode =
            $$"""
              using Atc.XamlToolkit.Controls.Attributes;
              using Avalonia;
              using Avalonia.Controls;

              namespace TestNamespace;

              public partial class Picker : Control
              {
                  {{attribute}}
                  private int selectedIndex = -1;

                  {{members}}
              }
              """;

        var (diagnostics, errors) = await RunAnalyzerAfterGeneratorsForAvaloniaConsumerAsync<ObservablePropertyFieldWriteAnalyzer>(inputCode);

        errors.Should().BeEmpty();
        diagnostics.Should().ContainSingle().Which.Properties.Should().NotContainKey(ObservablePropertyFieldWriteAnalyzer.PropertyToSetKey);
    }

    [Theory]
    [InlineData("[DirectProperty(PropertyName = \"Index\")]", "Index")]
    [InlineData("[DirectProperty(IsReadOnly = true)]", "SelectedIndex")]
    [InlineData("[ObservableProperty] [DirectProperty]", "SelectedIndex")]
    public async Task Write_NamesTheGeneratedProperty(
        string attributes,
        string expectedPropertyToSet)
    {
        var inputCode =
            $$"""
              using Atc.XamlToolkit.Controls.Attributes;
              using Avalonia.Controls;

              namespace TestNamespace;

              public partial class Picker : Control
              {
                  {{attributes}}
                  private int selectedIndex = -1;

                  public void Reset() => selectedIndex = -1;
              }
              """;

        var (diagnostics, errors) = await RunAnalyzerAfterGeneratorsForAvaloniaConsumerAsync<ObservablePropertyFieldWriteAnalyzer>(inputCode);

        errors.Should().BeEmpty();
        var diagnostic = diagnostics.Should().ContainSingle().Which;
        diagnostic.Properties[ObservablePropertyFieldWriteAnalyzer.PropertyToSetKey].Should().Be(expectedPropertyToSet);
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Contain("[DirectProperty]");
    }

    /// <summary>
    /// No direct property is made: beside [StyledProperty] the field is the styled property's marker, and a class that
    /// is not an AvaloniaObject cannot own one (AtcXamlToolkit0039).
    /// </summary>
    /// <param name="baseClass">The base class of the class.</param>
    /// <param name="attributes">The attributes of the field.</param>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Theory]
    [InlineData(" : Control", "[StyledProperty] [DirectProperty]")]
    [InlineData("", "[DirectProperty]")]
    public async Task Write_WithoutADirectProperty_IsNotReported(
        string baseClass,
        string attributes)
    {
        var inputCode =
            $$"""
              using Atc.XamlToolkit.Controls.Attributes;
              using Avalonia.Controls;

              namespace TestNamespace;

              public partial class Picker{{baseClass}}
              {
                  {{attributes}}
                  private int selectedIndex;

                  public void Reset() => selectedIndex = -1;
              }
              """;

        var (diagnostics, _) = await RunAnalyzerAfterGeneratorsForAvaloniaConsumerAsync<ObservablePropertyFieldWriteAnalyzer>(inputCode);

        diagnostics.Should().BeEmpty();
    }

    private static string Picker(string members)
        => $$"""
             using Atc.XamlToolkit.Controls.Attributes;
             using Avalonia;
             using Avalonia.Controls;

             namespace TestNamespace;

             public partial class Picker : Control
             {
                 [DirectProperty]
                 private int selectedIndex = -1;

                 [DirectProperty]
                 private string title = string.Empty;

                 {{members}}
             }
             """;
}