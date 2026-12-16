namespace Atc.XamlToolkit.Wpf.Tests.XUnitTestTypes;

public sealed partial class PartialHooksViewModel : ViewModelBase
{
    private readonly List<string> calls = [];

    [ObservableProperty(GeneratePartialHooks = true)]
    private string name = "Ada";

    public IReadOnlyList<string> Calls => calls;

    partial void OnNameChanging(string value)
        => calls.Add($"Changing({value}) Name={Name}");

    partial void OnNameChanging(
        string? oldValue,
        string newValue)
        => calls.Add($"Changing({oldValue}, {newValue}) Name={Name}");

    partial void OnNameChanged(string value)
        => calls.Add($"Changed({value}) Name={Name}");

    partial void OnNameChanged(
        string? oldValue,
        string newValue)
        => calls.Add($"Changed({oldValue}, {newValue}) Name={Name}");
}