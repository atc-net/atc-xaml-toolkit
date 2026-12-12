namespace Atc.XamlToolkit.Benchmarks;

/// <summary>
/// An <see cref="ObservableObject"/> with one property, written by hand.
/// </summary>
internal sealed class CountItem : ObservableObject
{
    private int count;

    public int Count
    {
        get => count;
        set => Set(ref count, value);
    }
}