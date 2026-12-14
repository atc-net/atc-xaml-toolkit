namespace Atc.XamlToolkit.WpfSample.SampleControls.Mvvm.DialogClosing;

public partial class DialogClosingView
{
    public DialogClosingView()
    {
        InitializeComponent();
    }

    private void OnOpenDialogClick(
        object sender,
        RoutedEventArgs e)
    {
        var dialog = new ConfirmDialog
        {
            DataContext = new ConfirmDialogViewModel(),
            Owner = Window.GetWindow(this),
        };

        var result = dialog.ShowDialog();
        ResultText.Text = $"The dialog returned {result?.ToString() ?? "null"}.";
    }
}