namespace Atc.XamlToolkit.Command;

/// <summary>
/// Counts the runs of an asynchronous command that are in progress, and keeps the command's
/// <c>IsExecuting</c> flag in step with the count. Both change under one lock: a run that ends
/// while another starts cannot leave the flag false while a run is in progress.
/// </summary>
internal sealed class AsyncExecutionCount
{
    private readonly Lock gate = new();
    private int count;

    /// <summary>
    /// Counts a run that starts.
    /// </summary>
    /// <param name="isExecuting">The command's flag, set to true when no other run is in progress.</param>
    /// <returns>True when the flag changed, so the command raises its notifications.</returns>
    public bool Begin(ref bool isExecuting)
    {
        lock (gate)
        {
            count++;

            if (count != 1)
            {
                return false;
            }

            isExecuting = true;
            return true;
        }
    }

    /// <summary>
    /// Counts a run that ends.
    /// </summary>
    /// <param name="isExecuting">The command's flag, set to false when no other run is in progress.</param>
    /// <returns>True when the flag changed, so the command raises its notifications.</returns>
    public bool End(ref bool isExecuting)
    {
        lock (gate)
        {
            count--;

            if (count != 0)
            {
                return false;
            }

            isExecuting = false;
            return true;
        }
    }
}