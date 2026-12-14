namespace Atc.XamlToolkit.WinUISample.SampleControls.Mvvm.DialogClosing;

/// <summary>
/// A WinUI window is not a DependencyObject, so the closer is attached in code-behind:
/// <c>WindowCloser.Attach</c> closes the window when the view model calls <c>RequestClose</c>.
/// </summary>
public sealed partial class ConfirmDialog : Window
{
    public ConfirmDialog(ConfirmDialogViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        AppWindow.Resize(new Windows.Graphics.SizeInt32(480, 200));
        WindowCloser.Attach(this, viewModel);
    }

    public ConfirmDialogViewModel ViewModel { get; }
}