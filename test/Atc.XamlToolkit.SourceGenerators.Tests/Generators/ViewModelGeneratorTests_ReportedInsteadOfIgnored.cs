namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// View model inputs the generator ignores. They were ignored without a word; now each one is
/// reported where it is written.
/// </summary>
public sealed class ViewModelGeneratorTests_ReportedInsteadOfIgnored : GeneratorTestBase
{
    private const string Head = "namespace Contoso.App;\r\n\r\n";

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

    // IsDirty is a property of ViewModelBase: in another class there is none to set.
    [Theory]
    [InlineData("public partial class Item : ObservableObject { [ObservableProperty(UseIsDirty = true)] private int count; }")]
    [InlineData("[INotifyPropertyChanged] public partial class Item { [ObservableProperty(UseIsDirty = true)] private int count; }")]
    [InlineData("public class Person { public string Name { get; set; } = string.Empty; } [ObservableDtoViewModel(typeof(Person), UseIsDirty = true)] public partial class PersonViewModel : ObservableObject { }")]
    public void UseIsDirtyInAClassWithoutIsDirty_IsReported(string declarations)
    {
        var inputCode = Head + declarations;

        AssertCompilesWithAllGenerators(inputCode);

        AssertReportedAt(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode), "AtcXamlToolkit0013", inputCode, "UseIsDirty = true");
    }

    [Theory]
    [InlineData("public partial class Item : ObservableObject { [ObservableProperty(UseIsDirty = false)] private int count; }")]
    [InlineData("public partial class Item : ViewModelBase { [ObservableProperty(UseIsDirty = true)] private int count; }")]
    [InlineData("public class Person { public string Name { get; set; } = string.Empty; } [ObservableDtoViewModel(typeof(Person))] public partial class PersonViewModel : ObservableObject { }")]
    [InlineData("public class Person { public string Name { get; set; } = string.Empty; } [ObservableDtoViewModel(typeof(Person), UseIsDirty = true)] public partial class PersonViewModel : ViewModelBase { }")]
    public void UseIsDirtyThatIsAppliedOrNotSet_IsNotReported(
        string declarations)
    {
        var inputCode = Head + declarations;

        GetGeneratorDiagnosticIdsForAvaloniaConsumer(inputCode)
            .Should()
            .NotContain("AtcXamlToolkit0013");
    }

    // The setter generated in the base class does not know the computed property of the
    // derived class, so it never raises PropertyChanged for it.
    [Theory]
    [InlineData("public partial class Base : ViewModelBase { [ObservableProperty] private int count; } public partial class Item : Base { [ComputedProperty] public int Double => Count * 2; }", "Base")]
    [InlineData("public partial class Base : ViewModelBase { [ObservableProperty] private int count; } public partial class Middle : Base { } public partial class Item : Middle { [ComputedProperty] public int Double => Count * 2; }", "Base")]
    [InlineData("public partial class Base : ViewModelBase { [ObservableProperty] private int count; } public partial class Item : Base { [ObservableProperty] private int factor; [ComputedProperty] public int Double => Count * Factor; }", "Base")]
    public void ComputedPropertyThatReadsAGeneratedPropertyOfABaseClass_IsReported(
        string declarations,
        string baseClassName)
    {
        var inputCode = Head + declarations;

        AssertCompilesWithAllGenerators(inputCode);

        var diagnostics = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode);

        AssertReportedAt(diagnostics, "AtcXamlToolkit0021", inputCode, "Double");
        diagnostics.Select(x => x.Id).Should().NotContain("AtcXamlToolkit0007");
        diagnostics
            .Single(x => x.Id == "AtcXamlToolkit0021")
            .GetMessage(System.Globalization.CultureInfo.InvariantCulture)
            .Should()
            .Contain("'Count'")
            .And
            .Contain($"'{baseClassName}'");
    }

    // A property the class declares itself is wired up as before.
    [Fact]
    public void ComputedPropertyThatReadsAGeneratedPropertyOfABaseClass_StillDependsOnItsOwnProperties()
    {
        var inputCode = Head + "public partial class Base : ViewModelBase { [ObservableProperty] private int count; } public partial class Item : Base { [ObservableProperty] private int factor; [ComputedProperty] public int Double => Count * Factor; }";

        string.Join(Environment.NewLine, GetSourcesGeneratedForAvaloniaConsumer(inputCode))
            .Should()
            .Contain("RaisePropertyChanged(nameof(Double));");
    }

    // A property of the class with the same name hides the base class's.
    [Fact]
    public void ComputedPropertyThatReadsAPropertyOfItsOwnClass_IsNotReported()
    {
        var inputCode = Head + "public partial class Base : ViewModelBase { [ObservableProperty] private int count; } public partial class Item : Base { [ObservableProperty] private int factor; public new int Count { get; set; } [ComputedProperty] public int Double => Count * Factor; }";

        GetGeneratorDiagnosticIdsForAvaloniaConsumer(inputCode)
            .Should()
            .NotContain("AtcXamlToolkit0021");
    }
}