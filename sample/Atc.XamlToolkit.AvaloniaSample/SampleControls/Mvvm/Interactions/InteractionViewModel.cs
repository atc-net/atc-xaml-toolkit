namespace Atc.XamlToolkit.AvaloniaSample.SampleControls.Mvvm.Interactions;

/// <summary>
/// Asks its view to confirm a delete through an <see cref="Interaction{TInput, TOutput}"/>. The view model shows no
/// message box itself: the view registers the handler that does, and a unit test registers one that answers.
/// </summary>
public sealed partial class InteractionViewModel : ViewModelBase
{
    [ObservableProperty]
    private string status = "Nothing is deleted yet.";

    /// <summary>
    /// Gets the question the view answers: the text to confirm, and <see langword="true"/> to delete.
    /// </summary>
    public Interaction<string, bool> ConfirmDelete { get; } = new();

    [RelayCommand("Delete")]
    private async Task DeleteAsync()
    {
        var confirmed = await ConfirmDelete.HandleAsync("Delete the order 1042?").ConfigureAwait(true);
        Status = confirmed
            ? "The order 1042 is deleted."
            : "The order 1042 is kept.";
    }

    /// <summary>
    /// The handler runs on the UI thread it was registered on, so the view model can ask from any thread.
    /// </summary>
    [RelayCommand("DeleteFromBackgroundThread")]
    private async Task DeleteFromBackgroundThreadAsync()
    {
        var confirmed = await Task.Run(() => ConfirmDelete.HandleAsync("Delete the order 1043? (asked from a background thread)")).ConfigureAwait(true);
        Status = confirmed
            ? "The order 1043 is deleted."
            : "The order 1043 is kept.";
    }
}