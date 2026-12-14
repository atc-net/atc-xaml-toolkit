namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// In a library that references the core package and no platform package, such as view models shared by a WPF and
/// an Avalonia application, <c>[RelayCommand]</c> creates the portable commands of the core package, with code that
/// uses no platform type.
/// </summary>
public sealed class GeneratorTests_PortableCommands : GeneratorTestBase
{
    [Fact]
    public void RelayCommand_InALibraryWithoutAPlatformPackage_GeneratesCommandsThatCompile()
    {
        // Arrange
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

        // Act
        var (problems, diagnosticIds) = CompileWithAllGeneratorsForCoreOnlyConsumer(inputCode);

        // Assert
        problems.Should().BeEmpty();
        diagnosticIds.Should().NotContain("AtcXamlToolkit0026");
        diagnosticIds.Should().NotContain("AtcXamlToolkit0024");
    }

    [Fact]
    public void RelayCommand_InALibraryWithoutAPlatformPackage_UsesThePortableTypesAndNoPlatformType()
    {
        // Arrange
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class OrderViewModel : ViewModelBase
            {
                [RelayCommand(AutoSetIsBusy = true, SupportsCancellation = true)]
                private Task SaveAsync(CancellationToken cancellationToken) => Task.Delay(10, cancellationToken);

                [RelayCommand(AutoSetIsBusy = true)]
                private void Close()
                {
                }

                [RelayCommand(CanExecute = nameof(CanSelect))]
                private void Select(int index)
                {
                }

                [RelayCommand(ExecuteOnBackgroundThread = true, AutoSetIsBusy = true)]
                private Task LoadAsync(string id) => Task.CompletedTask;

                private bool CanSelect(int index) => index >= 0;
            }
            """;

        // Act
        var source = string.Join(Environment.NewLine, GetSourcesGeneratedForCoreOnlyConsumer(inputCode));

        // Assert
        source.Should().Contain("new global::Atc.XamlToolkit.Command.PortableRelayCommandAsync(");
        source.Should().Contain("new global::Atc.XamlToolkit.Command.PortableRelayCommandAsync<string>(");
        source.Should().Contain("new global::Atc.XamlToolkit.Command.PortableRelayCommand(");
        source.Should().Contain("new global::Atc.XamlToolkit.Command.PortableRelayCommand<int>(");
        source.Should().Contain(".ConfigureAwait(true);");
        source.Should().NotContain("Command.RelayCommand");
        source.Should().NotContain("System.Windows");
        source.Should().NotContain("Dispatcher");
        source.Should().NotContain(".ConfigureAwait(false);");
    }

    [Fact]
    public void RelayCommand_InADtoViewModelWithoutAPlatformPackage_UsesThePortableTypesAndCompiles()
    {
        // Arrange
        const string inputCode =
            """
            namespace TestNamespace;

            public class Person
            {
                public string Name { get; set; } = string.Empty;
            }

            [ObservableDtoViewModel(typeof(Person))]
            public partial class PersonViewModel : ViewModelBase
            {
                [RelayCommand(AutoSetIsBusy = true, SupportsCancellation = true)]
                private Task Save(CancellationToken cancellationToken) => Task.Delay(10, cancellationToken);

                [RelayCommand]
                private void Close()
                {
                }
            }
            """;

        // Act
        var (problems, diagnosticIds) = CompileWithAllGeneratorsForCoreOnlyConsumer(inputCode);
        var source = string.Join(Environment.NewLine, GetSourcesGeneratedForCoreOnlyConsumer(inputCode));

        // Assert
        problems.Should().BeEmpty();
        diagnosticIds.Should().NotContain("AtcXamlToolkit0026");
        source.Should().Contain("new global::Atc.XamlToolkit.Command.PortableRelayCommandAsync(");
        source.Should().Contain("new global::Atc.XamlToolkit.Command.PortableRelayCommand(");
        source.Should().Contain(".ConfigureAwait(true);");
        source.Should().NotContain("System.Windows");
        source.Should().NotContain("Dispatcher");
    }

    [Fact]
    public void RelayCommand_WithoutAnyCommandTypes_IsReportedAndCompiles()
    {
        // Arrange: stand-ins of the toolkit with the attribute and no command type, as an Atc.XamlToolkit
        // older than the generator.
        const string inputCode =
            """
            namespace Atc.XamlToolkit.Mvvm
            {
                [System.AttributeUsage(System.AttributeTargets.Method)]
                public sealed class RelayCommandAttribute : System.Attribute
                {
                }
            }

            namespace Atc.XamlToolkit.Command
            {
                public interface IRelayCommand
                {
                }
            }

            namespace TestNamespace
            {
                public partial class OrderHelper
                {
                    [RelayCommand]
                    private void Print()
                    {
                    }
                }
            }
            """;

        // Act
        var (problems, diagnosticIds) = CompileWithAllGeneratorsWithoutTheToolkit(inputCode);

        // Assert
        problems.Should().BeEmpty();
        diagnosticIds.Should().Contain("AtcXamlToolkit0026");
    }

    [Fact]
    public void AutoSetIsBusy_InALibraryWithoutAPlatformPackage_SetsIsBusyOnTheContextTheCommandStartedOn()
    {
        // Arrange
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class OrderViewModel : ViewModelBase
            {
                public OrderViewModel()
                {
                    PropertyChanged += (_, e) =>
                    {
                        if (e.PropertyName == nameof(IsBusy))
                        {
                            IsBusyChanges.Add((IsBusy, Environment.CurrentManagedThreadId));
                        }
                    };
                }

                public TaskCompletionSource Gate { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

                public List<(bool Value, int ThreadId)> IsBusyChanges { get; } = [];

                [RelayCommand(AutoSetIsBusy = true)]
                private async Task Save()
                    => await Gate.Task.ConfigureAwait(false);
            }
            """;

        var assembly = EmitAndLoadForCoreOnlyConsumer(inputCode);
        var viewModelType = assembly.GetType("TestNamespace.OrderViewModel")!;
        viewModelType.GetProperty("SaveCommand").Should().NotBeNull(string.Join(Environment.NewLine, GetSourcesGeneratedForCoreOnlyConsumer(inputCode)));
        var viewModel = Activator.CreateInstance(viewModelType)!;
        var command = (Atc.XamlToolkit.Command.IRelayCommandAsync)viewModelType.GetProperty("SaveCommand")!.GetValue(viewModel)!;
        var gate = (TaskCompletionSource)viewModelType.GetProperty("Gate")!.GetValue(viewModel)!;
        var isBusyChanges = (List<(bool Value, int ThreadId)>)viewModelType.GetProperty("IsBusyChanges")!.GetValue(viewModel)!;
        var context = new QueueSynchronizationContext();
        var testThreadId = Environment.CurrentManagedThreadId;
        Task? run = null;

        QueueSynchronizationContext.With(context, () =>
        {
            // Act: the run ends on another thread, which completes the gate
            run = command.ExecuteAsync(parameter: null);
            var completer = new Thread(gate.SetResult);
            completer.Start();
            completer.Join();
            context.RunUntil(run);
        });

        // Assert
        run!.IsCompletedSuccessfully.Should().BeTrue();
        isBusyChanges.Should().Equal((true, testThreadId), (false, testThreadId));
        context.PostCount.Should().BePositive();
        command.IsExecuting.Should().BeFalse();
    }
}