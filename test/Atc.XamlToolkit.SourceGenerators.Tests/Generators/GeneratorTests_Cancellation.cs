namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// The semantic transforms of the generators take the token the generator driver cancels when an edit makes the run
/// stale, and stop when it is cancelled.
/// </summary>
public sealed class GeneratorTests_Cancellation : GeneratorTestBase
{
    private const string Head = "namespace Contoso.App;\r\n\r\n";

    [Fact]
    public void ViewModelTransform_WithACancelledToken_Stops()
        => AssertStopsWhenCancelled(
            Head + "public partial class Item : ObservableObject { [ObservableProperty] private int count; [RelayCommand] private void Save() { } }",
            "Item",
            ViewModelGeneratorHelper.GetSemanticTarget);

    [Fact]
    public void INotifyPropertyChangedTransform_WithACancelledToken_Stops()
        => AssertStopsWhenCancelled(
            Head + "[INotifyPropertyChanged] public partial class Item { [ObservableProperty] private int count; }",
            "Item",
            static (classSymbol, _, cancellationToken) => ViewModelGeneratorHelper.GetINotifyPropertyChangedTarget(classSymbol, cancellationToken));

    [Fact]
    public void FrameworkElementTransform_WithACancelledToken_Stops()
        => AssertStopsWhenCancelled(
            Head + "public partial class Gauge { [Atc.XamlToolkit.Controls.Attributes.DependencyProperty] private int value; }",
            "Gauge",
            FrameworkElementGeneratorHelper.GetSemanticTarget);

    [Fact]
    public void ObservableDtoViewModelTransform_WithACancelledToken_Stops()
        => AssertStopsWhenCancelled(
            Head + "public class Person { public string Name { get; set; } = string.Empty; } [ObservableDtoViewModel(typeof(Person))] public partial class PersonViewModel : ViewModelBase { }",
            "PersonViewModel",
            ObservableDtoViewModelGeneratorHelper.GetSemanticTarget);

    private static void AssertStopsWhenCancelled<T>(
        string inputCode,
        string className,
        Func<INamedTypeSymbol, Compilation, CancellationToken, T?> transform)
        where T : class
    {
        var compilation = CreateCompilation(inputCode);
        var classSymbol = compilation.GetTypeByMetadataName("Contoso.App." + className)!;

        // The class is a target: without cancellation the transform makes a model for it.
        transform(classSymbol, compilation, CancellationToken.None)
            .Should()
            .NotBeNull();

        var act = () => transform(classSymbol, compilation, new CancellationToken(canceled: true));

        act.Should().Throw<OperationCanceledException>();
    }
}