// ReSharper disable InvertIf
namespace Atc.XamlToolkit.Mvvm
{
    /// <summary>
    /// Provides a base implementation for main window view models in an Avalonia application.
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
            EventArgs e)
        {
            if (sender is Control control &&
                Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktopLifetime)
            {
                // The bounds are in device-independent pixels and the working area is in physical pixels
                var scaling = TopLevel.GetTopLevel(control)?.RenderScaling ?? 1.0;
                var screens = desktopLifetime.MainWindow?.Screens;
                if (screens?.Primary is { } primaryScreen &&
                    (control.Bounds.Width * scaling >= primaryScreen.WorkingArea.Width ||
                     control.Bounds.Height * scaling >= primaryScreen.WorkingArea.Height))
                {
                    WindowState = WindowState.Maximized;
                }
            }
        }

        /// <inheritdoc />
        public virtual void OnClosing(
            object sender,
            CancelEventArgs e)
        {
            ArgumentNullException.ThrowIfNull(e);

            if (e.Cancel ||
                Avalonia.Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktopLifetime)
            {
                return;
            }

            // A window other than the main window closes on its own, and the app goes on
            if (sender is Window window &&
                desktopLifetime.MainWindow is { } mainWindow &&
                !ReferenceEquals(window, mainWindow))
            {
                return;
            }

            // Shutdown the application via the classic desktop style application lifetime.
            desktopLifetime.TryShutdown(ApplicationExitCode);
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
}