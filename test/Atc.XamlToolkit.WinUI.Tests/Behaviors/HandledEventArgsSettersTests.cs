namespace Atc.XamlToolkit.WinUI.Tests.Behaviors;

[Collection(nameof(XamlWindowGroup))]
public sealed class HandledEventArgsSettersTests(XamlUiThread ui)
{
    /// <summary>
    /// The table has every type of the WinUI assembly with a Handled to set, and nothing else besides
    /// System.ComponentModel.HandledEventArgs, so a type a later WinUI adds fails here until the table has it.
    /// </summary>
    [Fact]
    public void Types_AreTheTypesOfTheWinUiAssemblyWithAHandledToSet()
    {
        // Arrange
        var expected = typeof(UIElement).Assembly
            .GetExportedTypes()
            .Where(HasHandledToSet)
            .Append(typeof(HandledEventArgs))
            .Select(type => type.FullName)
            .Order(StringComparer.Ordinal)
            .ToList();

        // Act
        var actual = HandledEventArgsSetters.Types
            .Select(type => type.FullName)
            .Order(StringComparer.Ordinal)
            .ToList();

        // Assert
        Assert.Equal(expected, actual);
    }

    private static bool HasHandledToSet(Type type)
    {
        var handled = type.GetProperty(
            "Handled",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);

        return handled is not null &&
               handled.PropertyType == typeof(bool) &&
               handled.SetMethod?.IsPublic == true;
    }

    [Fact]
    public void TrySetHandled_EventArgsWithHandled_SetsIt()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);

        // Act
        var (result, handled) = host.Run(() =>
        {
            var eventArgs = new TappedRoutedEventArgs();
            var set = HandledEventArgsSetters.TrySetHandled(eventArgs);
            return (set, eventArgs.Handled);
        });

        // Assert
        Assert.True(result);
        Assert.True(handled);
    }

    [Fact]
    public void TrySetHandled_HandledEventArgs_SetsIt()
    {
        // Arrange
        var eventArgs = new HandledEventArgs();

        // Act
        var result = HandledEventArgsSetters.TrySetHandled(eventArgs);

        // Assert
        Assert.True(result);
        Assert.True(eventArgs.Handled);
    }

    [Fact]
    public void TrySetHandled_EventArgsWithoutHandled_ReturnsFalse()
    {
        // Act
        var result = HandledEventArgsSetters.TrySetHandled(EventArgs.Empty);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void TrySetHandled_Null_ReturnsFalse()
    {
        // Act
        var result = HandledEventArgsSetters.TrySetHandled(eventArgs: null);

        // Assert
        Assert.False(result);
    }
}