namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// [INotifyPropertyChanged] on a class it cannot be applied to as written, and BroadcastOnChange
/// in a class without a Broadcast method: reported, and generated so that it compiles.
/// </summary>
public sealed class ViewModelGeneratorTests_INotifyPropertyChanged_Misuse : GeneratorTestBase
{
    private const string IgnoredOptionDiagnosticId = "AtcXamlToolkit0013";
    private const string ObservablePropertyWithoutNotificationDiagnosticId = "AtcXamlToolkit0014";
    private const string INotifyPropertyChangedNotAppliedDiagnosticId = "AtcXamlToolkit0017";

    private static string Code(string declarations)
        => $"""
            namespace Contoso.App;

            {declarations}
            """;

    private static string LocatedText(Diagnostic diagnostic)
        => diagnostic.Location.SourceTree!.GetText().ToString(diagnostic.Location.SourceSpan);

    private static bool ImplementsINotifyPropertyChangedInGeneratedCode(
        string className,
        params string[] inputCodes)
        => GetSourcesGeneratedForAvaloniaConsumer(inputCodes)
            .Any(x => x.Contains($"partial class {className} : global::System.ComponentModel.INotifyPropertyChanged", StringComparison.Ordinal));

    // A base class that is known to have PropertyChanged, RaisePropertyChanged,
    // OnPropertyChanged and Set: the class uses them, instead of hiding them.
    [Theory]
    [InlineData("[INotifyPropertyChanged] public partial class Item : ObservableObject { [ObservableProperty] private string name = string.Empty; }")]
    [InlineData("[INotifyPropertyChanged] public partial class Item : ViewModelBase { [ObservableProperty] private string name = string.Empty; }")]
    [InlineData("[INotifyPropertyChanged] public partial class ItemBase { } [INotifyPropertyChanged] public partial class Item : ItemBase { [ObservableProperty] private string name = string.Empty; }")]
    [InlineData("[INotifyPropertyChanged] public partial class ItemBase { } [INotifyPropertyChanged] public sealed partial class Item : ItemBase { private int count; public int Count { get => count; set => Set(ref count, value); } public void Touch() => OnPropertyChanged(nameof(Count)); }")]
    public void INotifyPropertyChanged_OnAClassWhoseBaseProvidesIt_IsReportedAndUsesTheBase(
        string declarations)
    {
        var inputCode = Code(declarations);

        AssertCompilesWithAllGenerators(inputCode);

        var diagnostic = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode)
            .Should()
            .ContainSingle(x => x.Id == INotifyPropertyChangedNotAppliedDiagnosticId)
            .Subject;

        LocatedText(diagnostic).Should().Be("INotifyPropertyChanged");
        diagnostic.Location.SourceSpan.Start.Should().Be(inputCode.LastIndexOf("[INotifyPropertyChanged]", StringComparison.Ordinal) + 1);

