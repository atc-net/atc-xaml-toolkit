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
            ViewModelGeneratorHelper.GetINotifyPropertyChangedTarget);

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
        Func<GeneratorSyntaxContext, CancellationToken, T?> transform)
        where T : class
    {
        var context = CaptureClassContext(inputCode, className);

        // The class is a target: without cancellation the transform makes a model for it.
        transform(context, CancellationToken.None)
            .Should()
            .NotBeNull();

        var act = () => transform(context, new CancellationToken(canceled: true));

        act.Should().Throw<OperationCanceledException>();
    }

    private static GeneratorSyntaxContext CaptureClassContext(
        string inputCode,
        string className)
    {
        var capture = new ClassContextCapture();

        CSharpGeneratorDriver
            .Create(capture)
            .RunGenerators(CreateCompilation(inputCode), TestContext.Current.CancellationToken);

        return capture.Contexts.Single(x => ((ClassDeclarationSyntax)x.Node).Identifier.Text == className);
    }

    // Hands out the context the driver gives a transform for each class declaration.
    private sealed class ClassContextCapture : IIncrementalGenerator
    {
        public List<GeneratorSyntaxContext> Contexts { get; } = [];

        public void Initialize(
            IncrementalGeneratorInitializationContext context)
        {
            var classes = context.SyntaxProvider.CreateSyntaxProvider(
                predicate: static (syntaxNode, _) => syntaxNode is ClassDeclarationSyntax,
                transform: (syntaxContext, _) =>
                {
                    Contexts.Add(syntaxContext);
                    return syntaxContext.Node.SpanStart;
                });

            context.RegisterSourceOutput(classes, static (_, _) => { });
        }
    }
}