namespace Atc.XamlToolkit.WpfSample.SampleControls.Threading;

public sealed partial class UiDispatcherViewModel : ViewModelBase
{
    private readonly IUiDispatcher uiDispatcher;

    [ObservableProperty]
    private string statusMessage = "Ready.";

    /// <summary>
    /// Initializes a new instance of the <see cref="UiDispatcherViewModel"/> class.
    /// The view creates the view model in XAML; an application would inject the dispatcher.
    /// </summary>
    public UiDispatcherViewModel()
        : this(new WpfUiDispatcher())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="UiDispatcherViewModel"/> class.
    /// Unit tests pass an InlineUiDispatcher.
    /// </summary>
    /// <param name="uiDispatcher">The dispatcher that adds the loaded items and sets IsBusy on the UI thread.</param>
    public UiDispatcherViewModel(IUiDispatcher uiDispatcher)
    {
        this.uiDispatcher = uiDispatcher;
        UiThreadId = Environment.CurrentManagedThreadId;
    }

    public int UiThreadId { get; }

    public ObservableCollection<string> Items { get; } = [];

    /// <summary>
    /// AutoSetIsBusy sets IsBusy through the uiDispatcher field.
    /// </summary>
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