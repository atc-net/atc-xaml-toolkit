namespace Atc.XamlToolkit.AvaloniaSample.SampleControls.Mvvm.DialogClosing;

/// <summary>
/// The view model of <see cref="ConfirmDialog"/>. It closes the dialog with <c>RequestClose</c>, without
/// a reference to the window: <c>WindowCloser</c> closes the window for it.
/// </summary>
public sealed partial class ConfirmDialogViewModel : ViewModelDialogBase
{
    [RelayCommand]
    private void Ok()
        => RequestClose(dialogResult: true);

    [RelayCommand]
    private void Cancel()
        => RequestClose(dialogResult: false);

    /// <summary>
    /// Asks from a thread pool thread; WindowCloser closes the window on the UI thread.
    /// </summary>
    [RelayCommand]
    private Task CloseLaterAsync()
        => Task.Run(async () =>
        {
            await Task.Delay(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
            RequestClose(dialogResult: true);
        });
}