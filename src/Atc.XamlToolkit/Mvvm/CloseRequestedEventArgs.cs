namespace Atc.XamlToolkit.Mvvm;

/// <summary>
/// The data of <see cref="IRequestClose.CloseRequested"/>.
/// </summary>
public sealed class CloseRequestedEventArgs : EventArgs
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CloseRequestedEventArgs"/> class.
    /// </summary>
    /// <param name="dialogResult">
    /// The result for a dialog, or <see langword="null"/> to close without a result.
    /// </param>
    public CloseRequestedEventArgs(bool? dialogResult)
    {
        DialogResult = dialogResult;
    }

    /// <summary>
    /// Gets the result for a dialog, or <see langword="null"/> to close without a result.
    /// </summary>
    public bool? DialogResult { get; }
}