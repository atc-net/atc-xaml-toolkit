namespace Atc.XamlToolkit.Avalonia.Tests.Behaviors;

public sealed class EventToCommandBehaviorTests
{
    [Fact]
    public void Attach_ExecutesCommand_WhenEventIsRaised()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var executed = 0;
            var button = new global::Avalonia.Controls.Button();
            var behavior = new Atc.XamlToolkit.Behaviors.EventToCommandBehavior
            {
                EventName = nameof(global::Avalonia.Controls.Button.Click),
                Command = new RelayCommand(() => executed++),
            };

            behavior.Attach(button);

            // Act
            button.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(global::Avalonia.Controls.Button.ClickEvent));

            // Assert
            Assert.Equal(1, executed);
        });

    [Fact]
    public void Attach_DerivedBehavior_ExecutesCommand()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var executed = 0;
            var button = new global::Avalonia.Controls.Button();
            var behavior = new DerivedEventToCommandBehavior
            {
                EventName = nameof(global::Avalonia.Controls.Button.Click),
                Command = new RelayCommand(() => executed++),
            };

            behavior.Attach(button);

            // Act
            button.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(global::Avalonia.Controls.Button.ClickEvent));

            // Assert
            Assert.Equal(1, executed);
        });

    /// <summary>
    /// The test project compiles no XAML, so the attribute the Avalonia XAML compiler reads is checked instead.
    /// </summary>
    [Fact]
    public void Command_IsTheContentProperty()
    {
        // Act
        var property = typeof(Atc.XamlToolkit.Behaviors.EventToCommandBehavior)
            .GetProperty(nameof(Atc.XamlToolkit.Behaviors.EventToCommandBehavior.Command));

        // Assert
        Assert.NotNull(property);
        Assert.True(Attribute.IsDefined(property, typeof(global::Avalonia.Metadata.ContentAttribute)));
    }

    [SuppressMessage("Minor Code Smell", "S2094:Classes should not be empty", Justification = "The test verifies that a derived behavior works.")]
    private sealed class DerivedEventToCommandBehavior : Atc.XamlToolkit.Behaviors.EventToCommandBehavior;
}