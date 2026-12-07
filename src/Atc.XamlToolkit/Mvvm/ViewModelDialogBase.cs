namespace Atc.XamlToolkit.Mvvm;

/// <summary>
/// A base class for the view model of a dialog: it has a <see cref="DialogResult"/> and can ask its
/// window to close (<see cref="IRequestClose"/>).
/// </summary>
public class ViewModelDialogBase : ViewModelBase, IRequestClose
{
    private bool dialogResult;

    /// <inheritdoc />
    public event EventHandler<CloseRequestedEventArgs>? CloseRequested;

    /// <summary>
    /// Gets or sets a value indicating whether dialog result.
    /// </summary>
    public bool DialogResult
    {
        get => dialogResult;
        set
        {
            if (dialogResult == value)
            {
                return;
            }

            dialogResult = value;
            RaisePropertyChanged();
        }
    }

    /// <summary>
    /// Asks the window that shows this view model to close, by raising <see cref="CloseRequested"/>.
    /// </summary>
    /// <param name="dialogResult">
    /// The result for the dialog, or <see langword="null"/> to close without a result. When it is
    /// not <see langword="null"/>, <see cref="DialogResult"/> is set to it first.
    /// </param>
    protected void RequestClose(bool? dialogResult = null)
    {
        if (dialogResult is { } result)
        {
            DialogResult = result;
        }

        CloseRequested?.Invoke(this, new CloseRequestedEventArgs(dialogResult));
    }
}