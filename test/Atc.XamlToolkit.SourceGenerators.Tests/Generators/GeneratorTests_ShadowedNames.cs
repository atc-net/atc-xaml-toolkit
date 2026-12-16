namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// A type in the consumer's namespace wins over a using directive, and a namespace of the
/// consumer wins over a root namespace of the same name: generated code must name the types
/// it uses so that neither can take their place.
/// </summary>
public sealed class GeneratorTests_ShadowedNames : GeneratorTestBase
{
    /// <summary>
    /// Every type the consumer code itself names is written with global::, so that only the
    /// generated code is put to the test by a type or namespace that takes over a name.
    /// </summary>
    private const string ConsumerCode =
        """
        using Atc.XamlToolkit.Controls.Attributes;
        using Atc.XamlToolkit.Mvvm;

        namespace Contoso.App;

        public partial class ShowcaseViewModel : global::Atc.XamlToolkit.Mvvm.ViewModelBase
        {
            [ObservableProperty(BroadcastOnChange = true)]
            private string name = string.Empty;

            [ObservableProperty]
            [NotifyDataErrorInfo]
            [global::System.ComponentModel.DataAnnotations.Required]
            private string email = string.Empty;

            [ObservableProperty]
            private global::Avalonia.Layout.Orientation orientation;

            [ObservableProperty]
            private global::System.Collections.Generic.List<string> tags = new();

            [ComputedProperty]
            public string Summary => Name + Email;

            [RelayCommand]
            private void Save()
            {
            }

            [RelayCommand(CanExecute = nameof(CanRename))]
            private void Rename(string text)
            {
            }

            private bool CanRename(string text) => text.Length > 0;

            [RelayCommand(AutoSetIsBusy = true, SupportsCancellation = true)]
            private global::System.Threading.Tasks.Task LoadAsync(global::System.Threading.CancellationToken cancellationToken)
                => global::System.Threading.Tasks.Task.Delay(1, cancellationToken);

            [RelayCommand(ExecuteOnBackgroundThread = true)]
            private void Compute()
            {
            }
        }

        [INotifyPropertyChanged]
        public partial class Item
        {
            [ObservableProperty]
            private int count;
        }

        public class Person
        {
            public string Name { get; set; } = string.Empty;

            public global::Avalonia.Layout.Orientation Direction { get; set; }
        }

        [ObservableDtoViewModel(typeof(Person))]
        public partial class PersonViewModel : global::Atc.XamlToolkit.Mvvm.ViewModelBase
        {
            [RelayCommand]
            private void Reset()
            {
            }
        }

        public partial class Gauge : global::Avalonia.Controls.UserControl
        {
            [StyledProperty(PropertyChangedCallback = nameof(OnLevelChanged))]
            private int level;

            [StyledProperty]
            private bool isActive;

            [StyledProperty]
            private global::Avalonia.Layout.Orientation direction;

            [RelayCommand]
            private void Reset()
            {
            }

            private static void OnLevelChanged(
                global::Avalonia.AvaloniaObject d,
                global::Avalonia.AvaloniaPropertyChangedEventArgs e)
            {
            }
        }

        public partial class Highlighter : global::Avalonia.AvaloniaObject
        {
            [AttachedProperty]
            private static bool isHighlighted;
        }
        """;

    [Fact]
    public void ConsumerCode_WithoutAnyNameTakenOver_Compiles()
        => AssertCompilesWithAllGenerators(ConsumerCode);

    [Theory]
    [InlineData("public sealed class Task { }")]
    [InlineData("public sealed class CancellationToken { }")]
    [InlineData("public sealed class CancellationTokenSource { }")]
    [InlineData("public sealed class IRelayCommand { }")]
    [InlineData("public sealed class IRelayCommand<T> { }")]
    [InlineData("public sealed class IRelayCommandAsync { }")]
    [InlineData("public sealed class RelayCommand { }")]
    [InlineData("public sealed class RelayCommand<T> { }")]
    [InlineData("public sealed class RelayCommandAsync { }")]
    [InlineData("public sealed class Dispatcher { }")]
    [InlineData("public sealed class DispatcherPriority { }")]
    [InlineData("public sealed class Messenger { }")]
    [InlineData("public sealed class PropertyChangedMessage<T> { }")]
    [InlineData("public sealed class EqualityComparer<T> { }")]
    [InlineData("public interface INotifyPropertyChanged { }")]
    [InlineData("public sealed class PropertyChangedEventHandler { }")]
    [InlineData("public sealed class PropertyChangedEventArgs { }")]
    [InlineData("public sealed class Exception { }")]
    [InlineData("public sealed class AvaloniaProperty { }")]
    [InlineData("public sealed class AvaloniaObject { }")]
    [InlineData("public sealed class StyledProperty<T> { }")]
    [InlineData("public sealed class AttachedProperty<T> { }")]
    [InlineData("public sealed class Orientation { }")]
    [InlineData("public sealed class List<T> { }")]
    public void TypeOfTheConsumer_WithTheNameOfATypeTheGeneratedCodeUses_DoesNotBreakIt(
        string typeDeclaration)
        => AssertCompilesWithAllGenerators(
            ConsumerCode,
            $"namespace Contoso.App;\r\n\r\n{typeDeclaration}");

