namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// The generators find a class by the toolkit attributes on it or on its members, matched by their full names
/// (<c>ForAttributeWithMetadataName</c>): a class without one costs them nothing, and a class is analysed once,
/// however many of its members carry an attribute.
/// </summary>
public sealed class GeneratorTests_ClassesFoundByTheirAttributes : GeneratorTestBase
{
    [Fact]
    public void ViewModel_PartialClassesWithoutToolkitAttributes_NeverReachTheTransform()
    {
        const string viewModel =
            """
            namespace TestNamespace;

            public partial class PersonViewModel : ViewModelBase
            {
                [ObservableProperty]
                private string name = string.Empty;

                [ObservableProperty]
                private int age;

                [RelayCommand]
                private void Save()
                {
                }
            }
            """;

        // A code-behind file and a view model that declares its properties by hand.
        const string others =
            """
            namespace TestNamespace;

            public partial class MainWindow : System.Collections.ObjectModel.Collection<int>
            {
            }

            public partial class SettingsViewModel : ViewModelBase
            {
                public int Count { get; set; }
            }
            """;

        // The class is looked at once, for its first attribute; the others not at all.
        CountTransformCalls(AttributeMetadataNames.ViewModel, viewModel, others)
            .Should()
            .BeEquivalentTo(new Dictionary<string, int>(StringComparer.Ordinal) { ["PersonViewModel"] = 1 });
    }

    [Fact]
    public void ViewModel_PartialClassWithAttributesInTwoFiles_IsAnalysedOnce()
    {
        const string first =
            """
            namespace TestNamespace;

            public partial class PersonViewModel : ViewModelBase
            {
                [ObservableProperty]
                private string name = string.Empty;
            }
            """;

        const string second =
            """
            namespace TestNamespace;

            public partial class PersonViewModel
            {
                [ObservableProperty]
                private int age;

                [RelayCommand]
                private void Save()
                {
                }
            }
            """;

        CountTransformCalls(AttributeMetadataNames.ViewModel, first, second)
            .Should()
            .BeEquivalentTo(new Dictionary<string, int>(StringComparer.Ordinal) { ["PersonViewModel"] = 1 });

        var (generatorResult, _) = RunGenerator<ViewModelGenerator>(first, second);

        var code = generatorResult.GeneratedSources.Should().ContainSingle().Subject.SourceText.ToString();
        code.Should().Contain("public string Name");
        code.Should().Contain("public int Age");
        code.Should().Contain("SaveCommand");
    }

    [Fact]
    public void FrameworkElement_ClassWithSeveralAttributes_IsAnalysedOnce_AndOthersNotAtAll()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            [DependencyProperty<int>("Count")]
            public partial class Gauge : System.Windows.DependencyObject
            {
                [DependencyProperty]
                private double value;

                [RelayCommand]
                private void Reset()
                {
                }
            }

            public partial class MainWindow : System.Windows.DependencyObject
            {
            }
            """;

        CountTransformCalls(AttributeMetadataNames.FrameworkElement, inputCode)
            .Should()
            .BeEquivalentTo(new Dictionary<string, int>(StringComparer.Ordinal) { ["Gauge"] = 1 });
    }

    [Fact]
    public void ViewModel_AttributeOfTheSameNameFromAnotherLibrary_GeneratesNothing()
    {
        const string inputCode =
            """
            namespace OtherLibrary
            {
                [System.AttributeUsage(System.AttributeTargets.Field)]
                public sealed class ObservablePropertyAttribute : System.Attribute
                {
                }
            }

