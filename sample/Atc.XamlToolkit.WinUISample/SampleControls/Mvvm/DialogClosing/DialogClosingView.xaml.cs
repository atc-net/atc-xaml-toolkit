namespace Atc.XamlToolkit.WinUISample.SampleControls.Mvvm.DialogClosing;

public sealed partial class DialogClosingView : UserControl
{
    public DialogClosingView()
    {
        InitializeComponent();
    }

    private void OnOpenDialogClick(
        object sender,
        RoutedEventArgs e)
    {
        var viewModel = new ConfirmDialogViewModel();
        var dialog = new ConfirmDialog(viewModel);
        dialog.Closed += (_, _) => ResultText.Text = $"The window closed. Its view model's DialogResult is {viewModel.DialogResult}.";
        dialog.Activate();
    }
}