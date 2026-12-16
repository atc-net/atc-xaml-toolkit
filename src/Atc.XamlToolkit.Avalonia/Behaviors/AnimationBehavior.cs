namespace Atc.XamlToolkit.Behaviors;

/// <summary>
/// A behavior that provides simple animations for UI elements in Avalonia applications.
/// Supports fade, slide, and scale animations triggered by property changes.
/// </summary>
/// <remarks>
/// The slide and scale animations keep the element's own <see cref="Visual.RenderTransform"/>. The element's
/// RenderTransform becomes a <see cref="TransformGroup"/> of the animations' scale, a group with the element's own
/// transform and the animations' translation, which every AnimationBehavior on the element shares, so a slide and a
/// scale on the same element both show. The scale is about <see cref="Visual.RenderTransformOrigin"/>, the centre of
/// the element unless it is set, which the behavior does not change.
/// </remarks>
[SuppressMessage("", "MA0015:The expression does not match a parameter", Justification = "OK")]
public class AnimationBehavior : Avalonia.Xaml.Interactivity.Behavior<Control>
{
    /// <summary>
    /// The transforms of the slide and scale animations of an element (AnimationTransforms): one set per element,
    /// which every AnimationBehavior on it shares.
    /// </summary>
    private static readonly AttachedProperty<object?> AnimationTransformsProperty =
        AvaloniaProperty.RegisterAttached<AnimationBehavior, Control, object?>(nameof(AnimationTransforms));

    /// <summary>
    /// Styled property for the animation trigger.
    /// </summary>
    public static readonly StyledProperty<object?> AnimationTriggerProperty =
        AvaloniaProperty.Register<AnimationBehavior, object?>(nameof(AnimationTrigger));

    /// <summary>
    /// Styled property for the animation type.
    /// </summary>
    public static readonly StyledProperty<AnimationType> AnimationTypeProperty =
        AvaloniaProperty.Register<AnimationBehavior, AnimationType>(nameof(AnimationType));

    /// <summary>
    /// Styled property for the animation duration in milliseconds.
    /// </summary>
    public static readonly StyledProperty<int> DurationProperty =
        AvaloniaProperty.Register<AnimationBehavior, int>(nameof(Duration), 300);

    /// <summary>
    /// Styled property to auto-start animation on load.
    /// </summary>
    public static readonly StyledProperty<bool> AutoStartProperty =
        AvaloniaProperty.Register<AnimationBehavior, bool>(nameof(AutoStart));

    private object? lastTrigger;

