// ReSharper disable UnusedMemberInSuper.Global
namespace Atc.XamlToolkit.Command;

/// <summary>
/// A command that runs a delegate, and whose <see cref="ICommand.CanExecuteChanged"/> event can be raised on demand.
/// </summary>
/// <remarks>
/// Every command of the toolkit is an <see cref="IRelayCommand"/>: the generic commands through
/// <see cref="IRelayCommand{T}"/>, and the async commands through <see cref="IRelayCommandAsync"/>.
/// </remarks>
public interface IRelayCommand : ICommand
{
    /// <summary>
    /// Raises <see cref="ICommand.CanExecuteChanged"/>, so a bound control asks <see cref="ICommand.CanExecute"/> again.
    /// </summary>
    [SuppressMessage("Design", "CA1030:Use events where appropriate", Justification = "OK.")]
    void RaiseCanExecuteChanged();
}