namespace Atc.XamlToolkit.Wpf.Tests.Behaviors;

public sealed class FocusBehaviorTests
{
    [Fact]
    public void DetachingBeforeDeferredFocusRuns_DoesNotThrowOnDispatcher()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var textBox = new System.Windows.Controls.TextBox();
            var behavior = new Atc.XamlToolkit.Behaviors.FocusBehavior();
            behavior.Attach(textBox);

            // Act - the focus request is queued on the dispatcher and the behavior is detached before it runs
            behavior.FocusTrigger = new object();
            behavior.Detach();
            var exception = Record.Exception(StaThreadRunner.PumpDispatcher);

            // Assert
            Assert.Null(exception);
        });

    [Fact]
    public void DetachingBeforeDeferredFocusRuns_DoesNotFocusTheElement()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var textBox = new System.Windows.Controls.TextBox();
            var behavior = new Atc.XamlToolkit.Behaviors.FocusBehavior();
            behavior.Attach(textBox);

            var window = StaThreadRunner.ShowInWindow(textBox);

            try
            {
                var focusRequests = 0;
                textBox.PreviewGotKeyboardFocus += (_, _) => focusRequests++;

                // Act - the focus request is queued on the dispatcher and the behavior is detached before it runs
                behavior.FocusTrigger = new object();
                behavior.Detach();
                StaThreadRunner.PumpDispatcher();

                // Assert
                Assert.Equal(0, focusRequests);
            }
            finally
            {
                window.Close();
            }
        });

    [Fact]
    public void FocusTrigger_RequestsKeyboardFocusForAssociatedObject()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var textBox = new System.Windows.Controls.TextBox();
            var behavior = new Atc.XamlToolkit.Behaviors.FocusBehavior();
            behavior.Attach(textBox);

            var window = StaThreadRunner.ShowInWindow(textBox);

            try
            {
                // The preview event is raised for every focus request, also when the window is not the active one.
                var focusRequests = 0;
                textBox.PreviewGotKeyboardFocus += (_, _) => focusRequests++;

                // Act
                behavior.FocusTrigger = new object();
                StaThreadRunner.PumpDispatcher();

                // Assert
                Assert.True(focusRequests > 0);
            }
            finally
            {
                window.Close();
            }
        });

    [Fact]
    public void ClickOnATextBoxWithoutFocus_WithSelectAllOnFocus_LeavesAllTextSelected()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var textBox = new System.Windows.Controls.TextBox { Text = "Hello world" };
            var behavior = new Atc.XamlToolkit.Behaviors.FocusBehavior { SelectAllOnFocus = true };
            behavior.Attach(textBox);

            var window = StaThreadRunner.ShowInWindow(textBox);

            try
            {
                // Act
                Click(textBox);
                StaThreadRunner.PumpDispatcher();

                // Assert
                Assert.Equal("Hello world", textBox.SelectedText);
            }
            finally
            {
                window.Close();
            }
        });

    [Fact]
    public void ClickOnATextBox_WithoutSelectAllOnFocus_ReachesTheTextBox()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var textBox = new System.Windows.Controls.TextBox { Text = "Hello world" };
            var behavior = new Atc.XamlToolkit.Behaviors.FocusBehavior();
            behavior.Attach(textBox);

            var window = StaThreadRunner.ShowInWindow(textBox);

            try
            {
                var mouseDowns = 0;
                textBox.AddHandler(UIElement.MouseDownEvent, new MouseButtonEventHandler((_, _) => mouseDowns++), handledEventsToo: true);

                // Act
                Click(textBox);

                // Assert
                Assert.Equal(1, mouseDowns);
            }
            finally
            {
                window.Close();
            }
        });

    [Fact]
    public void ClickOnATextBoxWithFocus_WithSelectAllOnFocus_ReachesTheTextBox()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var textBox = new System.Windows.Controls.TextBox { Text = "Hello world" };
            var behavior = new Atc.XamlToolkit.Behaviors.FocusBehavior { SelectAllOnFocus = true };
            behavior.Attach(textBox);

            var window = StaThreadRunner.ShowInWindow(textBox);

            try
            {
                Keyboard.Focus(textBox);
                StaThreadRunner.PumpDispatcher();
                Assert.SkipUnless(textBox.IsKeyboardFocusWithin, "The test window did not take the keyboard focus.");

                var mouseDowns = 0;
                textBox.AddHandler(UIElement.MouseDownEvent, new MouseButtonEventHandler((_, _) => mouseDowns++), handledEventsToo: true);

                // Act
                Click(textBox);

                // Assert
                Assert.Equal(1, mouseDowns);
            }
            finally
            {
                window.Close();
            }
        });

    /// <summary>
    /// Raises the events of a left mouse button press the way WPF's input does: the preview event
    /// first, and the bubbling event only when no preview handler handled the press. The TextBox's
    /// own MouseDown handler focuses it and moves the caret to the click point.
    /// </summary>
    private static void Click(UIElement element)
    {
        var preview = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
        {
            RoutedEvent = UIElement.PreviewMouseDownEvent,
        };
        element.RaiseEvent(preview);

        if (preview.Handled)
        {
            return;
        }

        element.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
        {
            RoutedEvent = UIElement.MouseDownEvent,
        });
    }
}