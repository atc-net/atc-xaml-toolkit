namespace Atc.XamlToolkit.Mvvm;

/// <summary>
/// Provides a base implementation for main window view models in an WPF application.
/// </summary>
public class MainWindowViewModelBase : ViewModelBase, IMainWindowViewModelBase
{
    private WindowState windowState;
    private ICommand? applicationExitCommand;

    protected virtual int ApplicationExitCode => 0;

    /// <inheritdoc />
    public WindowState WindowState
    {
        get => windowState;
        set
        {
            if (windowState == value)
            {
                return;
            }

            windowState = value;
            RaisePropertyChanged();
        }
    }

    /// <inheritdoc />
    public ICommand ApplicationExitCommand
        => applicationExitCommand ??= new RelayCommand(ApplicationExitCommandHandler);

    /// <inheritdoc />
    public virtual void OnLoaded(
        object sender,
        RoutedEventArgs e)
    {
        // The actual size, not the declared one: a window that sizes to its content declares no size.
        // Both the actual size and the work area are in device-independent pixels.
        if (sender is FrameworkElement frameworkElement &&
            (frameworkElement.ActualWidth >= SystemParameters.WorkArea.Width ||
             frameworkElement.ActualHeight >= SystemParameters.WorkArea.Height))
        {
            WindowState = WindowState.Maximized;
        }
    }

    /// <inheritdoc />
    public virtual void OnClosing(
        object sender,
        CancelEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        if (e.Cancel ||
            Application.Current is not { } application)
        {
            return;
        }

        // A window other than the main window closes on its own, and the app goes on
        if (sender is Window window &&
            application.MainWindow is { } mainWindow &&
            !ReferenceEquals(window, mainWindow))
        {
            return;
        }

        application.Shutdown(ApplicationExitCode);
    }

    /// <inheritdoc />
    public virtual void OnKeyDown(
        object sender,
        KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        if (e.Key != Key.F11)
        {
            return;
        }

        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
        e.Handled = true;
    }

    /// <inheritdoc />
    public virtual void OnKeyUp(
        object sender,
        KeyEventArgs e)
    {
        // Method intentionally left empty.
    }

    private void ApplicationExitCommandHandler()
    {
        OnClosing(this, new CancelEventArgs());
    }
}