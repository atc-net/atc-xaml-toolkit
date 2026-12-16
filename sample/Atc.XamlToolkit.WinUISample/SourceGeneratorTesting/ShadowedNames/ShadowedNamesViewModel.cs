namespace Atc.XamlToolkit.WinUISample.SourceGeneratorTesting.ShadowedNames;

/// <summary>
/// A view model in a namespace with types named like the ones its generated code uses.
/// </summary>
public sealed partial class ShadowedNamesViewModel : ViewModelBase
{
    [ObservableProperty(BroadcastOnChange = true)]
    [NotifyOnCultureChange]
    private string name = string.Empty;

    [ObservableProperty]
    private global::Microsoft.UI.Xaml.Controls.Orientation orientation;

    /// <summary>
    /// A struct without an == operator is compared with EqualityComparer&lt;T&gt;.
    /// </summary>
    [ObservableProperty]
    private global::System.Collections.Generic.KeyValuePair<string, int> pair;

    /// <summary>
    /// A partial property: its implementation uses the same names as the property of a field.
    /// </summary>
    [ObservableProperty(BroadcastOnChange = true, UseIsDirty = true, GeneratePartialHooks = true)]
    [NotifyOnCultureChange]
    public partial string Title { get; set; } = string.Empty;

    [ObservableProperty]
    public partial global::System.Collections.Generic.KeyValuePair<string, int> Entry { get; private set; }

    [RelayCommand]
    private void Save()
        => IsDirty = false;

    [RelayCommand(CanExecute = nameof(CanRename))]
    private void Rename(string text)
        => Name = text;

    private static bool CanRename(string text)
        => text.Length > 0;

    [RelayCommand(AutoSetIsBusy = true, SupportsCancellation = true)]
    private static global::System.Threading.Tasks.Task LoadAsync(
        global::System.Threading.CancellationToken cancellationToken)
        => global::System.Threading.Tasks.Task.Delay(1, cancellationToken);

    [RelayCommand(ParameterValue = TurnDirection.Left)]
    private void Turn(TurnDirection direction)
        => Name = direction.ToString();

    [RelayCommand(ExecuteOnBackgroundThread = true)]
    private void Compute()
        => Pair = new global::System.Collections.Generic.KeyValuePair<string, int>(Name, Name.Length);
}