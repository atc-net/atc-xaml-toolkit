namespace Atc.XamlToolkit.Behaviors;

/// <summary>
/// A behavior that provides simple animations for UI elements in WinUI applications.
/// Supports fade, slide, and scale animations triggered by property changes.
/// </summary>
/// <remarks>
/// The slide and scale animations keep the element's own <see cref="UIElement.RenderTransform"/>. The element's
/// RenderTransform becomes a <see cref="Microsoft.UI.Xaml.Media.TransformGroup"/> of the animations' scale, the element's
/// own transform and the animations' translation, which every AnimationBehavior on the element shares, so a slide and a
/// scale on the same element both show. The scale is about the centre of the element;
/// <see cref="UIElement.RenderTransformOrigin"/> is not changed.
/// </remarks>
public class AnimationBehavior : Microsoft.Xaml.Interactivity.Behavior<FrameworkElement>
{
    /// <summary>
    /// The transforms of the slide and scale animations of an element (AnimationTransforms): one set per element,
    /// which every AnimationBehavior on it shares.
    /// </summary>
    private static readonly DependencyProperty AnimationTransformsProperty = DependencyProperty.RegisterAttached(
        nameof(AnimationTransforms),
        typeof(object),
        typeof(AnimationBehavior),
        new PropertyMetadata(defaultValue: null));

    /// <summary>
    /// Dependency property for the animation trigger.
    /// </summary>
    public static readonly DependencyProperty AnimationTriggerProperty = DependencyProperty.Register(
        nameof(AnimationTrigger),
        typeof(object),
        typeof(AnimationBehavior),
        new PropertyMetadata(defaultValue: null, OnAnimationTriggerChanged));

    /// <summary>
    /// Dependency property for the animation type.
    /// </summary>
    public static readonly DependencyProperty AnimationTypeProperty = DependencyProperty.Register(
        nameof(AnimationType),
        typeof(AnimationType),
        typeof(AnimationBehavior),
        new PropertyMetadata(AnimationType.FadeIn));

    /// <summary>
    /// Dependency property for the animation duration in milliseconds.
    /// </summary>
    public static readonly DependencyProperty DurationProperty = DependencyProperty.Register(
        nameof(Duration),
        typeof(int),
        typeof(AnimationBehavior),
        new PropertyMetadata(300));

    /// <summary>
    /// Dependency property to auto-start animation on load.
    /// </summary>
    public static readonly DependencyProperty AutoStartProperty = DependencyProperty.Register(
        nameof(AutoStart),
        typeof(bool),
        typeof(AnimationBehavior),
        new PropertyMetadata(BooleanBoxes.FalseBox));

    /// <summary>
    /// Gets or sets the trigger value. When changed, the animation will play.
    /// </summary>
    public object? AnimationTrigger
    {
        get => GetValue(AnimationTriggerProperty);
        set => SetValue(AnimationTriggerProperty, value);
    }

    /// <summary>
    /// Gets or sets the type of animation to play.
    /// </summary>
    public AnimationType AnimationType
    {
        get => (AnimationType)GetValue(AnimationTypeProperty);
        set => SetValue(AnimationTypeProperty, value);
    }

