namespace Atc.XamlToolkit.Wpf.Tests.Command;

/// <summary>
/// The generated AutoSetIsBusy code must work where there is no Application: in unit tests and
/// while an application shuts down.
/// </summary>
public sealed class AutoSetIsBusyWithoutApplicationTests
{
    [Fact]
    public void SyncCommand_WithoutApplication_SetsIsBusyInline()
    {
        // Arrange
        Assert.Null(Application.Current);
        var sut = new AutoSetIsBusyViewModel();

        // Act
        sut.SaveCommand.Execute(parameter: null);

        // Assert
        Assert.True(sut.IsBusyDuringRun);
        Assert.False(sut.IsBusy);
    }

    [Fact]
    public async Task AsyncCommand_WithoutApplication_SetsIsBusyInline()
    {
        // Arrange
        Assert.Null(Application.Current);
        var sut = new AutoSetIsBusyViewModel();

        // Act
        await sut.LoadCommand.ExecuteAsync(parameter: null);

        // Assert
        Assert.True(sut.IsBusyDuringRun);
        Assert.False(sut.IsBusy);
    }

    [Fact]
    public async Task AsyncCommand_ThatThrows_WithoutApplication_ResetsIsBusy()
    {
        // Arrange
        Assert.Null(Application.Current);
        var sut = new AutoSetIsBusyViewModel();

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.FailCommand.ExecuteAsync(parameter: null));

        // Assert
        Assert.False(sut.IsBusy);
    }
}