        ImplementsINotifyPropertyChangedInGeneratedCode("Item", inputCode).Should().BeFalse();
    }

    // A class that derives from an [INotifyPropertyChanged] class can raise PropertyChanged
    // through it, without the attribute of its own.
    [Theory]
    [InlineData("[INotifyPropertyChanged] public partial class ItemBase { } public partial class Item : ItemBase { [ObservableProperty] private string name = string.Empty; }", "public string Name")]
    [InlineData("[INotifyPropertyChanged] public partial class ItemBase { } public partial class MiddleBase : ItemBase { } public partial class Item : MiddleBase { [ObservableProperty] private string name = string.Empty; }", "public string Name")]
    [InlineData("[INotifyPropertyChanged] public partial class ItemBase { } public partial class ItemHelper : ItemBase { [RelayCommand] private void Save() { } }", "SaveCommand")]
    public void ClassDerivedFromAnINotifyPropertyChangedClass_GetsItsMembersGenerated(
        string declarations,
        string expectedMember)
    {
        var inputCode = Code(declarations);

        AssertCompilesWithAllGenerators(inputCode);

        var diagnosticIds = GetGeneratorDiagnosticIdsForAvaloniaConsumer(inputCode);
        diagnosticIds.Should().NotContain(INotifyPropertyChangedNotAppliedDiagnosticId);
        diagnosticIds.Should().NotContain(ObservablePropertyWithoutNotificationDiagnosticId);

        string.Join(Environment.NewLine, GetSourcesGeneratedForAvaloniaConsumer(inputCode))
            .Should()
            .Contain(expectedMember);
    }

    // A base class that implements the interface in its own way may lack the members the class
    // calls, so the class still gets them, and the hiding event is reported.
    [Fact]
    public void INotifyPropertyChanged_OnAClassWhoseBaseImplementsItByHand_IsReportedAndStillGenerated()
    {
        var inputCode = Code(
            """
            public class ItemBase : global::System.ComponentModel.INotifyPropertyChanged
            {
                public event global::System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
            }

            [INotifyPropertyChanged]
            public partial class Item : ItemBase
            {
                [ObservableProperty]
                private string name = string.Empty;
            }
            """);

        var diagnostic = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode)
            .Should()
            .ContainSingle(x => x.Id == INotifyPropertyChangedNotAppliedDiagnosticId)
            .Subject;

        LocatedText(diagnostic).Should().Be("INotifyPropertyChanged");
        diagnostic.GetMessage(global::System.Globalization.CultureInfo.InvariantCulture).Should().Contain("ItemBase");

        ImplementsINotifyPropertyChangedInGeneratedCode("Item", inputCode).Should().BeTrue();
    }

    // A generated member that hides a member of the base class is declared with 'new', so the
    // generated code has no warning (CS0108, CS0114); one that hides nothing is declared without
    // it (CS0109).
    [Theory]
    [InlineData("public event PropertyChangedEventHandler? PropertyChanged;")]
    [InlineData("public virtual event PropertyChangedEventHandler? PropertyChanged;")]
    [InlineData("public event PropertyChangedEventHandler? PropertyChanged; protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));")]
    [InlineData("public event PropertyChangedEventHandler? PropertyChanged; protected virtual void RaisePropertyChanged(string propertyName) { }")]
    [InlineData("public event PropertyChangedEventHandler? PropertyChanged; protected bool Set<TValue>(ref TValue field, TValue value, string? propertyName = null) => false;")]
    [InlineData("public event PropertyChangedEventHandler? PropertyChanged; protected int OnPropertyChanged => 0;")]
    [InlineData("event PropertyChangedEventHandler? INotifyPropertyChanged.PropertyChanged { add { } remove { } }")]
    [InlineData("event PropertyChangedEventHandler? INotifyPropertyChanged.PropertyChanged { add { } remove { } } private void OnPropertyChanged(string? propertyName) { }")]
    [InlineData("event PropertyChangedEventHandler? INotifyPropertyChanged.PropertyChanged { add { } remove { } } protected void OnPropertyChanged(int value) { } protected bool Set<TValue>(ref TValue field, TValue value) => false;")]
    public void INotifyPropertyChanged_OnAClassWhoseBaseImplementsItByHand_GeneratesCodeWithoutWarnings(
        string baseMembers)
    {
        var inputCode = Code(
            $$"""
              using System.ComponentModel;
              using System.Runtime.CompilerServices;

              public class ItemBase : INotifyPropertyChanged
              {
                  {{baseMembers}}
              }

              [INotifyPropertyChanged]
              public partial class Item : ItemBase
              {
                  [ObservableProperty]
                  private string name = string.Empty;
              }
              """);

        AssertCompilesWithAllGenerators(inputCode);
        ImplementsINotifyPropertyChangedInGeneratedCode("Item", inputCode).Should().BeTrue();
    }

    [Theory]
    [InlineData("[INotifyPropertyChanged] public static partial class Item { }")]
    [InlineData("[INotifyPropertyChanged] public partial record Item { }")]
    [InlineData("[INotifyPropertyChanged] public partial record Item(string Name);")]
    public void INotifyPropertyChanged_OnAStaticClassOrARecord_IsReportedAndGeneratesNothing(
        string declarations)
    {
        var inputCode = Code(declarations);

        AssertCompilesWithAllGenerators(inputCode);

        var diagnostic = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode)
            .Should()
            .ContainSingle(x => x.Id == INotifyPropertyChangedNotAppliedDiagnosticId)
            .Subject;

        LocatedText(diagnostic).Should().Be("INotifyPropertyChanged");

        ImplementsINotifyPropertyChangedInGeneratedCode("Item", inputCode).Should().BeFalse();
    }

    [Theory]
    [InlineData("[INotifyPropertyChanged] public partial class Item { [ObservableProperty] private string name = string.Empty; }")]
    [InlineData("public class ItemBase { } [INotifyPropertyChanged] public partial class Item : ItemBase { }")]
    [InlineData("public partial class Outer { [INotifyPropertyChanged] public partial class Item { } }")]
    public void INotifyPropertyChanged_OnAClassItAppliesTo_IsNotReported(
        string declarations)
    {
        var inputCode = Code(declarations);

        AssertCompilesWithAllGenerators(inputCode);

        GetGeneratorDiagnosticIdsForAvaloniaConsumer(inputCode)
            .Should()
            .NotContain(INotifyPropertyChangedNotAppliedDiagnosticId);
    }

    // Broadcast is a method of ViewModelBase: without it, the option has nothing to call.
    [Theory]
    [InlineData("[INotifyPropertyChanged] public partial class Item { [ObservableProperty(BroadcastOnChange = true)] private string name = string.Empty; }")]
    [InlineData("public partial class Item : ObservableObject { [ObservableProperty(BroadcastOnChange = true)] private string name = string.Empty; }")]
    [InlineData("public class Note { public string Text { get; set; } = string.Empty; } [ObservableDtoViewModel(typeof(Note))] public partial class Item : ObservableObject { [ObservableProperty(BroadcastOnChange = true)] private string name = string.Empty; }")]
    [InlineData("[INotifyPropertyChanged] public partial class Item { [ObservableProperty(BroadcastOnChange = true)] private string name = string.Empty; private void Broadcast() { } }")]
    [InlineData("[INotifyPropertyChanged] public partial class Item { [ObservableProperty(BroadcastOnChange = true)] private string name = string.Empty; private void Broadcast(string propertyName, int oldValue, int newValue) { } }")]
    [InlineData("[INotifyPropertyChanged] public partial class Item { [ObservableProperty(BroadcastOnChange = true)] private string name = string.Empty; private void Broadcast<T>(int propertyName, T oldValue, T newValue) { } }")]
    [InlineData("[INotifyPropertyChanged] public partial class Item { [ObservableProperty(BroadcastOnChange = true)] private string name = string.Empty; private void Broadcast<T>(string propertyName, ref T oldValue, T newValue) { } }")]
    [InlineData("[INotifyPropertyChanged] public partial class Item { [ObservableProperty(BroadcastOnChange = true)] private string name = string.Empty; private void Broadcast<T>(string propertyName, T oldValue, T newValue, int count) { } }")]
    [InlineData("public class MessagingBase : ObservableObject { private void Broadcast<T>(string propertyName, T oldValue, T newValue) { } } public partial class Item : MessagingBase { [ObservableProperty(BroadcastOnChange = true)] private string name = string.Empty; }")]
    public void BroadcastOnChange_InAClassWithoutBroadcast_IsReportedAndIgnored(
        string declarations)
    {
        var inputCode = Code(declarations);

        AssertCompilesWithAllGenerators(inputCode);

        var diagnostic = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode)
            .Should()
            .ContainSingle(x => x.Id == IgnoredOptionDiagnosticId)
            .Subject;

        LocatedText(diagnostic).Should().Be("BroadcastOnChange = true");

        string.Join(Environment.NewLine, GetSourcesGeneratedForAvaloniaConsumer(inputCode))
            .Should()
            .NotContain("Broadcast(");
    }

    [Theory]
    [InlineData("public partial class Item : ViewModelBase { [ObservableProperty(BroadcastOnChange = true)] private string name = string.Empty; }")]
    [InlineData("public class MessagingBase : ObservableObject { protected void Broadcast<T>(string propertyName, T oldValue, T newValue) { } } public partial class Item : MessagingBase { [ObservableProperty(BroadcastOnChange = true)] private string name = string.Empty; }")]
    [InlineData("[INotifyPropertyChanged] public partial class Item { [ObservableProperty(BroadcastOnChange = true)] private string name = string.Empty; private void Broadcast<T>(string propertyName, T oldValue, T newValue) { } }")]
    [InlineData("[INotifyPropertyChanged] public partial class Item { [ObservableProperty(BroadcastOnChange = true)] private string name = string.Empty; private void Broadcast(string propertyName, string oldValue, string newValue) { } }")]
    [InlineData("[INotifyPropertyChanged] public partial class Item { [ObservableProperty(BroadcastOnChange = true)] private string name = string.Empty; private void Broadcast<T>(string propertyName, T oldValue, T newValue, int count = 0) { } }")]
    [InlineData("[INotifyPropertyChanged] public partial class Item { [ObservableProperty(BroadcastOnChange = true)] private string name = string.Empty; private void Broadcast() { } private void Broadcast(object propertyName, object? oldValue, object? newValue) { } }")]
    [InlineData("public class MessagingBase : ObservableObject { protected static void Broadcast(string propertyName, object? oldValue, object? newValue) { } } public partial class Item : MessagingBase { [ObservableProperty(BroadcastOnChange = true)] private string name = string.Empty; }")]
    public void BroadcastOnChange_InAClassWithBroadcast_IsNotReported(
        string declarations)
    {
        var inputCode = Code(declarations);

        AssertCompilesWithAllGenerators(inputCode);

        GetGeneratorDiagnosticIdsForAvaloniaConsumer(inputCode)
            .Should()
            .NotContain(IgnoredOptionDiagnosticId);

        string.Join(Environment.NewLine, GetSourcesGeneratedForAvaloniaConsumer(inputCode))
            .Should()
            .Contain("Broadcast(nameof(Name), oldValue, value);");
    }
}