    [Theory]
    [InlineData("Avalonia")]
    [InlineData("System")]
    [InlineData("Atc")]
    public void NamespaceOfTheConsumer_WithTheNameOfARootNamespace_DoesNotBreakTheGeneratedCode(
        string namespaceName)
        => AssertCompilesWithAllGenerators(
            ConsumerCode,
            $"namespace Contoso.{namespaceName};\r\n\r\npublic sealed class Marker {{ }}");

    [Fact]
    public void StyledProperty_OfATypeWhoseNameIsAlsoInAnotherImportedNamespace_Compiles()
    {
        const string inputCode =
            """
            using Atc.XamlToolkit.Controls.Attributes;

            namespace Contoso.App;

            public partial class Map : global::Avalonia.Controls.UserControl
            {
                [StyledProperty]
                private global::System.Drawing.Point location;
            }
            """;

        AssertCompilesWithAllGenerators(inputCode);
    }

    /// <summary>
    /// An enum constant given to a command is written with the enum's name, here inside a
    /// namespace that has a namespace named like the enum's root namespace.
    /// </summary>
    /// <param name="parameterArgument">The ParameterValue or ParameterValues argument of the <c>[RelayCommand]</c>.</param>
    /// <param name="parameters">The parameters of the command method, which take the values.</param>
    [Theory]
    [InlineData("ParameterValue = global::Contoso.Models.Direction.Left", "global::Contoso.Models.Direction direction")]
    [InlineData("ParameterValues = [global::Contoso.Models.Direction.Right, 2]", "global::Contoso.Models.Direction direction, int steps")]
    [InlineData("ParameterValue = global::Contoso.Models.Sides.Left | global::Contoso.Models.Sides.Top", "global::Contoso.Models.Sides sides")]
    [InlineData("ParameterValue = (global::Contoso.Models.Direction)7", "global::Contoso.Models.Direction direction")]
    public void RelayCommand_EnumParameterValue_WhenANamespaceOfTheConsumerHasTheNameOfTheEnumsRootNamespace_Compiles(
        string parameterArgument,
        string parameters)
        => AssertCompilesWithAllGenerators(
            $$"""
            using Atc.XamlToolkit.Mvvm;

            namespace Contoso.App;

            public partial class TurnViewModel : global::Atc.XamlToolkit.Mvvm.ViewModelBase
            {
                [RelayCommand({{parameterArgument}})]
                private void Turn({{parameters}})
                {
                }
            }
            """,
            """
            namespace Contoso.Models;

            public enum Direction
            {
                Left,
                Right,
            }

            [global::System.Flags]
            public enum Sides
            {
                None = 0,
                Left = 1,
                Top = 2,
            }
            """,
            "namespace Contoso.App.Contoso;\r\n\r\npublic sealed class Marker { }");

    /// <summary>
    /// The default value of a FontFamily property is written as a new FontFamily, so it names
    /// the property's own type.
    /// </summary>
    /// <param name="fieldType">The type of the field: Avalonia's FontFamily, nullable or not.</param>
    [Theory]
    [InlineData("global::Avalonia.Media.FontFamily")]
    [InlineData("global::Avalonia.Media.FontFamily?")]
    public void StyledProperty_FontFamilyWithDefaultValue_WhenTheConsumerHasATypeOfTheSameName_Compiles(
        string fieldType)
        => AssertCompilesWithAllGenerators(
            $$"""
            using Atc.XamlToolkit.Controls.Attributes;

            namespace Contoso.App;

            public sealed class FontFamily
            {
            }

            public partial class CodeView : global::Avalonia.Controls.UserControl
            {
                [StyledProperty(DefaultValue = "Consolas")]
                private {{fieldType}} codeFont;
            }
            """);
}