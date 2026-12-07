namespace Atc.XamlToolkit.Wpf.Tests.XUnitTestTypes;

public sealed partial class UiDispatcherViewModel : ViewModelBase
{
    public IUiDispatcher? UiDispatcher { get; set; }

    public bool? IsBusyDuringRun { get; private set; }

    [RelayCommand(AutoSetIsBusy = true)]
    private void Save()
        => IsBusyDuringRun = IsBusy;

    [RelayCommand(AutoSetIsBusy = true)]
    private async Task LoadAsync()
    {
        await Task.Yield();
        IsBusyDuringRun = IsBusy;
    }
}