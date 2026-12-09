namespace Atc.XamlToolkit.WinUI.Tests.XUnitTestTypes;

/// <summary>
/// A command that records the parameter of every execution.
/// </summary>
internal sealed class RecordingCommand : ICommand
{
    public event EventHandler? CanExecuteChanged
    {
        add
        {
            // CanExecute does not change while a test runs, so there is nothing to raise.
        }

        remove
        {
            // Nothing was added.
        }
    }

    public bool CanExecuteResult { get; set; } = true;

    public List<object?> Parameters { get; } = [];

    public bool CanExecute(object? parameter)
        => CanExecuteResult;

    public void Execute(object? parameter)
        => Parameters.Add(parameter);
}