namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// Attributes that used to generate nothing and report nothing: [RelayCommand] in a class neither
/// generator handled, [ObservableDtoViewModel] without a toolkit base class, and [RelayCommand] in a
/// library without a platform package.
/// </summary>
public sealed class GeneratorTests_SilentAttributes : GeneratorTestBase
{
    [Fact]
    public void RelayCommand_InAnAvaloniaWindowAndTemplatedControl_GeneratesTheCommands()
    {
        const string inputCode =
            """
            using Avalonia.Controls;
            using Avalonia.Controls.Primitives;

            namespace TestNamespace;

            public partial class MainWindow : Window
            {
                [RelayCommand]
                private void Save()
                {
                }

                public object UseIt() => SaveCommand;
            }

            public partial class Card : TemplatedControl
            {
                [RelayCommand]
                private Task LoadAsync() => Task.CompletedTask;

                // The generator for controls keeps "Async" in the command name.
                public object UseIt() => LoadAsyncCommand;
            }
            """;

        AssertCompilesWithAllGenerators(inputCode);
    }

    [Fact]
    public void RelayCommand_InAWinUIWindow_GeneratesTheCommand()
    {
        // A WinUI 3 Window is not a DependencyObject; this stands in for it.
        const string winUIWindow =
            """
            namespace Microsoft.UI.Xaml;

            public class Window
            {
            }
            """;

        const string inputCode =
            """
            namespace TestNamespace;

            public partial class MainWindow : Microsoft.UI.Xaml.Window
            {
                [RelayCommand]
                private void Save()
                {
                }

                public object UseIt() => SaveCommand;
            }
            """;

        AssertCompilesWithAllGenerators(winUIWindow, inputCode);
    }

    [Fact]
    public void RelayCommand_InAnAvaloniaWindowWithINotifyPropertyChanged_IsGeneratedOnce()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class MainWindow : Avalonia.Controls.Window
            {
                [RelayCommand]
                private void Save()
                {
                }
            }

            [INotifyPropertyChanged]
            public partial class Panel : Avalonia.Controls.Window
            {
                [RelayCommand]
                private void Close()
                {
                }
            }
            """;

        var sources = GetSourcesGeneratedForAvaloniaConsumer(inputCode);

        sources.Count(x => x.Contains("SaveCommand =>", StringComparison.Ordinal)).Should().Be(1);
        sources.Count(x => x.Contains("CloseCommand =>", StringComparison.Ordinal)).Should().Be(1);
    }

    [Theory]
    [InlineData(
        """
        public partial class OrderViewModel : System.ComponentModel.INotifyPropertyChanged
        {
            public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

            [RelayCommand]
            private void Save()
            {
            }
        }
        """)]
    [InlineData(
        """
        public static partial class Commands
        {
            [RelayCommand]
            private static void Save()
            {
            }
        }
        """)]
    public void RelayCommand_InAClassNoGeneratorHandles_IsReported(
        string classCode)
    {
        var diagnosticIds = GetGeneratorDiagnosticIdsForAvaloniaConsumer($"namespace TestNamespace;{Environment.NewLine}{classCode}");

        diagnosticIds.Should().Contain("AtcXamlToolkit0024");
    }

    [Theory]
    [InlineData("public partial class OrderViewModel : ViewModelBase")]
    [InlineData("[INotifyPropertyChanged] public partial class OrderViewModel")]
    [InlineData("public partial class OrderHelper")]
    [InlineData("public partial class OrderWindow : Avalonia.Controls.Window")]
    [InlineData("public partial class OrderControl : Avalonia.Controls.UserControl")]
    public void RelayCommand_InAClassAGeneratorHandles_IsNotReported(
        string classHeader)
    {
        var diagnosticIds = GetGeneratorDiagnosticIdsForAvaloniaConsumer(
            $$"""
              namespace TestNamespace;

              {{classHeader}}
              {
                  [RelayCommand]
                  private void Save()
                  {
                  }
              }
              """);

        diagnosticIds.Should().NotContain("AtcXamlToolkit0024");
    }

    [Theory]
    [InlineData("public partial class PersonViewModel")]
    [InlineData("public partial class PersonViewModel : System.Collections.ObjectModel.Collection<string>")]
    public void ObservableDtoViewModel_WithoutAToolkitBaseClass_IsReported(
        string classHeader)
    {
        var diagnosticIds = GetGeneratorDiagnosticIdsForAvaloniaConsumer(
            $$"""
              namespace TestNamespace;

              public class Person
              {
                  public string Name { get; set; } = string.Empty;
              }

              [ObservableDtoViewModel(typeof(Person))]
              {{classHeader}}
              {
              }
              """);

        diagnosticIds.Should().Contain("AtcXamlToolkit0025");
    }

    [Fact]
    public void ObservableDtoViewModel_OnAClassThatIsNotPartial_IsReported()
    {
        var diagnosticIds = GetGeneratorDiagnosticIdsForAvaloniaConsumer(
            """
            namespace TestNamespace;

            public class Person
            {
                public string Name { get; set; } = string.Empty;
            }

            [ObservableDtoViewModel(typeof(Person))]
            public class PersonViewModel : ViewModelBase
            {
            }
            """);

        diagnosticIds.Should().Contain("AtcXamlToolkit0002");
    }

    [Fact]
    public void MissingPartial_OnAClassWithViewModelAndFrameworkElementAttributes_IsReportedOnce()
    {
        var diagnosticIds = GetGeneratorDiagnosticIdsForAvaloniaConsumer(
            """
            namespace TestNamespace;

            public class Card : Avalonia.Controls.Primitives.TemplatedControl
            {
                [Atc.XamlToolkit.Controls.Attributes.StyledProperty]
                private string title = string.Empty;

                [RelayCommand]
                private void Save()
                {
                }
            }
            """);

        diagnosticIds.Count(x => x == "AtcXamlToolkit0002").Should().Be(1);
    }

    [Fact]
    public void ObservableDtoViewModel_WithAViewModelBase_IsNotReported()
    {
        var diagnosticIds = GetGeneratorDiagnosticIdsForAvaloniaConsumer(
            """
            namespace TestNamespace;

            public class Person
            {
                public string Name { get; set; } = string.Empty;
            }

            [ObservableDtoViewModel(typeof(Person))]
            public partial class PersonViewModel : ViewModelBase
            {
            }
            """);

        diagnosticIds.Should().NotContain("AtcXamlToolkit0025");
        diagnosticIds.Should().NotContain("AtcXamlToolkit0002");
    }

    [Fact]
    public void RelayCommand_InALibraryWithoutAPlatformPackage_IsReportedAndCompiles()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class OrderViewModel : ViewModelBase
            {
                [ObservableProperty]
                private string name = string.Empty;

                [RelayCommand(AutoSetIsBusy = true)]
                private Task SaveAsync() => Task.CompletedTask;

                [RelayCommand]
                private void Close()
                {
                }
            }

            public partial class OrderHelper
            {
                [RelayCommand]
                private void Print()
                {
                }
            }
            """;

        var (problems, diagnosticIds) = CompileWithAllGeneratorsForCoreOnlyConsumer(inputCode);

        problems.Should().BeEmpty();
        diagnosticIds.Should().Contain("AtcXamlToolkit0026");
        diagnosticIds.Should().NotContain("AtcXamlToolkit0024");
    }
}