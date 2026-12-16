// ReSharper disable InconsistentNaming
namespace Atc.XamlToolkit.SourceGenerators;

/// <summary>
/// The names generated code uses for the types it refers to: with <c>global::</c> and the full
/// namespace, so that a type in the consumer's namespace with the same simple name, or a
/// namespace of the consumer named like a root namespace (<c>MyApp.System</c>), cannot take
/// their place.
/// </summary>
internal static class QualifiedNames
{
    public const string Task = "global::System.Threading.Tasks.Task";
    public const string TaskRun = Task + ".Run";
    public const string CancellationToken = "global::System.Threading.CancellationToken";
    public const string CancellationTokenNone = CancellationToken + ".None";
    public const string Func = "global::System.Func";
    public const string INotifyPropertyChanged = "global::System.ComponentModel.INotifyPropertyChanged";
    public const string PropertyChangedEventHandler = "global::System.ComponentModel.PropertyChangedEventHandler";
    public const string CallerMemberName = "global::System.Runtime.CompilerServices.CallerMemberName";
    public const string EqualityComparer = "global::System.Collections.Generic.EqualityComparer";

    public const string IRelayCommand = "global::Atc.XamlToolkit.Command.IRelayCommand";
    public const string IRelayCommandAsync = "global::Atc.XamlToolkit.Command.IRelayCommandAsync";
    public const string RelayCommand = "global::Atc.XamlToolkit.Command.RelayCommand";
    public const string RelayCommandAsync = "global::Atc.XamlToolkit.Command.RelayCommandAsync";
    public const string PortableRelayCommand = "global::Atc.XamlToolkit.Command.PortableRelayCommand";
    public const string PortableRelayCommandAsync = "global::Atc.XamlToolkit.Command.PortableRelayCommandAsync";
    public const string IUiDispatcher = "global::Atc.XamlToolkit.Threading.IUiDispatcher";
    public const string PropertyChangedEventArgs = "global::System.ComponentModel.PropertyChangedEventArgs";

    public const string PropertyChangedEventArgsCache = "global::Atc.XamlToolkit.Mvvm.PropertyChangedEventArgsCache";
    public const string ICultureChangeListener = "global::Atc.XamlToolkit.Mvvm.ICultureChangeListener";
    public const string CultureChange = "global::Atc.XamlToolkit.Mvvm.CultureChange";

    public const string BooleanBoxes = "global::Atc.XamlToolkit.BooleanBoxes";

    public const string IDisposable = "global::System.IDisposable";
    public const string ListOfString = "global::System.Collections.Generic.List<string>";
    public const string Category = "global::System.ComponentModel.Category";
    public const string Description = "global::System.ComponentModel.Description";

    public const string WpfApplication = "global::System.Windows.Application";
    public const string WinUIDispatcherQueue = "global::Microsoft.UI.Dispatching.DispatcherQueue";

    /// <summary>
    /// On WinUI they are not in the namespace of Color and FontWeight (Windows.UI, Windows.UI.Text).
    /// </summary>
    public const string WinUIColors = "global::Microsoft.UI.Colors";
    public const string WinUIFontWeights = "global::Microsoft.UI.Text.FontWeights";
    public const string AvaloniaDispatcher = "global::Avalonia.Threading.Dispatcher";

    /// <summary>
    /// The property system and routed event types of WPF, for the code only WPF gets.
    /// </summary>
    public const string WpfNamespace = "global::System.Windows";
    public const string WpfDependencyProperty = WpfNamespace + ".DependencyProperty";
    public const string WpfDependencyPropertyKey = WpfNamespace + ".DependencyPropertyKey";
    public const string WpfDependencyObject = WpfNamespace + ".DependencyObject";
    public const string WpfFrameworkPropertyMetadata = WpfNamespace + ".FrameworkPropertyMetadata";
    public const string WpfFrameworkPropertyMetadataOptions = WpfNamespace + ".FrameworkPropertyMetadataOptions";
    public const string WpfAttachedPropertyBrowsableForType = WpfNamespace + ".AttachedPropertyBrowsableForType";
    public const string WpfRoutedEvent = WpfNamespace + ".RoutedEvent";
    public const string WpfRoutedEventArgs = WpfNamespace + ".RoutedEventArgs";
    public const string WpfRoutedEventHandler = WpfNamespace + ".RoutedEventHandler";
    public const string WpfRoutedPropertyChangedEventArgs = WpfNamespace + ".RoutedPropertyChangedEventArgs";
    public const string WpfEventManager = WpfNamespace + ".EventManager";
    public const string WpfRoutingStrategy = WpfNamespace + ".RoutingStrategy";
    public const string WpfUIElement = WpfNamespace + ".UIElement";
    public const string WpfContentElement = WpfNamespace + ".ContentElement";

    public const string AvaloniaProperty = "global::Avalonia.AvaloniaProperty";
    public const string AvaloniaObject = "global::Avalonia.AvaloniaObject";
    public const string AvaloniaStyledProperty = "global::Avalonia.StyledProperty";
    public const string AvaloniaDirectProperty = "global::Avalonia.DirectProperty";
    public const string AvaloniaPropertyChangedEventArgs = "global::Avalonia.AvaloniaPropertyChangedEventArgs";
    public const string AvaloniaBindingMode = "global::Avalonia.Data.BindingMode";

    /// <summary>
    /// Gets the namespace of the platform's property system types: DependencyProperty,
    /// DependencyObject, PropertyMetadata and the like on WPF and WinUI.
    /// </summary>
    /// <param name="xamlPlatform">The platform of the project.</param>
    /// <returns>The namespace with <c>global::</c>.</returns>
    public static string XamlNamespace(XamlPlatform xamlPlatform)
        => xamlPlatform switch
        {
            XamlPlatform.WinUI => "global::Microsoft.UI.Xaml",
            XamlPlatform.Avalonia => "global::Avalonia",
            _ => WpfNamespace,
        };

    /// <summary>
    /// Gets the base type of the objects a property can be set on: DependencyObject on WPF and
    /// WinUI, AvaloniaObject on Avalonia.
    /// </summary>
    /// <param name="xamlPlatform">The platform of the project.</param>
    /// <returns>The type with <c>global::</c> and its namespace.</returns>
    public static string DependencyObject(XamlPlatform xamlPlatform)
        => xamlPlatform == XamlPlatform.Avalonia
            ? AvaloniaObject
            : XamlNamespace(xamlPlatform) + ".DependencyObject";
}