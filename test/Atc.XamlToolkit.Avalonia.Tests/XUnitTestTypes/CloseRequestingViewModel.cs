namespace Atc.XamlToolkit.Avalonia.Tests.XUnitTestTypes;

public sealed class CloseRequestingViewModel : ViewModelDialogBase
{
    public void Close(bool? dialogResult)
        => RequestClose(dialogResult);
}