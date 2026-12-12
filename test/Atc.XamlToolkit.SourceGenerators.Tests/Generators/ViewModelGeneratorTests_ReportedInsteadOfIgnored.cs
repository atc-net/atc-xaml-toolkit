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

    // AutoSetIsBusy sets an IsBusy property; a class without one gets the command without that code.
    [Theory]
    [InlineData("public partial class Item : ObservableObject { [RelayCommand(AutoSetIsBusy = true)] private Task SaveAsync() => Task.CompletedTask; }")]
    [InlineData("[INotifyPropertyChanged] public partial class Item { [RelayCommand(AutoSetIsBusy = true)] private Task SaveAsync() => Task.CompletedTask; }")]
    [InlineData("public partial class Item : ObservableObject { public bool IsBusy { get; } [RelayCommand(AutoSetIsBusy = true)] private void Save() { } }")]
    [InlineData("public partial class SaveBehavior : Avalonia.AvaloniaObject { [RelayCommand(AutoSetIsBusy = true)] private Task SaveAsync() => Task.CompletedTask; }")]
    [InlineData("public class Busy { public bool IsBusy { get; set; } } [System.ComponentModel.TypeConverter(typeof(Busy))] public partial class Item : ObservableObject { [RelayCommand(AutoSetIsBusy = true)] private Task SaveAsync() => Task.CompletedTask; }")]
    [InlineData("public class Job { public bool IsBusy { get; set; } } [ObservableDtoViewModel(typeof(Job), IgnorePropertyNames = new[] { nameof(Job.IsBusy) })] public partial class JobViewModel : ObservableObject { [RelayCommand(AutoSetIsBusy = true)] private Task SaveAsync() => Task.CompletedTask; }")]
    [InlineData("public class Job { public bool IsBusy { get; } } [ObservableDtoViewModel(typeof(Job))] public partial class JobViewModel : ObservableObject { [RelayCommand(AutoSetIsBusy = true)] private Task SaveAsync() => Task.CompletedTask; }")]
    public void AutoSetIsBusyInAClassWithoutIsBusy_IsReported(
        string declarations)
    {
        var inputCode = Head + declarations;

        AssertCompilesWithAllGenerators(inputCode);

        AssertReportedAt(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode), "AtcXamlToolkit0013", inputCode, "AutoSetIsBusy = true");
    }

    [Theory]
    [InlineData("public partial class Item : ViewModelBase { [RelayCommand(AutoSetIsBusy = true)] private Task SaveAsync() => Task.CompletedTask; }")]
    [InlineData("public partial class Item : ObservableObject { public bool IsBusy { get; set; } [RelayCommand(AutoSetIsBusy = true)] private Task SaveAsync() => Task.CompletedTask; }")]
    [InlineData("public partial class Item : ObservableObject { [ObservableProperty] private bool isBusy; [RelayCommand(AutoSetIsBusy = true)] private Task SaveAsync() => Task.CompletedTask; }")]
    [InlineData("public partial class Base : ObservableObject { [ObservableProperty] private bool isBusy; } public partial class Item : Base { [RelayCommand(AutoSetIsBusy = true)] private Task SaveAsync() => Task.CompletedTask; }")]
    [InlineData("public partial class SaveBehavior : Avalonia.AvaloniaObject { [Atc.XamlToolkit.Controls.Attributes.StyledProperty] private bool isBusy; [RelayCommand(AutoSetIsBusy = true)] private Task SaveAsync() => Task.CompletedTask; }")]
    [InlineData("public partial class Item : ObservableObject { [RelayCommand(AutoSetIsBusy = false)] private Task SaveAsync() => Task.CompletedTask; }")]
    [InlineData("public class Job { public bool IsBusy { get; set; } } [ObservableDtoViewModel(typeof(Job))] public partial class JobViewModel : ObservableObject { [RelayCommand(AutoSetIsBusy = true)] private Task SaveAsync() => Task.CompletedTask; }")]
    [InlineData("[Atc.XamlToolkit.Controls.Attributes.DependencyPropertyTemplate] internal abstract class Members { [Atc.XamlToolkit.Controls.Attributes.StyledProperty] private bool isBusy; } [Atc.XamlToolkit.Controls.Attributes.UseDependencyPropertyTemplate(typeof(Members))] public partial class SaveBehavior : Avalonia.AvaloniaObject { [RelayCommand(AutoSetIsBusy = true)] private Task SaveAsync() => Task.CompletedTask; }")]
    public void AutoSetIsBusyThatIsAppliedOrNotSet_IsNotReported(
        string declarations)
    {
        var inputCode = Head + declarations;

        AssertCompilesWithAllGenerators(inputCode);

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
    [InlineData("public partial class Base : ViewModelBase { [ObservableProperty] private int count; } public partial class Item : Base { [ComputedProperty] public int Double => this.Count * 2; }", "Base")]
    [InlineData("public partial class Base : ViewModelBase { [ObservableProperty] private int count; } public partial class Item : Base { [ComputedProperty] public int Double => base.Count * 2; }", "Base")]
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
            .Contain("OnPropertyChanged(DoubleChangedArgs);");
    }

    // A name of a generated property of a base class that the getter does not read on this object:
    // a member of another object, another instance of the base class, nameof, a lambda parameter.
    [Theory]
    [InlineData("public class Choice { public string Name { get; set; } = string.Empty; } public partial class Base : ViewModelBase { [ObservableProperty] private string name = string.Empty; } public partial class Item : Base { [ObservableProperty] private Choice? selected; [ComputedProperty] public string Display => Selected?.Name ?? string.Empty; }")]
    [InlineData("public class Choice { public string Name { get; set; } = string.Empty; } public partial class Base : ViewModelBase { [ObservableProperty] private string name = string.Empty; } public partial class Item : Base { [ObservableProperty] private Choice selected = new(); [ComputedProperty] public string Display => Selected.Name; }")]
    [InlineData("public partial class Base : ViewModelBase { [ObservableProperty] private int count; } public partial class Item : Base { [ObservableProperty] private Base? parent; [ComputedProperty] public int Double => (Parent?.Count ?? 0) * 2; }")]
    [InlineData("public partial class Base : ViewModelBase { [ObservableProperty] private int count; } public partial class Item : Base { [ObservableProperty] private int factor; [ComputedProperty] public string Label => nameof(Count) + Factor; }")]
    [InlineData("public partial class Base : ViewModelBase { [ObservableProperty] private int count; } public partial class Item : Base { [ObservableProperty] private int[] values = []; [ComputedProperty] public int Total => System.Linq.Enumerable.Sum(Values, Count => Count); }")]
    public void ComputedPropertyThatReadsANameOfABaseClassPropertyElsewhere_IsNotReported(
        string declarations)
    {
        var inputCode = Head + declarations;

        AssertCompilesWithAllGenerators(inputCode);

        GetGeneratorDiagnosticIdsForAvaloniaConsumer(inputCode)
            .Should()
            .NotContain("AtcXamlToolkit0021");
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