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

    /// <summary>
    /// When the associated object itself gets focus, the behavior focuses it again, which changes
    /// nothing on Avalonia; what can be observed is the focus it sets when the element is shown.
    /// </summary>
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

    [Fact]
    public void KeyWithACommand_InAChildTextBox_RunsTheCommandBeforeTheTextBoxGetsTheKey()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var runs = 0;
            var (window, textBox) = ShowTextBoxInBehaviorPanel(new Atc.XamlToolkit.Behaviors.KeyboardNavigationBehavior
            {
                LeftCommand = new RelayCommand(() => runs++),
            });

            try
            {
                textBox.CaretIndex = 2;

                // Act
                PressKey(window, global::Avalonia.Input.Key.Left, global::Avalonia.Input.PhysicalKey.ArrowLeft);

                // Assert - the behavior listens in the tunnelling phase, as on WPF and WinUI, so it takes the key
                Assert.Equal(1, runs);
                Assert.Equal(2, textBox.CaretIndex);
            }
            finally
            {
                window.Close();
            }
        });

    [Fact]
    public void KeyWithoutACommand_InAChildTextBox_GoesOnToTheTextBox()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var runs = 0;
            var (window, textBox) = ShowTextBoxInBehaviorPanel(new Atc.XamlToolkit.Behaviors.KeyboardNavigationBehavior
            {
                LeftCommand = new RelayCommand(() => runs++),
            });

            try
            {
                textBox.CaretIndex = 1;

                // Act
                PressKey(window, global::Avalonia.Input.Key.Right, global::Avalonia.Input.PhysicalKey.ArrowRight);

                // Assert
                Assert.Equal(0, runs);
                Assert.Equal(2, textBox.CaretIndex);
            }
            finally
            {
                window.Close();
            }
        });

    /// <summary>
    /// A TextBox only handles keys with its template, so the window brings a theme, added before the content.
    /// </summary>
    private static (global::Avalonia.Controls.Window Window, global::Avalonia.Controls.TextBox TextBox) ShowTextBoxInBehaviorPanel(
        Atc.XamlToolkit.Behaviors.KeyboardNavigationBehavior behavior)
    {
        var textBox = new global::Avalonia.Controls.TextBox { Text = "ab" };
        var panel = new global::Avalonia.Controls.StackPanel();
        panel.Children.Add(textBox);
        behavior.Attach(panel);

        var window = new global::Avalonia.Controls.Window
        {
            Width = 200,
            Height = 100,
        };
        window.Styles.Add(new global::Avalonia.Themes.Simple.SimpleTheme());
        window.Content = panel;
        window.Show();
        HeadlessRunner.PumpDispatcher();

        textBox.Focus();
        HeadlessRunner.PumpDispatcher();
        Assert.True(textBox.IsFocused);

        return (window, textBox);
    }

    private static void PressKey(
        global::Avalonia.Controls.Window window,
        global::Avalonia.Input.Key key,
        global::Avalonia.Input.PhysicalKey physicalKey)
    {
        global::Avalonia.Headless.HeadlessWindowExtensions.KeyPress(window, key, global::Avalonia.Input.RawInputModifiers.None, physicalKey, keySymbol: null);
        global::Avalonia.Headless.HeadlessWindowExtensions.KeyRelease(window, key, global::Avalonia.Input.RawInputModifiers.None, physicalKey, keySymbol: null);
        HeadlessRunner.PumpDispatcher();
    }
}