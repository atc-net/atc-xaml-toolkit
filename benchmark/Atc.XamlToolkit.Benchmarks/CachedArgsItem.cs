namespace Atc.XamlToolkit.Benchmarks;

/// <summary>
/// An <see cref="ObservableObject"/> with one property that raises as the generated setters do: with a
/// <c>PropertyChangedEventArgs</c> kept in a static field, so a raise looks nothing up.
/// </summary>
internal sealed class CachedArgsItem : ObservableObject
{
    private static readonly PropertyChangedEventArgs CountChangedArgs = new(nameof(Count));

    private int count;

    public int Count
    {
        get => count;
        set
        {
            if (count == value)
            {
                return;
            }

            count = value;
            OnPropertyChanged(CountChangedArgs);
        }
    }
}