namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// An attribute that does not resolve, as in the IDE while a using directive is missing, generates the same code
/// as when it resolves. The inputs write each attribute with a placeholder: the attribute name alone (resolves),
/// or behind a namespace that does not exist (does not resolve; the generators match attributes by simple name).
/// </summary>
public sealed class GeneratorTests_AttributesThatDoNotResolve : GeneratorTestBase
{
    private const string Placeholder = "@";

    [Fact]
    public void ViewModel_GeneratesTheSameCodeAsWithResolvedAttributes()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [@RelayCommand("Store", CanExecute = nameof(CanSave), InvertCanExecute = true, ExecuteOnBackgroundThread = true)]
                public void Save()
                {
                }

                [@RelayCommand(ParameterValues = ["a", 1, true])]
                public void Pick(string name, int count, bool flag)
                {
                }

                public bool CanSave() => true;

                [@ObservableProperty("FullName", DependentPropertyNames = [nameof(Display)], AfterChangedCallback = nameof(OnNameChanged), BroadcastOnChange = true, SetterAccessModifier = PropertyAccessModifier.Protected)]
                private string name = string.Empty;

                [@ObservableProperty(UseIsDirty = false)]
                [@NotifyPropertyChangedFor(nameof(Display), nameof(FullName))]
                private int age;

                public string Display => FullName + age;

                private void OnNameChanged()
                {
                }
            }
            """;

        AssertSameCodeAsWithResolvedAttributes<ViewModelGenerator>(inputCode);
    }

    [Fact]
    public void DependencyProperty_Wpf_GeneratesTheSameCodeAsWithResolvedAttributes()
    {
        const string inputCode =
            """
            using System.Windows.Data;

            namespace TestNamespace;

            public partial class MyControl : UserControl
            {
                [@DependencyProperty(DefaultValue = 18.5, PropertyChangedCallback = nameof(OnSizeChanged), Flags = FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure, DefaultUpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged)]
                private double size;

                [@DependencyProperty(DefaultValue = "Hello \"you\"", Category = "Text", Description = "The greeting")]
                private string greeting;

                [@DependencyProperty(DefaultValue = Visibility.Collapsed)]
                private Visibility shown;

                private static void OnSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
                {
                }
            }
            """;

        AssertSameCodeAsWithResolvedAttributes<FrameworkElementGenerator>(inputCode);
    }

    [Fact]
    public void ObservableDtoViewModel_GeneratesTheSameCodeAsWithResolvedAttributes()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public class Person
            {
                public int Id { get; set; }

                public string FirstName { get; set; } = string.Empty;

                public void Reset()
                {
                }
            }

            [@ObservableDtoViewModel(typeof(Person), IgnorePropertyNames = [nameof(Person.Id)], IgnoreMethodNames = [nameof(Person.Reset)], EnableValidationOnPropertyChanged = true)]
            public partial class PersonViewModel : ViewModelBase
            {
            }
            """;

        AssertSameCodeAsWithResolvedAttributes<ObservableDtoViewModelGenerator>(inputCode);
    }

    private static void AssertSameCodeAsWithResolvedAttributes<TGenerator>(
        string inputCode)
        where TGenerator : IIncrementalGenerator, new()
    {
        var resolved = Generate<TGenerator>(inputCode.Replace(Placeholder, string.Empty, StringComparison.Ordinal));
        var unresolved = Generate<TGenerator>(inputCode.Replace(Placeholder, "Missing.", StringComparison.Ordinal));

        Assert.NotEmpty(resolved.Code);
        Assert.Empty(resolved.DiagnosticIds);
        Assert.Equal(resolved.Code, unresolved.Code);
        Assert.Equal(resolved.DiagnosticIds, unresolved.DiagnosticIds);
    }

    private static (string Code, IReadOnlyList<string> DiagnosticIds) Generate<TGenerator>(
        string inputCode)
        where TGenerator : IIncrementalGenerator, new()
    {
        var (generatorResult, _) = RunGenerator<TGenerator>(inputCode);

        Assert.Null(generatorResult.Exception);

        return (
            string.Join(Environment.NewLine, generatorResult.GeneratedSources.Select(x => x.SourceText.ToString())),
            generatorResult.Diagnostics.Select(x => x.Id).ToList());
    }
}