namespace Atc.XamlToolkit.WpfSample.SampleControls.Mvvm.Interactions;

public partial class InteractionView
{
    private IDisposable? confirmDeleteRegistration;

    public InteractionView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(
        object sender,
        RoutedEventArgs e)
    {
        confirmDeleteRegistration?.Dispose();
        confirmDeleteRegistration = (DataContext as InteractionViewModel)?.ConfirmDelete.RegisterHandler(ConfirmDelete);
    }

    private void OnUnloaded(
        object sender,
        RoutedEventArgs e)
    {
        confirmDeleteRegistration?.Dispose();
        confirmDeleteRegistration = null;
    }

    private static bool ConfirmDelete(string question)
        => MessageBox.Show(
            question,
            "Delete",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question) == MessageBoxResult.Yes;
}