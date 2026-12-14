namespace Atc.XamlToolkit.AvaloniaSample.SampleControls.Mvvm.DialogClosing;

public partial class DialogClosingView : UserControl
{
    public DialogClosingView()
    {
        InitializeComponent();
    }

    [SuppressMessage("Usage", "VSTHRD100:Avoid async void methods", Justification = "Event handler")]
    private async void OnOpenDialogClick(
        object? sender,
        RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not Window owner)
        {
            return;
        }

        var dialog = new ConfirmDialog
        {
            DataContext = new ConfirmDialogViewModel(),
        };

        var result = await dialog.ShowDialog<bool?>(owner);
        ResultText.Text = $"The dialog returned {result?.ToString() ?? "null"}.";
    }
}