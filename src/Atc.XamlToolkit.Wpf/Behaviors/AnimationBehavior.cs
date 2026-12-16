namespace Atc.XamlToolkit.Behaviors;

/// <summary>
/// A behavior that provides simple animations for UI elements in WPF applications.
/// Supports fade, slide, and scale animations triggered by property changes.
/// </summary>
/// <remarks>
/// The slide and scale animations keep the element's own <see cref="UIElement.RenderTransform"/>. The element's
/// RenderTransform becomes a <see cref="System.Windows.Media.TransformGroup"/> of the animations' scale, the element's
/// own transform and the animations' translation, which every AnimationBehavior on the element shares, so a slide and a
/// scale on the same element both show. The scale is about the centre of the element;
/// <see cref="UIElement.RenderTransformOrigin"/> is not changed.
/// </remarks>
public class AnimationBehavior : Microsoft.Xaml.Behaviors.Behavior<FrameworkElement>
{
    private static readonly System.Windows.Media.Animation.CubicEase EaseInCubic = CreateFrozenCubicEase(System.Windows.Media.Animation.EasingMode.EaseIn);
    private static readonly System.Windows.Media.Animation.CubicEase EaseOutCubic = CreateFrozenCubicEase(System.Windows.Media.Animation.EasingMode.EaseOut);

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

            // An element that is already loaded does not raise Loaded again
            if (AssociatedObject.IsLoaded && AutoStart)
            {
                PlayAnimation();
            }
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
        var animation = new System.Windows.Media.Animation.DoubleAnimation
        {
            From = 0,
            To = 1,
            Duration = duration,
            EasingFunction = EaseOutCubic,
        };

        AssociatedObject.BeginAnimation(UIElement.OpacityProperty, animation);
    }

    private void AnimateFadeOut(TimeSpan duration)
    {
        // No From: the fade starts at the opacity the element has now, also when it interrupts a fade-in.
        var animation = new System.Windows.Media.Animation.DoubleAnimation
        {
            To = 0,
            Duration = duration,
            EasingFunction = EaseInCubic,
        };

        AssociatedObject.BeginAnimation(UIElement.OpacityProperty, animation);
    }

    private void AnimateSlideIn(
        TimeSpan duration,
        double fromX,
        double fromY)
    {
        var transform = GetTransforms(AssociatedObject).Translate;

        if (System.Math.Abs(fromX) > 0.01)
        {
            var animationX = new System.Windows.Media.Animation.DoubleAnimation
            {
                From = fromX,
                To = 0,
                Duration = duration,
                EasingFunction = EaseOutCubic,
            };
            transform.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, animationX);
        }

        if (System.Math.Abs(fromY) > 0.01)
        {
            var animationY = new System.Windows.Media.Animation.DoubleAnimation
            {
                From = fromY,
                To = 0,
                Duration = duration,
                EasingFunction = EaseOutCubic,
            };
            transform.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty, animationY);
        }
    }

    private void AnimateScale(
        TimeSpan duration,
        double from,
        double to)
    {
        var transform = GetTransforms(AssociatedObject).Scale;
        CentreScale(AssociatedObject, transform);

        var animationX = new System.Windows.Media.Animation.DoubleAnimation
        {
            From = from,
            To = to,
            Duration = duration,
            EasingFunction = EaseOutCubic,
        };

        var animationY = new System.Windows.Media.Animation.DoubleAnimation
        {
            From = from,
            To = to,
            Duration = duration,
            EasingFunction = EaseOutCubic,
        };

        transform.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, animationX);
        transform.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, animationY);
    }

    /// <summary>
    /// The element's RenderTransform becomes a group of the animations' scale, the element's own transform and the
    /// animations' translation, in that order: the element grows from its centre, and a slide moves it as a whole.
    /// The group is reused while it is the RenderTransform; when something else has taken its place, a new group takes
    /// that transform in. The element's own transform is only referenced, never changed: one from a Style is frozen.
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

        var ownTransform = element.RenderTransform;
        var transforms = new AnimationTransforms();
        element.RenderTransform = transforms.Group;

        // Transform.Identity, the default, is no transform of the element's own
        if (ownTransform is not null &&
            !ReferenceEquals(ownTransform, System.Windows.Media.Transform.Identity))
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
        System.Windows.Media.ScaleTransform scale)
    {
        var origin = element.RenderTransformOrigin;
        var size = element.RenderSize;
        scale.CenterX = size.Width * (0.5 - origin.X);
        scale.CenterY = size.Height * (0.5 - origin.Y);
    }

    private static System.Windows.Media.Animation.CubicEase CreateFrozenCubicEase(
        System.Windows.Media.Animation.EasingMode mode)
    {
        var ease = new System.Windows.Media.Animation.CubicEase { EasingMode = mode };
        ease.Freeze();
        return ease;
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

        public System.Windows.Media.TransformGroup Group { get; } = new();

        public System.Windows.Media.ScaleTransform Scale { get; } = new();

        public System.Windows.Media.TranslateTransform Translate { get; } = new();
    }
}