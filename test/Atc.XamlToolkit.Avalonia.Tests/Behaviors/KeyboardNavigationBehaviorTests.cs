namespace Atc.XamlToolkit.Avalonia.Tests.Behaviors;

public sealed class KeyboardNavigationBehaviorTests
{
    [Theory]
    [InlineData(true, true, 1)]
    [InlineData(false, true, 0)]
    [InlineData(true, false, 0)]
    public void KeyDown_RunsTheCommand_OnlyWhenTheBehaviorIsEnabled(
        bool isEnabled,
        bool isNavigationEnabled,
        int expectedRuns)
        => HeadlessRunner.Run(() =>
        {
            // Arrange - IsEnabled comes from the Behavior base class, as on WPF and WinUI.
            var runs = 0;
            var container = new global::Avalonia.Controls.Border();
            var behavior = new Atc.XamlToolkit.Behaviors.KeyboardNavigationBehavior
            {
                UpCommand = new RelayCommand(() => runs++),
                IsEnabled = isEnabled,
                IsNavigationEnabled = isNavigationEnabled,
            };
            behavior.Attach(container);

            // Act
            container.RaiseEvent(new KeyEventArgs
            {
                RoutedEvent = global::Avalonia.Input.InputElement.KeyDownEvent,
                Key = Key.Up,
            });

            // Assert
            Assert.Equal(expectedRuns, runs);
        });

    [Fact]
    public void FocusingChildControl_KeepsFocusOnChild()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var textBox = new global::Avalonia.Controls.TextBox();
            var container = new global::Avalonia.Controls.Border
            {
                Focusable = true,
                Child = textBox,
            };

            var behavior = new Atc.XamlToolkit.Behaviors.KeyboardNavigationBehavior();
            behavior.Attach(container);

            var window = HeadlessRunner.ShowInWindow(container);

            try
            {
                // Act
                textBox.Focus();
                HeadlessRunner.PumpDispatcher();

                // Assert - the bubbling GotFocus of the child must not move focus to the container
                Assert.True(textBox.IsFocused);
                Assert.False(container.IsFocused);
            }
            finally
            {
                window.Close();
            }
        });

    // When the associated object itself gets focus, the behavior focuses it again, which changes
    // nothing on Avalonia; what can be observed is the focus it sets when the element is shown.
    [Fact]
    public void ShowingTheAssociatedObject_FocusesIt()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var container = new global::Avalonia.Controls.Border
            {
                Focusable = true,
                Child = new global::Avalonia.Controls.TextBox(),
            };

            var behavior = new Atc.XamlToolkit.Behaviors.KeyboardNavigationBehavior();
            behavior.Attach(container);

            // Act
            var window = HeadlessRunner.ShowInWindow(container);

            try
            {
                HeadlessRunner.PumpDispatcher();

                // Assert
                Assert.True(container.IsFocused);
            }
            finally
            {
                window.Close();
            }
        });
}