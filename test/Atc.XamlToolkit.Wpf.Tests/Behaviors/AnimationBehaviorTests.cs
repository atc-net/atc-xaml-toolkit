namespace Atc.XamlToolkit.Wpf.Tests.Behaviors;

public sealed class AnimationBehaviorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AutoStart_PlaysAnimation_WhenAttachedToAnElementThatIsAlreadyLoaded(
        bool autoStart)
        => StaThreadRunner.Run(() =>
        {
            // Arrange - a scale animation gives the element the behavior's transforms when it plays
            var border = new System.Windows.Controls.Border();
            var window = StaThreadRunner.ShowInWindow(border);

            try
            {
                Assert.True(border.IsLoaded);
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
                    Assert.True(GetAnimationScale(border).HasAnimatedProperties);
                }
                else
                {
                    Assert.Same(System.Windows.Media.Transform.Identity, border.RenderTransform);
                }
            }
            finally
            {
                window.Close();
            }
        });

    [Fact]
    public void AutoStart_PlaysAnimation_WhenTheElementIsLoaded()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var border = new System.Windows.Controls.Border();
            var behavior = new Atc.XamlToolkit.Behaviors.AnimationBehavior
            {
                AnimationType = Atc.XamlToolkit.Behaviors.AnimationType.ScaleIn,
                AutoStart = true,
            };

            behavior.Attach(border);
            Assert.Same(System.Windows.Media.Transform.Identity, border.RenderTransform);

            // Act
            var window = StaThreadRunner.ShowInWindow(border);

            try
            {
                // Assert
                Assert.True(GetAnimationScale(border).HasAnimatedProperties);
            }
            finally
            {
                window.Close();
            }
        });

    /// <summary>
    /// A transform a Style sets is frozen, so it cannot be animated: the behavior animates transforms of its own.
    /// </summary>
    /// <param name="animationType">The animation the behavior plays, which changes a transform of the type the element has.</param>
    [Theory]
    [InlineData(Atc.XamlToolkit.Behaviors.AnimationType.ScaleIn)]
    [InlineData(Atc.XamlToolkit.Behaviors.AnimationType.SlideInFromLeft)]
    public void Animation_KeepsTheElementsOwnTransform_AlsoAFrozenOneFromAStyle(
        Atc.XamlToolkit.Behaviors.AnimationType animationType)
        => StaThreadRunner.Run(() =>
        {
            // Arrange - the element's own transform is of the type the animation changes
            System.Windows.Media.Transform ownTransform = animationType == Atc.XamlToolkit.Behaviors.AnimationType.ScaleIn
                ? new System.Windows.Media.ScaleTransform(2, 2)
                : new System.Windows.Media.TranslateTransform(5, 0);
            var style = new Style(typeof(System.Windows.Controls.Border));
            style.Setters.Add(new Setter(UIElement.RenderTransformProperty, ownTransform));
            var border = new System.Windows.Controls.Border { Style = style };
            Assert.True(border.RenderTransform.IsFrozen);
            var ownValue = ownTransform.Value;

            var behavior = new Atc.XamlToolkit.Behaviors.AnimationBehavior { AnimationType = animationType };
            behavior.Attach(border);

            // Act
            behavior.AnimationTrigger = 1;

            // Assert - the scale first, the element's own transform next, the translation last
            var group = GetAnimationGroup(border);
            Assert.Equal(3, group.Children.Count);
            Assert.Same(ownTransform, group.Children[1]);
            Assert.Equal(ownValue, ownTransform.Value);
        });

    [Fact]
    public void SlideAndScale_OnTheSameElement_ShareOneGroup()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var border = new System.Windows.Controls.Border();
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

            // Assert - one group, with a scale and a translation that both animate
            Assert.Same(group, border.RenderTransform);
            Assert.Equal(2, group.Children.Count);
            Assert.True(group.Children[0].HasAnimatedProperties);
            Assert.True(group.Children[1].HasAnimatedProperties);
        });

    /// <summary>
    /// The size is not known before the first layout; the scale is centred when it is.
    /// </summary>
    /// <param name="originX">The X of the element's <c>RenderTransformOrigin</c>.</param>
    /// <param name="originY">The Y of the element's <c>RenderTransformOrigin</c>.</param>
    /// <param name="expectedCenterX">The <c>CenterX</c> of the scale that puts its centre in the middle of the 100 wide element.</param>
    /// <param name="expectedCenterY">The <c>CenterY</c> of the scale that puts its centre in the middle of the 40 high element.</param>
    [Theory]
    [InlineData(0.0, 0.0, 50.0, 20.0)]
    [InlineData(0.5, 0.5, 0.0, 0.0)]
    [InlineData(1.0, 1.0, -50.0, -20.0)]
    public void Scale_PlayedBeforeTheFirstLayout_IsAboutTheCentreOfTheElement(
        double originX,
        double originY,
        double expectedCenterX,
        double expectedCenterY)
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var origin = new Point(originX, originY);
            var border = new System.Windows.Controls.Border
            {
                Width = 100,
                Height = 40,
                RenderTransformOrigin = origin,
            };
            var behavior = new Atc.XamlToolkit.Behaviors.AnimationBehavior { AnimationType = Atc.XamlToolkit.Behaviors.AnimationType.ScaleIn };
            behavior.Attach(border);
            behavior.AnimationTrigger = 1;

            // Act
            var window = StaThreadRunner.ShowInWindow(border);

            try
            {
                // Assert
                var scale = GetAnimationScale(border);
                Assert.Equal(expectedCenterX, scale.CenterX);
                Assert.Equal(expectedCenterY, scale.CenterY);
                Assert.Equal(origin, border.RenderTransformOrigin);
            }
            finally
            {
                window.Close();
            }
        });

    /// <summary>
    /// The behavior's group: its scale first and its translation last.
    /// </summary>
    private static System.Windows.Media.TransformGroup GetAnimationGroup(
        UIElement element)
    {
        var group = Assert.IsType<System.Windows.Media.TransformGroup>(element.RenderTransform);
        Assert.IsType<System.Windows.Media.ScaleTransform>(group.Children[0]);
        Assert.IsType<System.Windows.Media.TranslateTransform>(group.Children[^1]);
        return group;
    }

    private static System.Windows.Media.ScaleTransform GetAnimationScale(
        UIElement element)
        => (System.Windows.Media.ScaleTransform)GetAnimationGroup(element).Children[0];
}