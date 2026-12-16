namespace Atc.XamlToolkit.WinUI.Tests.Behaviors;

[Collection(nameof(XamlWindowGroup))]
public sealed class AnimationBehaviorTests(XamlUiThread ui)
{
    [Fact]
    public async Task SlideAndScale_KeepTheElementsOwnTransform_AndShareOneGroup()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var (border, ownTransform) = host.Run(() =>
        {
            var rotate = new Microsoft.UI.Xaml.Media.RotateTransform { Angle = 30 };
            return (new Border { Width = 100, Height = 40, RenderTransform = rotate }, rotate);
        });

        await host.ShowAsync(border);

        host.Run(() =>
        {
            var slide = new AnimationBehavior { AnimationType = AnimationType.SlideInFromLeft, Duration = 1 };
            var scale = new AnimationBehavior { AnimationType = AnimationType.ScaleIn, Duration = 1 };
            slide.Attach(border);
            scale.Attach(border);

            slide.AnimationTrigger = 1;
            var group = GetAnimationGroup(border);

            // Act
            scale.AnimationTrigger = 1;
            slide.AnimationTrigger = 2;
            scale.AnimationTrigger = 2;

            // Assert - one group: the scale first, the element's own transform next, the translation last
            Assert.Same(group, GetAnimationGroup(border));
            Assert.Equal(3, group.Children.Count);
            Assert.Same(ownTransform, group.Children[1]);
            Assert.Equal(30, ownTransform.Angle);
        });
    }

    [Fact]
    public async Task Scale_IsAboutTheCentreOfTheElement_AlsoAfterItsSizeChanges()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var border = host.Run(() => new Border { Width = 100, Height = 40 });
        await host.ShowAsync(border);

        var scale = host.Run(() =>
        {
            var behavior = new AnimationBehavior { AnimationType = AnimationType.ScaleIn, Duration = 1 };
            behavior.Attach(border);
            behavior.AnimationTrigger = 1;
            return GetAnimationScale(border);
        });

        Assert.True(host.Run(() => IsAt(scale.CenterX, 50) && IsAt(scale.CenterY, 20)));

        // Act
        host.Run(() => border.Width = 200);

        // Assert
        Assert.True(await host.WaitUntilAsync(() => IsAt(scale.CenterX, 100) && IsAt(scale.CenterY, 20)));
        Assert.Equal(new Windows.Foundation.Point(0, 0), host.Run(() => border.RenderTransformOrigin));
    }

    /// <summary>
    /// The behavior's group: its scale first and its translation last.
    /// </summary>
    private static Microsoft.UI.Xaml.Media.TransformGroup GetAnimationGroup(
        UIElement element)
    {
        var group = Assert.IsType<Microsoft.UI.Xaml.Media.TransformGroup>(element.RenderTransform);
        Assert.IsType<Microsoft.UI.Xaml.Media.ScaleTransform>(group.Children[0]);
        Assert.IsType<Microsoft.UI.Xaml.Media.TranslateTransform>(group.Children[group.Children.Count - 1]);
        return group;
    }

    private static Microsoft.UI.Xaml.Media.ScaleTransform GetAnimationScale(
        UIElement element)
        => (Microsoft.UI.Xaml.Media.ScaleTransform)GetAnimationGroup(element).Children[0];

    private static bool IsAt(
        double value,
        double expected)
        => System.Math.Abs(value - expected) < 0.000001;
}