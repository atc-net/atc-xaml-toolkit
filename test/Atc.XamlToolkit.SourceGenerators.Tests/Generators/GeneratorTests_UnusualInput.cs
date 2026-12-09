namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// Unusual attribute input must not make a generator throw: an exception in a generator
/// takes the generated code of every class in the project with it.
/// </summary>
public sealed class GeneratorTests_UnusualInput : GeneratorTestBase
{
    private const string Usings =
        """
        using Atc.XamlToolkit.Command;
        using Atc.XamlToolkit.Mvvm;

        namespace TestNamespace;

        """;

    [Theory]
    [InlineData("[ObservableProperty(null!)]")]
    [InlineData("[ObservableProperty(\" \")]")]
    [InlineData("[ObservableProperty(DependentPropertyNames = null)]")]
    [InlineData("[ObservableProperty(DependentCommandNames = null)]")]
    [InlineData("[ObservableProperty(BeforeChangedCallback = \" \")]")]
    [InlineData("[ObservableProperty(AfterChangedCallback = \" \")]")]
    [InlineData("[ObservableProperty(AfterChangedCallback = \"\")]")]
    [InlineData("[ObservableProperty(AfterChangedCallback = \"\\n\")]")]
    [InlineData("[ObservableProperty(BeforeChangedCallback = \"\\r\\n  \\r\\n\")]")]
    [InlineData("[ObservableProperty(AfterChangedCallback = \"\\\"\\\"\\n\")]")]
    [InlineData("[ObservableProperty, NotifyPropertyChangedFor(null!)]")]
    [InlineData("[ObservableProperty, NotifyPropertyChangedFor(nameof(Other), null!)]")]
    [InlineData("[ObservableProperty, NotifyCanExecuteChangedFor(null!)]")]
    public void ObservableProperty_WithUnusualInput_GeneratesCodeThatCompiles(
        string attributes)
    {
        var inputCode = Usings +
            $$"""
            public partial class Vm : ViewModelBase
            {
                {{attributes}}
                private string name = string.Empty;

                [ObservableProperty]
                private string other = string.Empty;
            }

            public static class Reader
            {
                public static string Read(Vm vm) => vm.Name + vm.Other;
            }
            """;

        AssertCompilesWithAllGenerators(inputCode);
    }

    [Fact]
    public void NotifyPropertyChangedFor_WithANullBesideAName_StillNotifiesTheName()
    {
        const string inputCode = Usings +
            """
            public partial class Vm : ViewModelBase
            {
                [ObservableProperty, NotifyPropertyChangedFor(nameof(Other), null!)]
                private string name = string.Empty;

                public string Other => name;
            }
            """;

        var generatedSource = GetSourcesGeneratedForAvaloniaConsumer(inputCode)
            .Single(source => source.Contains("partial class Vm", StringComparison.Ordinal));

        generatedSource.Should().Contain("RaisePropertyChanged(nameof(Other));");
    }

    [Theory]
    [InlineData("[RelayCommand(null!)]")]
    [InlineData("[RelayCommand(\"\")]")]
    [InlineData("[RelayCommand(CanExecute = null)]")]
    [InlineData("[RelayCommand(CanExecute = \" \")]")]
    public void RelayCommand_WithUnusualInput_GeneratesCodeThatCompiles(
        string attribute)
    {
        var inputCode = Usings +
            $$"""
            public partial class Vm : ViewModelBase
            {
                {{attribute}}
                private void Save()
                {
                }
            }

            public static class Reader
            {
                public static IRelayCommand Read(Vm vm) => vm.SaveCommand;
            }
            """;

        AssertCompilesWithAllGenerators(inputCode);
    }

    [Theory]
    [InlineData("IgnorePropertyNames = null")]
    [InlineData("IgnoreMethodNames = null")]
    public void ObservableDtoViewModel_WithANullIgnoreList_GeneratesCodeThatCompiles(
        string option)
    {
        var inputCode = Usings +
            $$"""
            public class Person
            {
                public string Name { get; set; } = string.Empty;
            }

            [ObservableDtoViewModel(typeof(Person), {{option}})]
            public partial class PersonViewModel : ViewModelBase
            {
            }

            public static class Reader
            {
                public static string Read(PersonViewModel vm) => vm.Name;
            }
            """;

        AssertCompilesWithAllGenerators(inputCode);
    }

    [Fact]
    public void ViewModels_WhoseNamesDifferOnlyInCase_BothGetTheirCode()
    {
        const string inputCode = Usings +
            """
            public partial class Vm : ViewModelBase
            {
                [ObservableProperty]
                private string name = string.Empty;
            }

            public partial class VM : ViewModelBase
            {
                [ObservableProperty]
                private string title = string.Empty;
            }

            public static class Reader
            {
                public static string Read(Vm first, VM second) => first.Name + second.Title;
            }
            """;

        AssertCompilesWithAllGenerators(inputCode);
    }

    [Fact]
    public void INotifyPropertyChangedClasses_WhoseNamesDifferOnlyInCase_BothGetTheirCode()
    {
        const string inputCode = Usings +
            """
            [INotifyPropertyChanged]
            public partial class Item
            {
            }

            [INotifyPropertyChanged]
            public partial class ITEM
            {
            }

            public static class Reader
            {
                public static void Read(Item first, ITEM second)
                {
                    first.PropertyChanged += (_, _) => { };
                    second.PropertyChanged += (_, _) => { };
                }
            }
            """;

        AssertCompilesWithAllGenerators(inputCode);
    }

    [Fact]
    public void DtoViewModels_WhoseNamesDifferOnlyInCase_BothGetTheirCode()
    {
        const string inputCode = Usings +
            """
            public class Person
            {
                public string Name { get; set; } = string.Empty;
            }

            [ObservableDtoViewModel(typeof(Person))]
            public partial class PersonViewModel : ViewModelBase
            {
            }

            [ObservableDtoViewModel(typeof(Person))]
            public partial class PersonViewmodel : ViewModelBase
            {
            }

            public static class Reader
            {
                public static string Read(PersonViewModel first, PersonViewmodel second) => first.Name + second.Name;
            }
            """;

        AssertCompilesWithAllGenerators(inputCode);
    }

    [Fact]
    public void Controls_WhoseNamesDifferOnlyInCase_BothGetTheirCode()
    {
        const string inputCode =
            """
            using Atc.XamlToolkit.Controls.Attributes;

            namespace TestNamespace;

            public partial class Gauge : Avalonia.Controls.UserControl
            {
                [StyledProperty]
                private int depth;
            }

            public partial class GAUGE : Avalonia.Controls.UserControl
            {
                [StyledProperty]
                private int width2;
            }

            public static class Reader
            {
                public static int Read(Gauge first, GAUGE second) => first.Depth + second.Width2;
            }
            """;

        AssertCompilesWithAllGenerators(inputCode);
    }
}