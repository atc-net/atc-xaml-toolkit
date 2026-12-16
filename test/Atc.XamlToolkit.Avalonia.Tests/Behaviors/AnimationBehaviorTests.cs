namespace Atc.XamlToolkit.Avalonia.Tests.Behaviors;

public sealed class AnimationBehaviorTests
{
    [Fact]
    [SuppressMessage("Critical Code Smell", "S1215:\"GC.Collect\" should not be called", Justification = "The test verifies that the behavior can be garbage collected.")]
    public void AttachedBehavior_IsCollectable_WhenNoLongerReferenced()
    {
        // Arrange
        var behaviorReference = CreateAttachedBehavior();

        // Act
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        // Assert - nothing static (such as a class-level property observable) may keep the behavior alive
        Assert.False(behaviorReference.IsAlive);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AutoStart_PlaysAnimation_WhenAttachedToAnElementThatIsAlreadyInTheVisualTree(
        bool autoStart)
        => HeadlessRunner.Run(() =>
        {
            // Arrange - a scale animation gives the element the behavior's transforms when it plays
            var border = new global::Avalonia.Controls.Border();
            var window = HeadlessRunner.ShowInWindow(border);

            try
            {
                var behavior = new Atc.XamlToolkit.Behaviors.AnimationBehavior
                {
                    AnimationType = Atc.XamlToolkit.Behaviors.AnimationType.ScaleIn,
                    AutoStart = autoStart,
                };

                // Act
                behavior.Attach(border);

                // Assert
                if (autoStart)
                {
                    GetAnimationGroup(border);
                }
                else
                {
                    Assert.Null(border.RenderTransform);
                }
            }
            finally
            {
                window.Close();
            }
        });

    [Fact]
    public void AutoStart_PlaysAnimation_WhenTheElementIsAttachedToTheVisualTree()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var border = new global::Avalonia.Controls.Border();
            var behavior = new Atc.XamlToolkit.Behaviors.AnimationBehavior
            {
                AnimationType = Atc.XamlToolkit.Behaviors.AnimationType.ScaleIn,
                AutoStart = true,
            };

            behavior.Attach(border);
            Assert.Null(border.RenderTransform);

            // Act
            var window = HeadlessRunner.ShowInWindow(border);

            try
            {
                // Assert
                GetAnimationGroup(border);
            }
            finally
            {
                window.Close();
            }
        });

    [Fact]
    public void AnimationTrigger_PlaysAgain_WhenSetToTheSameValueAfterNull()
        => HeadlessRunner.Run(() =>
        {
            // Arrange - a scale animation gives the element the behavior's transforms when it plays
            var trigger = new object();
            var border = new global::Avalonia.Controls.Border();
            var behavior = new Atc.XamlToolkit.Behaviors.AnimationBehavior
            {
                AnimationType = Atc.XamlToolkit.Behaviors.AnimationType.ScaleIn,
            };

            behavior.Attach(border);
            behavior.AnimationTrigger = trigger;
            GetAnimationGroup(border);
            border.RenderTransform = null;

            // Act
            behavior.AnimationTrigger = null;
            behavior.AnimationTrigger = trigger;

            // Assert
            GetAnimationGroup(border);
        });

    /// <summary>
    /// Avalonia animates the first transform of the type in the RenderTransform group, so the element's own transform
    /// is in a group of its own, where the animation does not find it.
    /// </summary>
    [Fact]
    public void Slide_PutsTheElementsOwnTransformInAGroupOfItsOwn()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var ownTransform = new global::Avalonia.Media.TranslateTransform(7, 0);
            var border = new global::Avalonia.Controls.Border { RenderTransform = ownTransform };
            var behavior = new Atc.XamlToolkit.Behaviors.AnimationBehavior { AnimationType = Atc.XamlToolkit.Behaviors.AnimationType.SlideInFromLeft };
            behavior.Attach(border);

            // Act
            behavior.AnimationTrigger = 1;

            // Assert - the scale first, the element's own transform in a group next, and the translation last, which
            // starts where the slide starts
            var group = GetAnimationGroup(border);
            Assert.Equal(3, group.Children.Count);
            var ownGroup = Assert.IsType<global::Avalonia.Media.TransformGroup>(group.Children[1]);
            Assert.Same(ownTransform, Assert.Single(ownGroup.Children));
            Assert.Equal(7, ownTransform.X);
            Assert.Equal(-100, ((global::Avalonia.Media.TranslateTransform)group.Children[2]).X);
        });

    /// <summary>
    /// RenderTransform="rotate(45deg)" gives TransformOperations, which is no Transform and cannot be in a group.
    /// </summary>
    [Fact]
    public void Scale_KeepsATransformThatIsNoTransform_AsAMatrixTransform()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var ownTransform = global::Avalonia.Media.Transformation.TransformOperations.Parse("rotate(45deg)");
            var border = new global::Avalonia.Controls.Border { RenderTransform = ownTransform };
            var behavior = new Atc.XamlToolkit.Behaviors.AnimationBehavior { AnimationType = Atc.XamlToolkit.Behaviors.AnimationType.ScaleIn };
            behavior.Attach(border);

            // Act
            behavior.AnimationTrigger = 1;

            // Assert
            var ownGroup = Assert.IsType<global::Avalonia.Media.TransformGroup>(GetAnimationGroup(border).Children[1]);
            var matrixTransform = Assert.IsType<global::Avalonia.Media.MatrixTransform>(Assert.Single(ownGroup.Children));
            Assert.Equal(ownTransform.Value, matrixTransform.Matrix);
        });

    [Fact]
    public void SlideAndScale_OnTheSameElement_ShareOneGroup()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var border = new global::Avalonia.Controls.Border();
            var slide = new Atc.XamlToolkit.Behaviors.AnimationBehavior { AnimationType = Atc.XamlToolkit.Behaviors.AnimationType.SlideInFromLeft };
            var scale = new Atc.XamlToolkit.Behaviors.AnimationBehavior { AnimationType = Atc.XamlToolkit.Behaviors.AnimationType.ScaleIn };
            slide.Attach(border);
            scale.Attach(border);

            slide.AnimationTrigger = 1;
            var group = GetAnimationGroup(border);

            // Act
            scale.AnimationTrigger = 1;
            slide.AnimationTrigger = 2;
            scale.AnimationTrigger = 2;

            // Assert - one group, with one scale and one translation
            Assert.Same(group, GetAnimationGroup(border));
            Assert.Equal(2, group.Children.Count);
        });

    [Fact]
    public void Scale_DoesNotChangeRenderTransformOrigin()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var border = new global::Avalonia.Controls.Border { RenderTransformOrigin = global::Avalonia.RelativePoint.TopLeft };
            var behavior = new Atc.XamlToolkit.Behaviors.AnimationBehavior { AnimationType = Atc.XamlToolkit.Behaviors.AnimationType.ScaleIn };
            behavior.Attach(border);

            // Act
            behavior.AnimationTrigger = 1;

            // Assert
            GetAnimationGroup(border);
            Assert.Equal(global::Avalonia.RelativePoint.TopLeft, border.RenderTransformOrigin);
        });

    /// <summary>
    /// The behavior's group: its scale first and its translation last.
    /// </summary>
    private static global::Avalonia.Media.TransformGroup GetAnimationGroup(
        global::Avalonia.Visual element)
    {
        var group = Assert.IsType<global::Avalonia.Media.TransformGroup>(element.RenderTransform);
        Assert.IsType<global::Avalonia.Media.ScaleTransform>(group.Children[0]);
        Assert.IsType<global::Avalonia.Media.TranslateTransform>(group.Children[^1]);
        return group;
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static WeakReference CreateAttachedBehavior()
    {
        var behavior = new Atc.XamlToolkit.Behaviors.AnimationBehavior();
        behavior.Attach(new global::Avalonia.Controls.Border());
        return new WeakReference(behavior);
    }
}