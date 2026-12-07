namespace Atc.XamlToolkit.Tests.Mvvm;

public sealed class ViewModelDialogBaseTests
{
    [Theory]
    [InlineData(true, true, null)]
    [InlineData(true, true, "")]
    [InlineData(true, false, "IsBoolProperty")]
    [InlineData(true, false, "IsBoolPropertyWithExpression")]
    [InlineData(true, false, "IsEnabled")]
    [InlineData(true, false, "IsVisible")]
    [InlineData(true, false, "IsBusy")]
    [InlineData(true, false, "IsDirty")]
    [InlineData(true, false, "IsSelected")]
    [InlineData(true, false, "DialogResult")]
    [SuppressMessage("Design", "CA1030:Use events where appropriate", Justification = "OK.")]
    public void RaisePropertyChanged(
        bool expected,
        bool expectedAsEmpty,
        string? propertyName)
    {
        // Arrange
        var sut = new TestViewModelDialog();
        var actual = false;
        sut.PropertyChanged += (_, e) =>
        {
            actual = TestHelper.HandlePropertyChangedEventArgs(e, expectedAsEmpty, propertyName!);
        };

        // Act
        sut.RaisePropertyChanged(propertyName);

        // Assert
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void ViewModelDialogBase_ImplementsIRequestClose()
        => Assert.IsAssignableFrom<IRequestClose>(new TestViewModelDialog());

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RequestClose_WithResult_RaisesCloseRequestedAndSetsDialogResult(
        bool dialogResult)
    {
        // Arrange
        var sut = new TestViewModelDialog { DialogResult = !dialogResult };
        object? sender = null;
        CloseRequestedEventArgs? args = null;
        sut.CloseRequested += (s, e) =>
        {
            sender = s;
            args = e;
        };

        // Act
        sut.Close(dialogResult);

        // Assert
        Assert.Same(sut, sender);
        Assert.NotNull(args);
        Assert.Equal(dialogResult, args.DialogResult);
        Assert.Equal(dialogResult, sut.DialogResult);
    }

    [Fact]
    public void RequestClose_WithoutResult_RaisesCloseRequestedWithNullAndKeepsDialogResult()
    {
        // Arrange
        var sut = new TestViewModelDialog { DialogResult = true };
        CloseRequestedEventArgs? args = null;
        sut.CloseRequested += (_, e) => args = e;

        // Act
        sut.CloseWithoutResult();

        // Assert
        Assert.NotNull(args);
        Assert.Null(args.DialogResult);
        Assert.True(sut.DialogResult);
    }

    [Fact]
    public void RequestClose_SetsDialogResultBeforeRaisingCloseRequested()
    {
        // Arrange
        var sut = new TestViewModelDialog();
        var dialogResultWhenRaised = false;
        sut.CloseRequested += (_, _) => dialogResultWhenRaised = sut.DialogResult;

        // Act
        sut.Close(dialogResult: true);

        // Assert
        Assert.True(dialogResultWhenRaised);
    }

    [Fact]
    public void RequestClose_WithoutSubscribers_DoesNotThrow()
    {
        // Arrange
        var sut = new TestViewModelDialog();

        // Act
        var exception = Record.Exception(() => sut.Close(dialogResult: true));

        // Assert
        Assert.Null(exception);
        Assert.True(sut.DialogResult);
    }
}