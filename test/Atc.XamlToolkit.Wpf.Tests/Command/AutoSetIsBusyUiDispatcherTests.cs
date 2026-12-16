namespace Atc.XamlToolkit.Wpf.Tests.Command;

/// <summary>
/// Generated AutoSetIsBusy code sets IsBusy through the view model's IUiDispatcher when it has one.
/// </summary>
public sealed class AutoSetIsBusyUiDispatcherTests
{
    [Fact]
    public void SyncCommand_WithAUiDispatcher_SetsIsBusyThroughIt()
    {
        // Arrange
        var uiDispatcher = new RecordingUiDispatcher();
        var sut = new UiDispatcherViewModel { UiDispatcher = uiDispatcher };

        // Act
        sut.SaveCommand.Execute(parameter: null);

        // Assert
        Assert.Equal(2, uiDispatcher.InvokeCount);
        Assert.True(sut.IsBusyDuringRun);
        Assert.False(sut.IsBusy);
    }

    [Fact]
    public async Task AsyncCommand_WithAUiDispatcher_SetsIsBusyThroughIt()
    {
        // Arrange
        var uiDispatcher = new RecordingUiDispatcher();
        var sut = new UiDispatcherViewModel { UiDispatcher = uiDispatcher };

        // Act
        await sut.LoadAsyncCommand.ExecuteAsync(parameter: null);

        // Assert
        Assert.Equal(2, uiDispatcher.InvokeAsyncCount);
        Assert.True(sut.IsBusyDuringRun);
        Assert.False(sut.IsBusy);
    }

    [Fact]
    public async Task AsyncCommand_WithAnInlineUiDispatcher_RunsOnTheTestsThread()
    {
        // Arrange
        var sut = new UiDispatcherViewModel { UiDispatcher = new InlineUiDispatcher() };

        // Act
        await sut.LoadAsyncCommand.ExecuteAsync(parameter: null);

        // Assert
        Assert.True(sut.IsBusyDuringRun);
        Assert.False(sut.IsBusy);
    }

    [Fact]
    public void SyncCommand_WithoutAUiDispatcher_SetsIsBusyInline()
    {
        // Arrange
        Assert.Null(Application.Current);
        var sut = new UiDispatcherViewModel();

        // Act
        sut.SaveCommand.Execute(parameter: null);

        // Assert
        Assert.True(sut.IsBusyDuringRun);
        Assert.False(sut.IsBusy);
    }

    [Fact]
    public void SyncCommand_UiDispatcherAssignedAfterAFirstRun_IsUsedFromThenOn()
    {
        // Arrange
        var uiDispatcher = new RecordingUiDispatcher();
        var sut = new UiDispatcherViewModel();
        sut.SaveCommand.Execute(parameter: null);

        // Act
        sut.UiDispatcher = uiDispatcher;
        sut.SaveCommand.Execute(parameter: null);

        // Assert
        Assert.Equal(2, uiDispatcher.InvokeCount);
        Assert.False(sut.IsBusy);
    }
}