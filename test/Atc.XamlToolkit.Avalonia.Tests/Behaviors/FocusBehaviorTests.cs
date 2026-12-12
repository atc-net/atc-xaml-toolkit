namespace Atc.XamlToolkit.Avalonia.Tests.Behaviors;

public sealed class FocusBehaviorTests
{
    [Fact]
    public void DetachingBeforeDeferredFocusRuns_DoesNotFailOnDispatcher()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            // The unobserved-exception event is process-wide and fires when a faulted
            // operation is garbage collected. Run and collect whatever earlier tests left
            // behind first, so only this test's own dispatcher work is observed below.
            HeadlessRunner.PumpDispatcher();
            CollectGarbage();

            var failures = new List<Exception>();
            EventHandler<UnobservedTaskExceptionEventArgs> handler = (_, e) =>
            {
                if (e.Exception.ToString().Contains(nameof(Atc.XamlToolkit.Behaviors.FocusBehavior), StringComparison.Ordinal))
                {
                    failures.Add(e.Exception);
                }
            };
            var textBox = new global::Avalonia.Controls.TextBox();
            var behavior = new Atc.XamlToolkit.Behaviors.FocusBehavior();
            behavior.Attach(textBox);

            TaskScheduler.UnobservedTaskException += handler;

            try
            {
                // Act - the focus request is queued on the dispatcher and the behavior is detached before it runs
                behavior.FocusTrigger = new object();
                behavior.Detach();
                var exception = Record.Exception(HeadlessRunner.PumpDispatcher);
                CollectGarbage();

                // Assert
                Assert.Null(exception);
                Assert.Empty(failures);
            }
            finally
            {
                TaskScheduler.UnobservedTaskException -= handler;
            }
        });

    [Fact]
    public void DetachingBeforeDeferredFocusRuns_DoesNotFocusTheElement()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var textBox = new global::Avalonia.Controls.TextBox();
            var other = new global::Avalonia.Controls.TextBox();
            var panel = new global::Avalonia.Controls.StackPanel();
            panel.Children.Add(other);
            panel.Children.Add(textBox);

            var behavior = new Atc.XamlToolkit.Behaviors.FocusBehavior();
            behavior.Attach(textBox);

            var window = HeadlessRunner.ShowInWindow(panel);

            try
            {
                other.Focus();

                // Act - the focus request is queued on the dispatcher and the behavior is detached before it runs
                behavior.FocusTrigger = new object();
                behavior.Detach();
                HeadlessRunner.PumpDispatcher();

                // Assert
                Assert.False(textBox.IsFocused);
                Assert.True(other.IsFocused);
            }
            finally
            {
                window.Close();
            }
        });

    [Fact]
    public void FocusTrigger_FocusesAssociatedObject()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var textBox = new global::Avalonia.Controls.TextBox();
            var other = new global::Avalonia.Controls.TextBox();
            var panel = new global::Avalonia.Controls.StackPanel();
            panel.Children.Add(other);
            panel.Children.Add(textBox);

            var behavior = new Atc.XamlToolkit.Behaviors.FocusBehavior();
            behavior.Attach(textBox);

            var window = HeadlessRunner.ShowInWindow(panel);

            try
            {
                other.Focus();

                // Act
                behavior.FocusTrigger = new object();
                HeadlessRunner.PumpDispatcher();

                // Assert
                Assert.True(textBox.IsFocused);
            }
            finally
            {
                window.Close();
            }
        });

    [Fact]
    public void FocusTrigger_FocusesAgain_WhenSetToTheSameValueAfterNull()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var trigger = new object();
            var textBox = new global::Avalonia.Controls.TextBox();
            var other = new global::Avalonia.Controls.TextBox();
            var panel = new global::Avalonia.Controls.StackPanel();
            panel.Children.Add(other);
            panel.Children.Add(textBox);

            var behavior = new Atc.XamlToolkit.Behaviors.FocusBehavior();
            behavior.Attach(textBox);

            var window = HeadlessRunner.ShowInWindow(panel);

            try
            {
                behavior.FocusTrigger = trigger;
                HeadlessRunner.PumpDispatcher();
                Assert.True(textBox.IsFocused);
                other.Focus();
                Assert.False(textBox.IsFocused);

                // Act
                behavior.FocusTrigger = null;
                behavior.FocusTrigger = trigger;
                HeadlessRunner.PumpDispatcher();

                // Assert
                Assert.True(textBox.IsFocused);
            }
            finally
            {
                window.Close();
            }
        });

    [Fact]
    public void ClickOnATextBoxWithoutFocus_WithSelectAllOnFocus_LeavesAllTextSelected()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var (window, other, textBox) = ShowTwoTextBoxes(selectAllOnFocus: true);

            try
            {
                other.Focus();
                HeadlessRunner.PumpDispatcher();

                // Act
                Click(window, textBox);

                // Assert
                Assert.True(textBox.IsFocused);
                Assert.Equal("Hello world", textBox.SelectedText);
            }
            finally
            {
                window.Close();
            }
        });

    [Fact]
    public void ClickOnATextBoxWithoutFocus_WithoutSelectAllOnFocus_SelectsNothing()
        => HeadlessRunner.Run(() =>
        {
            // Arrange - shows that the click reaches the TextBox and places the caret
            var (window, other, textBox) = ShowTwoTextBoxes(selectAllOnFocus: false);

            try
            {
                other.Focus();
                HeadlessRunner.PumpDispatcher();

                // Act
                Click(window, textBox);

                // Assert
                Assert.True(textBox.IsFocused);
                Assert.Equal(string.Empty, textBox.SelectedText);
            }
            finally
            {
                window.Close();
            }
        });

    [Fact]
    public void ClickOnATextBoxWithFocus_WithSelectAllOnFocus_PlacesTheCaret()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var (window, _, textBox) = ShowTwoTextBoxes(selectAllOnFocus: true);

            try
            {
                textBox.Focus();
                HeadlessRunner.PumpDispatcher();
                Assert.Equal("Hello world", textBox.SelectedText);

                // Act
                Click(window, textBox);

                // Assert
                Assert.Equal(string.Empty, textBox.SelectedText);
            }
            finally
            {
                window.Close();
            }
        });

    // A TextBox only handles a click with its template, and the headless test application has no
    // theme, so the window brings one. A control looks up its theme when it joins the tree, so the
    // theme is added before the content.
    private static (global::Avalonia.Controls.Window Window, global::Avalonia.Controls.TextBox Other, global::Avalonia.Controls.TextBox TextBox) ShowTwoTextBoxes(
        bool selectAllOnFocus)
    {
        var other = new global::Avalonia.Controls.TextBox();
        var textBox = new global::Avalonia.Controls.TextBox { Text = "Hello world" };
        var panel = new global::Avalonia.Controls.StackPanel();
        panel.Children.Add(other);
        panel.Children.Add(textBox);

        var behavior = new Atc.XamlToolkit.Behaviors.FocusBehavior { SelectAllOnFocus = selectAllOnFocus };
        behavior.Attach(textBox);

        var window = new global::Avalonia.Controls.Window
        {
            Width = 200,
            Height = 100,
        };
        window.Styles.Add(new global::Avalonia.Themes.Simple.SimpleTheme());
        window.Content = panel;
        window.Show();
        HeadlessRunner.PumpDispatcher();

        return (window, other, textBox);
    }

    // A left click in the middle of the control, through the window's input, as a mouse gives it.
    private static void Click(
        global::Avalonia.Controls.Window window,
        global::Avalonia.Controls.Control control)
    {
        var point = global::Avalonia.VisualExtensions.TranslatePoint(control, new global::Avalonia.Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)
            ?? throw new InvalidOperationException("The control is not in the window.");

        global::Avalonia.Headless.HeadlessWindowExtensions.MouseDown(window, point, global::Avalonia.Input.MouseButton.Left, global::Avalonia.Input.RawInputModifiers.None);
        global::Avalonia.Headless.HeadlessWindowExtensions.MouseUp(window, point, global::Avalonia.Input.MouseButton.Left, global::Avalonia.Input.RawInputModifiers.None);
        HeadlessRunner.PumpDispatcher();
    }

    [SuppressMessage("Critical Code Smell", "S1215:\"GC.Collect\" should not be called", Justification = "The test verifies that no faulted dispatcher operation is left unobserved.")]
    private static void CollectGarbage()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }
}