// ReSharper disable InconsistentNaming
#pragma warning disable SA1402 // File may only contain a single type
#pragma warning disable S2094 // Classes should not be empty
#pragma warning disable CA1040 // Avoid empty interfaces
namespace Atc.XamlToolkit.WpfSample.SourceGeneratorTesting.ShadowedNames;

/// <summary>
/// Types named like the types generated code uses. A type in the namespace of the code wins
/// over a using directive, so the code generated for the classes in this namespace only builds
/// when it names every type it uses with global:: and its namespace.
/// </summary>
public sealed class Task;

public sealed class CancellationToken;

public interface IRelayCommand;

public interface IRelayCommandAsync;

public sealed class RelayCommand;

public sealed class RelayCommandAsync;

public interface INotifyPropertyChanged;

public sealed class CultureChange;

public interface ICultureChangeListener;

public sealed class EqualityComparer<T>
{
    public T? Value { get; set; }
}

public interface IList<T>
{
    T? Value { get; set; }
}

public sealed class Application;

public sealed class Dispatcher;

public sealed class DependencyProperty;

public sealed class DependencyPropertyKey;

public sealed class DependencyObject;

public sealed class PropertyMetadata;

public sealed class FrameworkPropertyMetadata;

public sealed class RoutedEvent;

public sealed class EventManager;

public sealed class RoutingStrategy;

public sealed class BooleanBoxes;

public sealed class Orientation;

public sealed class FontFamily;

public sealed class FrameworkPropertyMetadataOptions;

/// <summary>
/// Its constants are written with the full name, which starts with Atc: the namespace
/// ShadowedNames.Atc takes that name over in this namespace.
/// </summary>
public enum TurnDirection
{
    Left,
    Right,
}