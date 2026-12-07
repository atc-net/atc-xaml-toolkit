namespace Atc.XamlToolkit.Wpf.Tests.XUnitTestTypes;

public sealed partial class AutoSetIsBusyViewModel : ViewModelBase
{
    public bool? IsBusyDuringRun { get; private set; }

    [RelayCommand(AutoSetIsBusy = true)]
    private void Save()
        => IsBusyDuringRun = IsBusy;

    [RelayCommand(AutoSetIsBusy = true)]
    private Task Load()
    {
        IsBusyDuringRun = IsBusy;
        return Task.CompletedTask;
    }

    [RelayCommand(AutoSetIsBusy = true)]
    private Task Fail()
        => throw new InvalidOperationException("The command failed.");
}