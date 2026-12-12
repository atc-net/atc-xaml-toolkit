// ReSharper disable UnusedMemberInSuper.Global
// ReSharper disable UnusedTypeParameter
namespace Atc.XamlToolkit.Command;

/// <summary>
/// A command that runs a delegate with a parameter of type <typeparamref name="T"/>.
/// </summary>
/// <typeparam name="T">
/// The parameter type. A command parameter of another type is converted to it as described in
/// <c>docs/Command/Readme.md</c>. The type parameter is contravariant: a command for <see cref="object"/> can be used
/// where a command for a more specific type is expected.
/// </typeparam>
[SuppressMessage("Major Code Smell", "S2326:Unused type parameters should be removed", Justification = "OK - it names the parameter type of the command.")]
public interface IRelayCommand<in T> : IRelayCommand
{
    /// <inheritdoc cref="IRelayCommand.RaiseCanExecuteChanged" />
    /// <remarks>
    /// Declared again on <see cref="IRelayCommand{T}"/>, as before it derived from <see cref="IRelayCommand"/>:
    /// code compiled against an earlier version calls it here. One method implements both.
    /// </remarks>
    [SuppressMessage("Design", "CA1030:Use events where appropriate", Justification = "OK.")]
    new void RaiseCanExecuteChanged();
}