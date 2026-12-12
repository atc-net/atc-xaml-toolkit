namespace Atc.XamlToolkit.Messaging;

/// <summary>
/// The recipients registered for one message type.
/// </summary>
/// <remarks>
/// The list is not thread-safe: callers hold the lock of the table it is in. <see cref="GetSnapshot"/> hands out
/// an array that is never changed afterwards, so a send can call the recipients without holding the lock.
/// </remarks>
internal sealed class RecipientList
{
    private WeakActionAndToken[]? snapshot;

    /// <summary>
    /// Gets the recipients in the order they were registered. Changing the list directly leaves a snapshot
    /// made earlier in place, so use <see cref="Add"/> and <see cref="RemoveDead"/>.
    /// </summary>
    public List<WeakActionAndToken> Items { get; } = [];

    /// <summary>
    /// Gets the number of recipients, dead ones that no cleanup has removed yet included.
    /// </summary>
    public int Count => Items.Count;

    /// <summary>
    /// Adds a recipient and drops the snapshot, so the next send makes a new one.
    /// </summary>
    /// <param name="item">The recipient with its token.</param>
    public void Add(WeakActionAndToken item)
    {
        Items.Add(item);
        snapshot = null;
    }

    /// <summary>
    /// Removes the recipients whose action is gone, and drops the snapshot when it removed any.
    /// </summary>
    /// <remarks>
    /// It removes in place, from the end: no temporary list is made inside the lock, which stalled other
    /// callers when many recipients were dead.
    /// </remarks>
    public void RemoveDead()
    {
        for (var i = Items.Count - 1; i >= 0; i--)
        {
            var item = Items[i];
            if (item.Action is null || !item.Action.IsAlive)
            {
                Items.RemoveAt(i);
                snapshot = null;
            }
        }
    }

    /// <summary>
    /// Gets the recipients as an array that is never changed. It is made by the first call after a change and
    /// shared by the calls that follow, so a send that comes after no change allocates nothing for it.
    /// </summary>
    /// <returns>The snapshot.</returns>
    public WeakActionAndToken[] GetSnapshot()
        => snapshot ??= [.. Items];
}