            namespace TestNamespace
            {
                public partial class PersonViewModel : ViewModelBase
                {
                    [OtherLibrary.ObservableProperty]
                    private string name = string.Empty;
                }
            }
            """;

        var (generatorResult, _) = RunGenerator<ViewModelGenerator>(inputCode);

        generatorResult.Exception.Should().BeNull();
        generatorResult.GeneratedSources.Should().BeEmpty();
    }

    /// <summary>
    /// The missing partial keyword is found by the attributes that need it: one case per attribute,
    /// so an attribute left out of the list the pipeline is built from fails here.
    /// </summary>
    /// <param name="declarations">The class that is not partial, with an attribute that needs it.</param>
    [Theory]
    [InlineData("public class Item : ViewModelBase { [ObservableProperty] private int count; }")]
    [InlineData("public class Item : ViewModelBase { [ObservableProperty] public partial int Count { get; set; } }")]
    [InlineData("public class Item : ViewModelBase { [ComputedProperty] public int Answer => 42; }")]
    [InlineData("public class Item : ViewModelBase { [RelayCommand] private void Save() { } }")]
    [InlineData("public class Item : ViewModelBase { [NotifyPropertyChangedFor(\"Other\")] private int count; public int Other => 1; }")]
    [InlineData("public class Item : ViewModelBase { [NotifyCanExecuteChangedFor(\"SaveCommand\")] private int count; }")]
    [InlineData("public class Item : ViewModelBase { [NotifyDataErrorInfo] private int count; }")]
    [InlineData("[NotifyDataErrorInfo] public class Item : ViewModelBase { [ObservableProperty] private int count; }")]
    [InlineData("public class Item : ViewModelBase { [NotifyOnCultureChange] public string Title => \"x\"; }")]
    [InlineData("[NotifyOnCultureChange] public class Item : ViewModelBase { }")]
    [InlineData("[INotifyPropertyChanged] public class Item { }")]
    [InlineData("public class Person { public string Name { get; set; } = string.Empty; } [ObservableDtoViewModel(typeof(Person))] public class Item : ViewModelBase { }")]
    [InlineData("public class Item : global::Avalonia.Controls.UserControl { [StyledProperty] private int count; }")]
    [InlineData("public class Item : global::Avalonia.Controls.UserControl { [StyledProperty] public partial int Count { get; set; } }")]
    [InlineData("[StyledProperty<int>(\"Count\")] public class Item : global::Avalonia.Controls.UserControl { }")]
    [InlineData("public class Item : global::Avalonia.Controls.UserControl { [DirectProperty] private int count; }")]
    [InlineData("public class Item : global::Avalonia.Controls.UserControl { [DirectProperty] public partial int Count { get; set; } }")]
    [InlineData("public class Item : global::Avalonia.Controls.UserControl { [AttachedProperty] private int count; }")]
    [InlineData("[AttachedProperty<int>(\"Count\")] public class Item : global::Avalonia.Controls.UserControl { }")]
    [InlineData("[DefaultStyleKey] public class Item : global::Avalonia.Controls.Primitives.TemplatedControl { }")]
    [InlineData("public class Item : global::Avalonia.Controls.Primitives.TemplatedControl { [TemplatePartField] private object? part; }")]
    [InlineData("[DependencyPropertyTemplate] internal abstract class Members { [StyledProperty] private int count; } [UseDependencyPropertyTemplate(typeof(Members))] public class Item : global::Avalonia.Controls.UserControl { }")]
    public void ClassThatIsNotPartial_WithAnAttributeThatNeedsIt_IsReportedOnce(
        string declarations)
    {
        var ids = GetGeneratorDiagnosticIdsForAvaloniaConsumer(
            "using Atc.XamlToolkit.Controls.Attributes;\r\n\r\nnamespace TestNamespace;\r\n\r\n" + declarations);

        ids.Count(x => x == "AtcXamlToolkit0002").Should().Be(1);
    }

    /// <summary>
    /// The attributes of WPF only, in the WPF compilation.
    /// </summary>
    /// <param name="declarations">The class that is not partial, with a WPF attribute that needs it.</param>
    [Theory]
    [InlineData("public class Item { [DependencyProperty] private int count; }")]
    [InlineData("public class Item { [DependencyProperty] public partial int Count { get; set; } }")]
    [InlineData("[DependencyProperty<int>(\"Count\")] public class Item { }")]
    [InlineData("public class Item { [AttachedProperty] private int count; }")]
    [InlineData("[AttachedProperty<int>(\"Count\")] public class Item { }")]
    [InlineData("public class Item { [RoutedEvent] private static readonly System.Windows.RoutedEvent valueChanged; }")]
    public void ClassThatIsNotPartial_WithAWpfAttributeThatNeedsIt_IsReported(
        string declarations)
    {
        var (_, diagnostics) = RunGenerator<FrameworkElementGenerator>("namespace TestNamespace;\r\n\r\n" + declarations);

        diagnostics.Count(x => x.Id == "AtcXamlToolkit0002").Should().Be(1);
    }

    /// <summary>
    /// A declaration is looked at once, for the first application of the attributes in it: here a class with
    /// several, of several names, and a field reached through two of the names.
    /// </summary>
    [Fact]
    public void ClassThatIsNotPartial_WithSeveralAttributesThatNeedIt_IsReportedOnce()
    {
        const string declarations =
            """
            public class Item : ViewModelBase
            {
                [ObservableProperty]
                [NotifyPropertyChangedFor(nameof(Total))]
                private int count;

