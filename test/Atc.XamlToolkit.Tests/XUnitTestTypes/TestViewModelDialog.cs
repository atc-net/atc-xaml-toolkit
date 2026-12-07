namespace Atc.XamlToolkit.Tests.XUnitTestTypes;

internal sealed class TestViewModelDialog : ViewModelDialogBase
{
    private bool isBoolProperty;
    private bool isBoolPropertyWithExpression;

    public bool IsBoolProperty
    {
        get => isBoolProperty;
        set
        {
            isBoolProperty = value;
            RaisePropertyChanged();
        }
    }

    public bool IsBoolPropertyWithExpression
    {
        get => isBoolPropertyWithExpression;
        set
        {
            isBoolPropertyWithExpression = value;
            RaisePropertyChanged(() => IsBoolPropertyWithExpression);
        }
    }

    public void Close(bool? dialogResult)
        => RequestClose(dialogResult);

    public void CloseWithoutResult()
        => RequestClose();
}