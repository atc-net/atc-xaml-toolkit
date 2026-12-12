namespace Atc.XamlToolkit.Tests.Mvvm;

public sealed class ObservableObjectTests
{
    [Theory]
    [InlineData(true, true, null)]
    [InlineData(true, true, "")]
    [InlineData(true, false, "IsBoolProperty")]
    [InlineData(true, false, "IsBoolPropertyWithExpression")]
    [InlineData(true, false, "IsBoolPropertyWithSet")]
    [InlineData(true, false, "IsBoolPropertyWithSetAndExpression")]
    [SuppressMessage("Design", "CA1030:Use events where appropriate", Justification = "OK.")]
    public void RaisePropertyChanged(
        bool expected,
        bool expectedAsEmpty,
        string? propertyName)
    {
        // Arrange
        var sut = new TestObservableObject();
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
    [SuppressMessage("Design", "CA1030:Use events where appropriate", Justification = "OK.")]
    public void RaisePropertyChanged_IndexerName_RaisesEvent()
    {
        // Arrange
        var sut = new TestObservableObject();
        string? actual = null;
        sut.PropertyChanged += (_, e) => actual = e.PropertyName;

        // Act
        sut.RaisePropertyChanged("Item[]");

        // Assert
        Assert.Equal("Item[]", actual);
    }

    [Fact]
    public void OnPropertyChanged_WithArgs_RaisesWithTheSameInstance()
    {
        var sut = new TestObservableObject();
        var args = new PropertyChangedEventArgs("Anything");
        object? sender = null;
        PropertyChangedEventArgs? received = null;
        sut.PropertyChanged += (s, e) =>
        {
            sender = s;
            received = e;
        };

        sut.RaiseWithArgs(args);

        Assert.Same(sut, sender);
        Assert.Same(args, received);
    }

    [Fact]
    public void OnPropertyChanged_WithArgsAndNoHandler_DoesNothing()
    {
        var sut = new TestObservableObject();

        var exception = Record.Exception(() => sut.RaiseWithArgs(new PropertyChangedEventArgs("Anything")));

        Assert.Null(exception);
    }

    [Fact]
    public void OnPropertyChanged_WithNullArgs_ThrowsArgumentNullException()
    {
        var sut = new TestObservableObject();

        Assert.Throws<ArgumentNullException>(() => sut.RaiseWithArgs(null!));
    }

    [Fact]
    [SuppressMessage("Design", "CA1030:Use events where appropriate", Justification = "OK.")]
    public void RaisePropertyChanged_UnknownNameWithoutAListener_DoesNotThrow()
    {
        var sut = new TestObservableObject();

        var exception = Record.Exception(() => sut.RaisePropertyChanged("DoesNotExist"));

        Assert.Null(exception);
    }

    [Fact]
    [SuppressMessage("Design", "CA1030:Use events where appropriate", Justification = "OK.")]
    public void RaisePropertyChanged_NameOfATypeDescriptorProperty_DoesNotThrow()
    {
        var sut = new DescriptorObservableObject(hasDynamic: true);
        string? actual = null;
        sut.PropertyChanged += (_, e) => actual = e.PropertyName;

        sut.RaisePropertyChanged("Dynamic");

        Assert.Equal("Dynamic", actual);
    }

    [Fact]
    public void VerifyPropertyName_NameOfATypeDescriptorProperty_DoesNotThrow()
    {
        var sut = new DescriptorObservableObject(hasDynamic: true);

        var exception = Record.Exception(() => sut.VerifyPropertyName("Dynamic"));

        Assert.Null(exception);
    }

    [Fact]
    public void VerifyPropertyName_ATypeDescriptorNameOfOneInstance_StillThrowsForAnotherInstanceWithoutIt()
    {
        var withName = new DescriptorObservableObject(hasDynamic: true);
        var withoutName = new DescriptorObservableObject(hasDynamic: false);

        withName.VerifyPropertyName("Dynamic");

        Assert.Throws<ArgumentException>(() => withoutName.VerifyPropertyName("Dynamic"));
    }

    [Fact]
    [SuppressMessage("Design", "CA1030:Use events where appropriate", Justification = "OK.")]
    public void RaisePropertyChanged_UnknownPropertyName_Throws()
    {
        // Arrange
        var sut = new TestObservableObject();
        sut.PropertyChanged += (_, _) => { };

        // Act & Assert - twice, to make sure a failed lookup is never remembered as verified
        Assert.Throws<ArgumentException>(() => sut.RaisePropertyChanged("DoesNotExist"));
        Assert.Throws<ArgumentException>(() => sut.RaisePropertyChanged("DoesNotExist"));
    }

    [Fact]
    [SuppressMessage("Design", "CA1030:Use events where appropriate", Justification = "Test name describes the cache behaviour, not an event.")]
    public void RaisePropertyChanged_ReusesPropertyChangedEventArgs_AcrossRaisesForSamePropertyName()
    {
        // The PropertyChangedEventArgsCache is what makes property-change raises
        // allocation-free after the first hit. Verify the cache by capturing the
        // EventArgs instance from two consecutive raises and checking reference equality.
        var sut = new TestObservableObject();
        PropertyChangedEventArgs? firstArgs = null;
        PropertyChangedEventArgs? secondArgs = null;
        var raises = 0;

        sut.PropertyChanged += (_, e) =>
        {
            raises++;

            if (raises == 1)
            {
                firstArgs = e;
            }
            else
            {
                secondArgs = e;
            }
        };

        sut.RaisePropertyChanged("IsBoolProperty");
        sut.RaisePropertyChanged("IsBoolProperty");

        firstArgs.Should().NotBeNull();
        secondArgs.Should().BeSameAs(firstArgs, "the cache must return the same PropertyChangedEventArgs instance for repeat raises of the same property");
    }
}