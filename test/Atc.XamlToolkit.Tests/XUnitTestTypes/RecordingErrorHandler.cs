namespace Atc.XamlToolkit.Tests.XUnitTestTypes;

internal sealed class RecordingErrorHandler : Atc.XamlToolkit.Command.IErrorHandler
{
    private readonly TaskCompletionSource<Exception> firstError = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<Exception> FirstError => firstError.Task;

    public void HandleError(Exception ex)
        => firstError.TrySetResult(ex);
}