namespace Atc.XamlToolkit.Wpf.Tests.Mvvm;

/// <summary>
/// Tests of <see cref="MainWindowViewModelBase.OnClosing"/> in a running WPF <see cref="Application"/>.
/// </summary>
/// <remarks>
/// A process can create only one <see cref="Application"/>, and other tests need there to be none. So each
/// scenario runs in a process of its own: the test starts this test program again for
/// <see cref="RunsTheScenarioInAProcessOfItsOwn"/>, which is skipped in every other run.
/// </remarks>
public sealed class MainWindowViewModelBaseApplicationTests
{
    private const int StillRunning = -1;
    private const string ScenarioVariable = "ATC_XAMLTOOLKIT_WPF_TESTS_SCENARIO";
    private const string ExpectedExitCodeVariable = "ATC_XAMLTOOLKIT_WPF_TESTS_EXPECTED_EXIT_CODE";

    [Theory]
    [InlineData(ApplicationScenario.AnotherWindowCloses, StillRunning)]
    [InlineData(ApplicationScenario.TheMainWindowCloses, LifecycleMainWindowViewModel.ExitCode)]
    [InlineData(ApplicationScenario.TheMainWindowsCloseIsCancelled, StillRunning)]
    [InlineData(ApplicationScenario.AWindowClosesWithoutAMainWindow, LifecycleMainWindowViewModel.ExitCode)]
    [InlineData(ApplicationScenario.TheExitCommandRuns, LifecycleMainWindowViewModel.ExitCode)]
    public async Task OnClosing_ShutsTheApplicationDown_OnlyForTheMainWindowOrTheExitCommand(
        ApplicationScenario scenario,
        int expectedExitCode)
    {
        // Act
        var (exitCode, output) = await TestProcess.RunAsync(
            typeof(MainWindowViewModelBaseApplicationTests),
            nameof(RunsTheScenarioInAProcessOfItsOwn),
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [ScenarioVariable] = scenario.ToString(),
                [ExpectedExitCodeVariable] = expectedExitCode.ToString(CultureInfo.InvariantCulture),
            },
            TestContext.Current.CancellationToken);

        // Assert
        Assert.True(exitCode == 0, output);
    }

    [Fact]
    public void RunsTheScenarioInAProcessOfItsOwn()
    {
        var scenario = Environment.GetEnvironmentVariable(ScenarioVariable);
        Assert.SkipWhen(
            scenario is null,
            $"Runs only in a process of its own, started by {nameof(OnClosing_ShutsTheApplicationDown_OnlyForTheMainWindowOrTheExitCommand)}.");

        // Arrange
        var expectedExitCode = int.Parse(Environment.GetEnvironmentVariable(ExpectedExitCodeVariable)!, CultureInfo.InvariantCulture);

        // Act
        var exitCode = RunInAnApplication(Enum.Parse<ApplicationScenario>(scenario));

        // Assert
        Assert.Equal(expectedExitCode, exitCode);
    }

    private static int RunInAnApplication(ApplicationScenario scenario)
    {
        var exitCode = 0;
        StaThreadRunner.Run(() =>
        {
            var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            application.Startup += (_, _) =>
            {
                Act(application, scenario);

                // Application.Shutdown is queued at Normal priority, so this runs only when the scenario left the app running
                _ = application.Dispatcher.BeginInvoke(
                    DispatcherPriority.Background,
                    () => application.Shutdown(StillRunning));
            };

            exitCode = application.Run();
        });

        return exitCode;
    }

    private static void Act(
        Application application,
        ApplicationScenario scenario)
    {
        // Called through the interface, as the code-behind of a window does
        IMainWindowViewModelBase sut = new LifecycleMainWindowViewModel();

        // WPF makes the first window of an application its main window
        var mainWindow = new Window();
        var otherWindow = new Window();
        Assert.Same(mainWindow, application.MainWindow);

        switch (scenario)
        {
            case ApplicationScenario.AnotherWindowCloses:
                sut.OnClosing(otherWindow, new CancelEventArgs());
                break;
            case ApplicationScenario.TheMainWindowCloses:
                sut.OnClosing(mainWindow, new CancelEventArgs());
                break;
            case ApplicationScenario.TheMainWindowsCloseIsCancelled:
                sut.OnClosing(mainWindow, new CancelEventArgs(cancel: true));
                break;
            case ApplicationScenario.AWindowClosesWithoutAMainWindow:
                application.MainWindow = null;
                sut.OnClosing(otherWindow, new CancelEventArgs());
                break;
            case ApplicationScenario.TheExitCommandRuns:
                sut.ApplicationExitCommand.Execute(parameter: null);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(scenario), scenario, message: null);
        }
    }
}