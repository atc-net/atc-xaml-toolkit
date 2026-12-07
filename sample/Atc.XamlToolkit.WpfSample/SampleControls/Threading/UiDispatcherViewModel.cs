namespace Atc.XamlToolkit.WpfSample.SampleControls.Threading;

public sealed partial class UiDispatcherViewModel : ViewModelBase
{
    private readonly IUiDispatcher uiDispatcher;

    [ObservableProperty]
    private string statusMessage = "Ready.";

    // The view creates the view model in XAML; an application would inject the dispatcher.
    public UiDispatcherViewModel()
        : this(new WpfUiDispatcher())
    {
    }

    // Unit tests pass an InlineUiDispatcher.
    public UiDispatcherViewModel(IUiDispatcher uiDispatcher)
    {
        this.uiDispatcher = uiDispatcher;
        UiThreadId = Environment.CurrentManagedThreadId;
    }

    public int UiThreadId { get; }

    public ObservableCollection<string> Items { get; } = [];

    // AutoSetIsBusy sets IsBusy through the uiDispatcher field.
    [RelayCommand(AutoSetIsBusy = true, SupportsCancellation = true)]
    private async Task Load(CancellationToken cancellationToken)
    {
        Items.Clear();
        StatusMessage = "Loading on a background thread...";

        try
        {
            await Task
                .Run(() => LoadItemsAsync(cancellationToken), cancellationToken)
                .ConfigureAwait(true);

            StatusMessage = $"Loaded {Items.Count} items.";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = $"Cancelled after {Items.Count} items.";
        }
    }

    private async Task LoadItemsAsync(CancellationToken cancellationToken)
    {
        for (var i = 1; i <= 10; i++)
        {
            await Task
                .Delay(300, cancellationToken)
                .ConfigureAwait(false);

            var item = $"Item {i}, loaded on thread {Environment.CurrentManagedThreadId}";

            // Items is bound, so it is changed on the UI thread.
            await uiDispatcher
                .InvokeAsync(() => Items.Add(item), cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }
    }
}