    /// <summary>
    /// Gets or sets the duration of the animation in milliseconds.
    /// </summary>
    public int Duration
    {
        get => (int)GetValue(DurationProperty);
        set => SetValue(DurationProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the animation should start automatically when loaded.
    /// </summary>
    public bool AutoStart
    {
        get => (bool)GetValue(AutoStartProperty);
        set => SetValue(AutoStartProperty, BooleanBoxes.Box(value));
    }

    /// <inheritdoc />
    protected override void OnAttached()
    {
        base.OnAttached();

        if (AssociatedObject is not null)
        {
            AssociatedObject.Loaded += OnLoaded;
        }
    }

    /// <inheritdoc />
    protected override void OnDetaching()
    {
        if (AssociatedObject is not null)
        {
            AssociatedObject.Loaded -= OnLoaded;
        }

        base.OnDetaching();
    }

    private static void OnAnimationTriggerChanged(
        DependencyObject d,
        DependencyPropertyChangedEventArgs e)
    {
        if (d is AnimationBehavior behavior && e.NewValue is not null)
        {
            behavior.PlayAnimation();
        }
    }

    private void OnLoaded(
        object sender,
        RoutedEventArgs e)
    {
        if (AutoStart)
        {
            PlayAnimation();
        }
    }

    private void PlayAnimation()
    {
        if (AssociatedObject is null)
        {
            return;
        }

        var duration = TimeSpan.FromMilliseconds(Duration);

        switch (AnimationType)
        {
            case AnimationType.FadeIn:
                AnimateFadeIn(duration);
                break;
            case AnimationType.FadeOut:
                AnimateFadeOut(duration);
                break;
            case AnimationType.SlideInFromLeft:
                AnimateSlideIn(duration, -100, 0);
                break;
            case AnimationType.SlideInFromRight:
                AnimateSlideIn(duration, 100, 0);
                break;
            case AnimationType.SlideInFromTop:
                AnimateSlideIn(duration, 0, -100);
                break;
            case AnimationType.SlideInFromBottom:
                AnimateSlideIn(duration, 0, 100);
                break;
            case AnimationType.ScaleIn:
                AnimateScale(duration, 0, 1);
                break;
            case AnimationType.ScaleOut:
                AnimateScale(duration, 1, 0);
                break;
        }
    }

    private void AnimateFadeIn(TimeSpan duration)
    {
        var animation = new Microsoft.UI.Xaml.Media.Animation.DoubleAnimation
        {
            From = 0,
            To = 1,
            Duration = duration,
            EasingFunction = new Microsoft.UI.Xaml.Media.Animation.CubicEase { EasingMode = Microsoft.UI.Xaml.Media.Animation.EasingMode.EaseOut },
        };

        Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTarget(animation, AssociatedObject);
        Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTargetProperty(animation, "Opacity");

        var storyboard = new Microsoft.UI.Xaml.Media.Animation.Storyboard
        {
            FillBehavior = Microsoft.UI.Xaml.Media.Animation.FillBehavior.HoldEnd,
        };
        storyboard.Children.Add(animation);
        storyboard.Begin();
    }

    private void AnimateFadeOut(TimeSpan duration)
    {
        // No From: the fade starts at the opacity the element has now, also when it interrupts a fade-in.
        var animation = new Microsoft.UI.Xaml.Media.Animation.DoubleAnimation
        {
            To = 0,
            Duration = duration,
            EasingFunction = new Microsoft.UI.Xaml.Media.Animation.CubicEase { EasingMode = Microsoft.UI.Xaml.Media.Animation.EasingMode.EaseIn },
        };

        Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTarget(animation, AssociatedObject);
        Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTargetProperty(animation, "Opacity");

        var storyboard = new Microsoft.UI.Xaml.Media.Animation.Storyboard
        {
            FillBehavior = Microsoft.UI.Xaml.Media.Animation.FillBehavior.HoldEnd,
        };
        storyboard.Children.Add(animation);
        storyboard.Begin();
    }

    private void AnimateSlideIn(
        TimeSpan duration,
        double fromX,
        double fromY)
    {
        var translateTransform = GetTransforms(AssociatedObject).Translate;

        // Set initial values
        translateTransform.X = fromX;
        translateTransform.Y = fromY;

        var storyboard = new Microsoft.UI.Xaml.Media.Animation.Storyboard
        {
            FillBehavior = Microsoft.UI.Xaml.Media.Animation.FillBehavior.HoldEnd,
        };

        if (System.Math.Abs(fromX) > 0.01)
        {
            var animationX = new Microsoft.UI.Xaml.Media.Animation.DoubleAnimation
            {
                From = fromX,
                To = 0,
                Duration = duration,
                EasingFunction = new Microsoft.UI.Xaml.Media.Animation.CubicEase { EasingMode = Microsoft.UI.Xaml.Media.Animation.EasingMode.EaseOut },
            };

            Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTarget(animationX, translateTransform);
            Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTargetProperty(animationX, "X");
            storyboard.Children.Add(animationX);
        }

        if (System.Math.Abs(fromY) > 0.01)
        {
            var animationY = new Microsoft.UI.Xaml.Media.Animation.DoubleAnimation
            {
                From = fromY,
                To = 0,
                Duration = duration,
                EasingFunction = new Microsoft.UI.Xaml.Media.Animation.CubicEase { EasingMode = Microsoft.UI.Xaml.Media.Animation.EasingMode.EaseOut },
            };

            Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTarget(animationY, translateTransform);
            Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTargetProperty(animationY, "Y");
            storyboard.Children.Add(animationY);
        }

        storyboard.Begin();
    }

    private void AnimateScale(
        TimeSpan duration,
        double from,
        double to)
    {
        var scaleTransform = GetTransforms(AssociatedObject).Scale;
        CentreScale(AssociatedObject, scaleTransform);

        // Set initial values
        scaleTransform.ScaleX = from;
        scaleTransform.ScaleY = from;

        var storyboard = new Microsoft.UI.Xaml.Media.Animation.Storyboard
        {
            FillBehavior = Microsoft.UI.Xaml.Media.Animation.FillBehavior.HoldEnd,
        };

        var animationX = new Microsoft.UI.Xaml.Media.Animation.DoubleAnimation
        {
            From = from,
            To = to,
            Duration = duration,
            EasingFunction = new Microsoft.UI.Xaml.Media.Animation.CubicEase { EasingMode = Microsoft.UI.Xaml.Media.Animation.EasingMode.EaseOut },
        };

        var animationY = new Microsoft.UI.Xaml.Media.Animation.DoubleAnimation
        {
            From = from,
            To = to,
            Duration = duration,
            EasingFunction = new Microsoft.UI.Xaml.Media.Animation.CubicEase { EasingMode = Microsoft.UI.Xaml.Media.Animation.EasingMode.EaseOut },
        };

        Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTarget(animationX, scaleTransform);
        Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTargetProperty(animationX, "ScaleX");
        storyboard.Children.Add(animationX);

        Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTarget(animationY, scaleTransform);
        Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTargetProperty(animationY, "ScaleY");
        storyboard.Children.Add(animationY);

        storyboard.Begin();
    }

    /// <summary>
    /// The element's RenderTransform becomes a group of the animations' scale, the element's own transform and the
    /// animations' translation, in that order: the element grows from its centre, and a slide moves it as a whole.
    /// The group is reused while it is the RenderTransform; when something else has taken its place, a new group takes
    /// that transform in. The element's own transform is only referenced, never changed.
    /// </summary>
    private static AnimationTransforms GetTransforms(FrameworkElement element)
    {
        var current = element.GetValue(AnimationTransformsProperty) as AnimationTransforms;
        if (current is not null &&
            ReferenceEquals(element.RenderTransform, current.Group))
        {
            return current;
        }

        if (current is null)
        {
            // Keeps the scale centred when the size changes, also after an animation that played before the first layout
            element.SizeChanged += OnElementSizeChanged;
        }

        // The group is set first, so the element lets go of its own transform before the group takes it in
        var ownTransform = element.RenderTransform;
        var transforms = new AnimationTransforms();
        element.RenderTransform = transforms.Group;

        if (ownTransform is not null)
        {
            transforms.Group.Children.Insert(1, ownTransform);
        }

        element.SetValue(AnimationTransformsProperty, transforms);
        CentreScale(element, transforms.Scale);
        return transforms;
    }

    private static void OnElementSizeChanged(
        object sender,
        SizeChangedEventArgs e)
    {
        if (sender is FrameworkElement element &&
            element.GetValue(AnimationTransformsProperty) is AnimationTransforms transforms)
        {
            CentreScale(element, transforms.Scale);
        }
    }

    /// <summary>
    /// The scale is about the centre of the element, wherever RenderTransformOrigin puts the origin of its transforms.
    /// </summary>
    private static void CentreScale(
        FrameworkElement element,
        Microsoft.UI.Xaml.Media.ScaleTransform scale)
    {
        var origin = element.RenderTransformOrigin;
        scale.CenterX = element.ActualWidth * (0.5 - origin.X);
        scale.CenterY = element.ActualHeight * (0.5 - origin.Y);
    }

    /// <summary>
    /// The transforms of the slide and scale animations of one element, in the group that is its RenderTransform.
    /// </summary>
    private sealed class AnimationTransforms
    {
        public AnimationTransforms()
        {
            Group.Children.Add(Scale);
            Group.Children.Add(Translate);
        }

        public Microsoft.UI.Xaml.Media.TransformGroup Group { get; } = new();

        public Microsoft.UI.Xaml.Media.ScaleTransform Scale { get; } = new();

        public Microsoft.UI.Xaml.Media.TranslateTransform Translate { get; } = new();
    }
}