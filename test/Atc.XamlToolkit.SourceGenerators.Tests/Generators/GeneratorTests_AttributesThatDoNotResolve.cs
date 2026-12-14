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

                [@RelayCommand(ParameterValue = -1, CanExecute = nameof(CanSave))]
                public void Move(int steps)
                {
                }

                [@RelayCommand(AutoSetIsBusy = true, SupportsCancellation = true, GenerateDocumentation = true)]
                public Task LoadAsync(CancellationToken cancellationToken)
                    => Task.CompletedTask;

                public bool CanSave() => true;

                [@ObservableProperty("FullName", DependentPropertyNames = [nameof(Display)], AfterChangedCallback = nameof(OnNameChanged), BroadcastOnChange = true, SetterAccessModifier = PropertyAccessModifier.Protected)]
                private string name = string.Empty;

                [@ObservableProperty(UseIsDirty = false)]
                [@NotifyPropertyChangedFor(nameof(Display), nameof(FullName))]
                private int age;

                [@ObservableProperty(DependentCommandNames = [nameof(StoreCommand)], BeforeChangedCallback = "Log(\"before\")", IsRequired = true, GeneratePartialHooks = true, GenerateDocumentation = true)]
                [@NotifyCanExecuteChangedFor(nameof(PickCommand), nameof(MoveCommand))]
                private string title = string.Empty;

                public string Display => FullName + age;

                private void OnNameChanged()
                {
                }

                private void Log(string message)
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
                [@DependencyProperty(DefaultValue = 18.0, PropertyChangedCallback = nameof(OnSizeChanged), Flags = FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure, DefaultUpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged)]
                private double size;

                [@DependencyProperty(DefaultValue = "Hello \"you\"", Category = "Text", Description = "The greeting")]
                private string greeting;

                [@DependencyProperty(DefaultValue = Visibility.Collapsed)]
                private Visibility shown;

                [@DependencyProperty(DefaultValue = -1, IsReadOnly = true, PropertyKeyAccessModifier = PropertyAccessModifier.Internal, GenerateDocumentation = true)]
                private int count;

                [@DependencyProperty(DefaultValue = ''', SetterAccessModifier = PropertyAccessModifier.Protected, GeneratePartialHooks = true, ValidateValueCallback = nameof(IsValidLetter))]
                private char letter;

                [@DependencyProperty(DefaultValue = "Text", MetadataType = DependencyPropertyMetadataType.UIPropertyMetadata, IsAnimationProhibited = true, PropertyName = "Body")]
                private object content;

                [@DependencyProperty(DefaultValueExpression = "new global::System.Collections.Generic.List<int>()", GenerateCoerceHook = true, AccessModifier = PropertyAccessModifier.Internal, GenerateClrAccessors = false)]
                private List<int> items;

                private static void OnSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
                {
                }

                private static bool IsValidLetter(object value) => true;
            }
            """;

        AssertSameCodeAsWithResolvedAttributes<FrameworkElementGenerator>(inputCode);
    }

    [Fact]
    public void AttachedProperty_Wpf_GeneratesTheSameCodeAsWithResolvedAttributes()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            [@AttachedProperty<double>("CornerSize", DefaultValue = 4.0, NullElementHandling = NullElementHandling.ThrowArgumentNullException, ElementParameterName = "target", Category = "Layout")]
            [@AttachedProperty<bool>("IsOn", DefaultValue = true, TargetType = typeof(string), BrowsableForTargetType = true, Description = "Says \"on\"")]
            public static partial class SizeHelper
            {
            }
            """;

        AssertSameCodeAsWithResolvedAttributes<FrameworkElementGenerator>(inputCode);
    }

    // A type in an attribute that does not resolve is copied as written, so the handler type is written with
    // the name the generated code gives it.
    [Fact]
    public void RoutedEvent_Wpf_GeneratesTheSameCodeAsWithResolvedAttributes()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class CustomButton : Button
            {
                [@RoutedEvent(RoutingStrategy.Tunnel, HandlerType = typeof(global::System.Windows.RoutedPropertyChangedEventHandler<double>), GenerateRaiseMethod = true, RaiseMethodAccessModifier = PropertyAccessModifier.Protected, GenerateDocumentation = true)]
                private static readonly RoutedEvent valueChanged;

                [@RoutedEvent(RoutingStrategy.Direct)]
                private static readonly RoutedEvent tap;

                [@RoutedEvent(HandlerType = typeof(global::System.EventHandler<global::System.Windows.RoutedPropertyChangedEventArgs<(int, string)>>))]
                private static readonly RoutedEvent pairChanged;
            }

            public static partial class DragHelper
            {
                [@RoutedEvent(GenerateHandlerMethods = false)]
                private static readonly RoutedEvent dropped;
            }
            """;

        AssertSameCodeAsWithResolvedAttributes<FrameworkElementGenerator>(inputCode);
    }

    [Fact]
    public void StyledProperty_Avalonia_GeneratesTheSameCodeAsWithResolvedAttributes()
    {
        const string inputCode =
            """
            namespace Avalonia
            {
                public class AvaloniaProperty { }

                public class AvaloniaObject { }

                public class AvaloniaPropertyChangedEventArgs { }
            }

            namespace TestNamespace
            {
                public partial class MyControl : Avalonia.AvaloniaObject
                {
                    [@StyledProperty(DefaultValue = 18.0, PropertyChangedCallback = nameof(OnSizeChanged), Category = "Layout")]
                    private double size;

                    [@StyledProperty(DefaultValue = "Hi \"there\"")]
                    private string greeting;

                    private static void OnSizeChanged(MyControl control, Avalonia.AvaloniaPropertyChangedEventArgs e)
                    {
                    }
                }
            }
            """;

        AssertSameCodeAsWithResolvedAttributes<FrameworkElementGenerator>(inputCode);
    }

    [Fact]
    public void StyledAndAttachedProperty_AvaloniaRegistrationOptions_GenerateTheSameCodeAsWithResolvedAttributes()
    {
        const string inputCode =
            """
            namespace Avalonia
            {
                public class AvaloniaProperty { }

                public class AvaloniaObject { }

                public class AvaloniaPropertyChangedEventArgs { }
            }

            namespace Avalonia.Data
            {
                public enum BindingMode { Default, OneWay, TwoWay, OneTime, OneWayToSource }
            }

            namespace TestNamespace
            {
                using Atc.XamlToolkit;
                using Avalonia.Data;

                public class Host : Avalonia.AvaloniaObject
                {
                }

                public partial class MyControl : Avalonia.AvaloniaObject
                {
                    [@StyledProperty(Inherits = true, DefaultBindingMode = BindingMode.TwoWay, CoerceValueCallback = nameof(CoerceSize), ValidateValueCallback = nameof(IsValidSize), EnableDataValidation = true)]
                    private double size;

                    [@AttachedProperty(TargetType = typeof(global::TestNamespace.Host), NullElementHandling = NullElementHandling.ThrowArgumentNullException, ElementParameterName = "host", Inherits = true, DefaultBindingMode = BindingMode.OneWayToSource)]
                    private static int column;

                    private static double CoerceSize(Avalonia.AvaloniaObject sender, double value) => value;

                    private static bool IsValidSize(double value) => true;
                }
            }
            """;

        AssertSameCodeAsWithResolvedAttributes<FrameworkElementGenerator>(inputCode);

        var (code, _) = Generate<FrameworkElementGenerator>(inputCode.Replace(Placeholder, "Missing.", StringComparison.Ordinal));
        Assert.Contains("inherits: true,", code, StringComparison.Ordinal);
        Assert.Contains("defaultBindingMode: global::Avalonia.Data.BindingMode.TwoWay,", code, StringComparison.Ordinal);
        Assert.Contains("enableDataValidation: true);", code, StringComparison.Ordinal);
        Assert.Contains("defaultBindingMode: global::Avalonia.Data.BindingMode.OneWayToSource);", code, StringComparison.Ordinal);
        Assert.Contains("Host host)", code, StringComparison.Ordinal);
        Assert.Contains("ThrowIfNull(host)", code, StringComparison.Ordinal);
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

                public string Nickname { get; set; } = string.Empty;

                public void Reset()
                {
                }
            }

            [@ObservableDtoViewModel(typeof(Person), IgnorePropertyNames = [nameof(Person.Id), "Nickname"], IgnoreMethodNames = [nameof(Person.Reset)], UseIsDirty = false, EnableValidationOnPropertyChanged = true, EnableValidationOnInit = true)]
            public partial class PersonViewModel : ViewModelBase
            {
            }
            """;

        AssertSameCodeAsWithResolvedAttributes<ObservableDtoViewModelGenerator>(inputCode);
    }

    [Fact]
    public void ObservableDtoViewModel_UseIsDirtyWithoutViewModelBase_ReportsTheSameDiagnostic()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public class Person
            {
                public string FirstName { get; set; } = string.Empty;
            }

            [@ObservableDtoViewModel(typeof(Person), UseIsDirty = true)]
            public partial class PersonViewModel : ObservableObject
            {
            }
            """;

        AssertSameCodeAsWithResolvedAttributes<ObservableDtoViewModelGenerator>(inputCode, "AtcXamlToolkit0013");
    }

    private static void AssertSameCodeAsWithResolvedAttributes<TGenerator>(
        string inputCode,
        params string[] expectedDiagnosticIds)
        where TGenerator : IIncrementalGenerator, new()
    {
        var resolved = Generate<TGenerator>(inputCode.Replace(Placeholder, string.Empty, StringComparison.Ordinal));
        var unresolved = Generate<TGenerator>(inputCode.Replace(Placeholder, "Missing.", StringComparison.Ordinal));

        Assert.NotEmpty(resolved.Code);
        Assert.Equal(expectedDiagnosticIds, resolved.DiagnosticIds);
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