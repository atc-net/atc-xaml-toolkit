namespace Atc.XamlToolkit.WpfSample.SourceGeneratorTesting;

/// <summary>
/// A view model other view models derive from, with async commands: its generated DisposeCommands() is virtual.
/// </summary>
public partial class TestInheritedCommandsBaseViewModel : ViewModelBase
{
    [ObservableProperty]
    private string status = string.Empty;

    [RelayCommand]
    public Task Load()
    {
        Status = "Loaded";
        return Task.CompletedTask;
    }

    [RelayCommand(SupportsCancellation = true)]
    public Task Refresh(CancellationToken cancellationToken)
    {
        Status = "Refreshed";
        return Task.Delay(1, cancellationToken);
    }
}