                [ObservableProperty]
                private int price;

                public int Total => 1;

                [RelayCommand]
                private void Save()
                {
                }
            }
            """;

        var ids = GetGeneratorDiagnosticIdsForAvaloniaConsumer("namespace TestNamespace;\r\n\r\n" + declarations);

        ids.Count(x => x == "AtcXamlToolkit0002").Should().Be(1);
    }

    /// <summary>
    /// The class is looked at once, for its first [NotifyPropertyChangedFor]: each wrong name is reported once.
    /// </summary>
    [Fact]
    public void NotifyPropertyChangedFor_TwoFieldsNamingWhatIsNotThere_AreReportedOnceEach()
    {
        const string declarations =
            """
            public partial class Item : ViewModelBase
            {
                [ObservableProperty]
                [NotifyPropertyChangedFor("Missing")]
                private int count;

                [ObservableProperty]
                [NotifyPropertyChangedFor("Absent")]
                private int price;
            }
            """;

        var ids = GetGeneratorDiagnosticIdsForAvaloniaConsumer("namespace TestNamespace;\r\n\r\n" + declarations);

        ids.Count(x => x == "AtcXamlToolkit0005").Should().Be(2);
    }

    /// <summary>
    /// An attribute on a field of several variables is on each of them, and reported once.
    /// </summary>
    [Fact]
    public void DefaultValue_OnAFieldOfTwoVariables_IsReportedOnce()
    {
        const string declarations =
            "public partial class Item : global::Avalonia.Controls.UserControl { [StyledProperty(DefaultValue = PropertyDefaultValueConstants.NaN)] private uint count, total; }";

        var ids = GetGeneratorDiagnosticIdsForAvaloniaConsumer(
            "using Atc.XamlToolkit;\r\nusing Atc.XamlToolkit.Controls.Attributes;\r\n\r\nnamespace TestNamespace;\r\n\r\n" + declarations);

        ids.Count(x => x == "AtcXamlToolkit0028").Should().Be(1);
    }

    /// <summary>
    /// A class declared in parts is reported once, at the first part that carries the attribute.
    /// </summary>
    [Fact]
    public void NotifyOnCultureChange_InAClassOfTwoPartsThatCannotFollowTheCulture_IsReportedOnce()
    {
        const string declarations =
            """
            public partial class Item
            {
                [NotifyOnCultureChange]
                public string Title => "x";
            }

            public partial class Item
            {
                [NotifyOnCultureChange]
                public string Subtitle => "y";
            }
            """;

        var inputCode = "namespace TestNamespace;\r\n\r\n" + declarations;

        var diagnostic = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode)
            .Should()
            .ContainSingle(x => x.Id == "AtcXamlToolkit0023")
            .Subject;

        diagnostic.Location.SourceSpan.Start.Should().BeLessThan(inputCode.LastIndexOf("public partial class Item", StringComparison.Ordinal));
    }

    /// <summary>
    /// How often the transform of a pipeline the generators build for the attributes is called, per class.
    /// </summary>
    private static Dictionary<string, int> CountTransformCalls(
        ImmutableArray<string> attributeMetadataNames,
        params string[] inputCodes)
    {
        var counter = new TransformCallCounter(attributeMetadataNames);

        CSharpGeneratorDriver
            .Create(counter)
            .RunGenerators(CreateCompilation(inputCodes), TestContext.Current.CancellationToken);

        return counter.Calls;
    }

    private sealed class TransformCallCounter(ImmutableArray<string> attributeMetadataNames) : IIncrementalGenerator
    {
        public Dictionary<string, int> Calls { get; } = new(StringComparer.Ordinal);

        public void Initialize(
            IncrementalGeneratorInitializationContext context)
        {
            var models = context.SyntaxProvider.CreateOnePerClass(
                attributeMetadataNames,
                transform: (classSymbol, _, _) =>
                {
                    Calls[classSymbol.Name] = Calls.GetValueOrDefault(classSymbol.Name) + 1;
                    return classSymbol.Name;
                },
                targetTrackingName: "Counter.SemanticTarget",
                deduplicatedTrackingName: "Counter.Deduplicated",
                getHintName: static name => name,
                withHintName: static (_, hintName) => hintName);

            context.RegisterSourceOutput(models, static (_, _) => { });
        }
    }
}