    /// <summary>
    /// The run of each kind that is still playing or still holds its end value (FillMode.Forward).
    /// </summary>
    private CancellationTokenSource? fadeRun;
    private CancellationTokenSource? slideRun;
    private CancellationTokenSource? scaleRun;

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
        get => GetValue(AnimationTypeProperty);
        set => SetValue(AnimationTypeProperty, value);
    }

    /// <summary>
    /// Gets or sets the duration of the animation in milliseconds.
    /// </summary>
    public int Duration
    {
        get => GetValue(DurationProperty);
        set => SetValue(DurationProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the animation should start automatically when loaded.
    /// </summary>
    public bool AutoStart
    {
        get => GetValue(AutoStartProperty);
        set => SetValue(AutoStartProperty, value);
    }

    /// <inheritdoc />
    protected override void OnAttached()
    {
        ArgumentNullException.ThrowIfNull(AssociatedObject);

        base.OnAttached();

        AssociatedObject.AttachedToVisualTree += OnAttachedToVisualTree;

        // An element that is already in the visual tree does not raise AttachedToVisualTree again
        if (AutoStart && Avalonia.VisualTree.VisualExtensions.IsAttachedToVisualTree(AssociatedObject))
        {
            PlayAnimation();
        }
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(
        AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);

        base.OnPropertyChanged(change);

        if (change.Property == AnimationTriggerProperty && AssociatedObject is not null)
        {
            OnAnimationTriggerChanged(change.NewValue);
        }
    }

    /// <inheritdoc />
    protected override void OnDetaching()
    {
        if (AssociatedObject is not null)
        {
            AssociatedObject.AttachedToVisualTree -= OnAttachedToVisualTree;
        }

        base.OnDetaching();
    }

    private void OnAnimationTriggerChanged(object? newTrigger)
    {
        // Clearing the trigger is remembered too, so setting the same value again plays the animation again
        var isChanged = !Equals(newTrigger, lastTrigger);
        lastTrigger = newTrigger;

        if (newTrigger is not null && isChanged)
        {
            PlayAnimation();
        }
    }

    private void OnAttachedToVisualTree(
        object? sender,
        EventArgs e)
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

    /// <summary>
    /// Stops the run of the same kind before the next starts, as WPF does when an animation of the same property
    /// begins; runs of the other kinds go on. Without it, every run would hold its end value for as long as the
    /// element lives, and the newest would not always win.
    /// </summary>
    private static CancellationToken Replace(ref CancellationTokenSource? run)
    {
        run?.Cancel();
        run = new CancellationTokenSource();
        return run.Token;
    }

    private void AnimateFadeIn(TimeSpan duration)
    {
        ArgumentNullException.ThrowIfNull(AssociatedObject);

        var animation = new Animation
        {
            Duration = duration,
            Easing = new CubicEaseOut(),
            FillMode = FillMode.Forward,
            Children =
            {
                new KeyFrame
                {
                    Cue = new Cue(0),
                    Setters =
                    {
                        new Avalonia.Styling.Setter(Visual.OpacityProperty, 0.0),
                    },
                },
                new KeyFrame
                {
                    Cue = new Cue(1),
                    Setters =
                    {
                        new Avalonia.Styling.Setter(Visual.OpacityProperty, 1.0),
                    },
                },
            },
        };

        _ = animation.RunAsync(AssociatedObject, Replace(ref fadeRun));
    }

    private void AnimateFadeOut(TimeSpan duration)
    {
        ArgumentNullException.ThrowIfNull(AssociatedObject);

        // From the opacity it has now, read before the fade still running is stopped, so a fade-out that
        // interrupts a fade-in does not jump to fully visible first.
        var animation = new Animation
        {
            Duration = duration,
            Easing = new CubicEaseIn(),
            FillMode = FillMode.Forward,
            Children =
            {
                new KeyFrame
                {
                    Cue = new Cue(0),
                    Setters =
                    {
                        new Avalonia.Styling.Setter(Visual.OpacityProperty, AssociatedObject.Opacity),
                    },
                },
                new KeyFrame
                {
                    Cue = new Cue(1),
                    Setters =
                    {
                        new Avalonia.Styling.Setter(Visual.OpacityProperty, 0.0),
                    },
                },
            },
        };

        _ = animation.RunAsync(AssociatedObject, Replace(ref fadeRun));
    }

    private void AnimateSlideIn(
        TimeSpan duration,
        double fromX,
        double fromY)
    {
        ArgumentNullException.ThrowIfNull(AssociatedObject);

        var transform = GetTransforms(AssociatedObject).Translate;

        // Set initial values
        transform.X = fromX;
        transform.Y = fromY;

        var animation = new Animation
        {
            Duration = duration,
            Easing = new CubicEaseOut(),
            FillMode = FillMode.Forward,
        };

        if (System.Math.Abs(fromX) > 0.01)
        {
            AddTranslateKeyFrames(animation, TranslateTransform.XProperty, fromX, 0.0);
        }

        if (System.Math.Abs(fromY) > 0.01)
        {
            AddTranslateKeyFrames(animation, TranslateTransform.YProperty, fromY, 0.0);
        }

        // Run on the element: Avalonia animates the first transform of the type in its RenderTransform group
        _ = animation.RunAsync(AssociatedObject, Replace(ref slideRun));
    }

    private static void AddTranslateKeyFrames(
        Animation animation,
        AvaloniaProperty property,
        double from,
        double to)
    {
        animation.Children.Add(new KeyFrame
        {
            Cue = new Cue(0),
            Setters =
            {
                new Avalonia.Styling.Setter
                {
                    Property = property,
                    Value = from,
                },
            },
        });
        animation.Children.Add(new KeyFrame
        {
            Cue = new Cue(1),
            Setters =
            {
                new Avalonia.Styling.Setter
                {
                    Property = property,
                    Value = to,
                },
            },
        });
    }

    private void AnimateScale(
        TimeSpan duration,
        double from,
        double to)
    {
        ArgumentNullException.ThrowIfNull(AssociatedObject);

        var transform = GetTransforms(AssociatedObject).Scale;

        // Set initial values
        transform.ScaleX = from;
        transform.ScaleY = from;

        var animation = CreateScaleAnimation(duration, from, to);

        // Run on the element: Avalonia animates the first transform of the type in its RenderTransform group
        _ = animation.RunAsync(AssociatedObject, Replace(ref scaleRun));
    }

    private static Animation CreateScaleAnimation(
        TimeSpan duration,
        double from,
        double to)
        => new()
        {
            Duration = duration,
            Easing = new CubicEaseOut(),
            FillMode = FillMode.Forward,
            Children =
            {
                new KeyFrame
                {
                    Cue = new Cue(0),
                    Setters =
                    {
                        new Avalonia.Styling.Setter
                        {
                            Property = ScaleTransform.ScaleXProperty,
                            Value = from,
                        },
                        new Avalonia.Styling.Setter
                        {
                            Property = ScaleTransform.ScaleYProperty,
                            Value = from,
                        },
                    },
                },
                new KeyFrame
                {
                    Cue = new Cue(1),
                    Setters =
                    {
                        new Avalonia.Styling.Setter
                        {
                            Property = ScaleTransform.ScaleXProperty,
                            Value = to,
                        },
                        new Avalonia.Styling.Setter
                        {
                            Property = ScaleTransform.ScaleYProperty,
                            Value = to,
                        },
                    },
                },
            },
        };

    /// <summary>
    /// The element's RenderTransform becomes a group of the animations' scale, the element's own transform and the
    /// animations' translation, in that order: the element grows from RenderTransformOrigin, and a slide moves it as a
    /// whole. The animations run on the element, where Avalonia animates the first ScaleTransform or TranslateTransform
    /// of the group, so the element's own transform is in a group of its own, where it is not found, and is never
    /// changed. A transform that is no Transform (TransformOperations, which RenderTransform="rotate(45deg)" gives) is
    /// immutable, so a MatrixTransform of its value takes its place. The group is reused while it is the
    /// RenderTransform; when something else has taken its place, a new group takes that transform in.
    /// </summary>
    private static AnimationTransforms GetTransforms(Control element)
    {
        if (element.GetValue(AnimationTransformsProperty) is AnimationTransforms current &&
            ReferenceEquals(element.RenderTransform, current.Group))
        {
            return current;
        }

        var ownTransform = element.RenderTransform;
        var transforms = new AnimationTransforms();
        element.RenderTransform = transforms.Group;

        if (ownTransform is not null)
        {
            var ownGroup = new TransformGroup();
            ownGroup.Children.Add(ownTransform as Transform ?? new MatrixTransform(ownTransform.Value));
            transforms.Group.Children.Insert(1, ownGroup);
        }

        element.SetValue(AnimationTransformsProperty, transforms);
        return transforms;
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

        public TransformGroup Group { get; } = new();

        public ScaleTransform Scale { get; } = new();

        public TranslateTransform Translate { get; } = new();
    }
}