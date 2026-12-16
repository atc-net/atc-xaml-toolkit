namespace Atc.XamlToolkit.WpfSample.SourceGeneratorTesting;

/// <summary>
/// A view model derived from one with async commands: its generated DisposeCommands() overrides the base class's one and
/// calls it, and a command with the name of a command of the base class is generated with 'new'
/// (AtcXamlToolkit0038, which a #pragma suppresses as it is reported in this file).
/// </summary>
public sealed partial class TestInheritedCommandsViewModel : TestInheritedCommandsBaseViewModel
{
    [RelayCommand]
    public Task Export()
    {
        Status = "Exported";
        return Task.CompletedTask;
    }

#pragma warning disable AtcXamlToolkit0038
    [RelayCommand(SupportsCancellation = true)]
    public new Task Refresh(CancellationToken cancellationToken)
    {
        Status = "Refreshed again";
        return Task.Delay(1, cancellationToken);
    }
#pragma warning restore AtcXamlToolkit0038
}