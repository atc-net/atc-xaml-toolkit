namespace Atc.XamlToolkit.WinUI.Tests.Behaviors;

[Collection(nameof(XamlWindowGroup))]
public sealed class UiElementRoutedEventsTests(XamlUiThread ui)
{
    /// <summary>
    /// Every routed event identifier of UIElement (its static RoutedEvent properties, such as KeyDownEvent) is found by
    /// the name of its event, so an identifier a later WinUI adds fails here until the list has it.
    /// </summary>
    [Fact]
    public void Find_EveryIdentifierOfUiElement_FindsItByTheNameOfItsEvent()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var identifiers = typeof(UIElement)
            .GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(property => property.PropertyType == typeof(RoutedEvent))
            .ToList();

        // Act
        var missing = host.Run(() => identifiers
            .Where(property => !ReferenceEquals(
                UiElementRoutedEvents.Find(property.Name[..^"Event".Length]),
                property.GetValue(obj: null)))
            .Select(property => property.Name)
            .ToList());

        // Assert
        Assert.NotEmpty(identifiers);
        Assert.Empty(missing);
    }

    /// <summary>
    /// An event without an identifier, routed or not, is not found.
    /// </summary>
    /// <param name="eventName">The name of the event.</param>
    [Theory]
    [InlineData(nameof(UIElement.GotFocus))]
    [InlineData(nameof(FrameworkElement.Loaded))]
    [InlineData(nameof(Button.Click))]
    [InlineData("")]
    public void Find_EventWithoutAnIdentifier_ReturnsNull(string eventName)
    {
        // Arrange
        using var host = new XamlWindowHost(ui);

        // Act
        var routedEvent = host.Run(() => UiElementRoutedEvents.Find(eventName));

        // Assert
        Assert.Null(routedEvent);
    }
}