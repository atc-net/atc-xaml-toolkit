namespace Atc.XamlToolkit.Avalonia.Tests.XUnitTestTypes;

internal sealed class RecordingErrorHandler : IErrorHandler
{
    private readonly TaskCompletionSource<Exception> firstError = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<Exception> FirstError => firstError.Task;

    public void HandleError(Exception ex)
        => firstError.TrySetResult(ex);
}