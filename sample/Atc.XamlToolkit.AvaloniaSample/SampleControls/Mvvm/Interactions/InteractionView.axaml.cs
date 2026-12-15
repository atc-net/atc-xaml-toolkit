namespace Atc.XamlToolkit.AvaloniaSample.SampleControls.Mvvm.Interactions;

public partial class InteractionView : UserControl
{
    private IDisposable? confirmDeleteRegistration;

    public InteractionView()
    {
        InitializeComponent();
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);

        confirmDeleteRegistration?.Dispose();
        confirmDeleteRegistration = (DataContext as InteractionViewModel)?.ConfirmDelete.RegisterHandler(ConfirmDeleteAsync);
    }

    protected override void OnUnloaded(RoutedEventArgs e)
    {
        confirmDeleteRegistration?.Dispose();
        confirmDeleteRegistration = null;

        base.OnUnloaded(e);
    }

    private async Task<bool> ConfirmDeleteAsync(string question)
    {
        var box = MessageBoxManager.GetMessageBoxStandard(
            "Delete",
            question,
            ButtonEnum.YesNo,
            Icon.Question);

        var result = TopLevel.GetTopLevel(this) is Window owner
            ? await box.ShowWindowDialogAsync(owner)
            : await box.ShowAsync();

        return result == ButtonResult.Yes;
    }
}