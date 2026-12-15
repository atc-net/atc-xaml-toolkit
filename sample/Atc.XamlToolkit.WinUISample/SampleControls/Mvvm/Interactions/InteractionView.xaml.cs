namespace Atc.XamlToolkit.WinUISample.SampleControls.Mvvm.Interactions;

public sealed partial class InteractionView : UserControl
{
    private IDisposable? confirmDeleteRegistration;

    public InteractionViewModel ViewModel { get; }

    public InteractionView()
    {
        ViewModel = new InteractionViewModel();
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(
        object sender,
        RoutedEventArgs e)
    {
        confirmDeleteRegistration?.Dispose();
        confirmDeleteRegistration = ViewModel.ConfirmDelete.RegisterHandler(ConfirmDeleteAsync);
    }

    private void OnUnloaded(
        object sender,
        RoutedEventArgs e)
    {
        confirmDeleteRegistration?.Dispose();
        confirmDeleteRegistration = null;
    }

    private async Task<bool> ConfirmDeleteAsync(string question)
    {
        var dialog = new ContentDialog
        {
            Title = "Delete",
            Content = question,
            PrimaryButtonText = "Delete",
            CloseButtonText = "Keep",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot,
        };

        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }
}