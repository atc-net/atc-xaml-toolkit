namespace Atc.XamlToolkit.SourceGenerators.Generators.Helpers;

/// <summary>
/// The fully qualified metadata names of the toolkit's attributes, as <c>ForAttributeWithMetadataName</c> takes
/// them: a generic attribute ends with its arity (<c>`1</c>). The generators find their classes by these names
/// alone, so an attribute that does not resolve to one of them, or that only has the same simple name, starts
/// no generation.
/// </summary>
internal static class AttributeMetadataNames
{
    public const string ObservableProperty = MvvmNamespace + "ObservablePropertyAttribute";
    public const string RelayCommand = MvvmNamespace + "RelayCommandAttribute";
    public const string NotifyOnCultureChange = MvvmNamespace + "NotifyOnCultureChangeAttribute";
    public const string INotifyPropertyChanged = MvvmNamespace + "INotifyPropertyChangedAttribute";
    public const string ObservableDtoViewModel = MvvmNamespace + "ObservableDtoViewModelAttribute";
    public const string ComputedProperty = MvvmNamespace + "ComputedPropertyAttribute";
    public const string NotifyPropertyChangedFor = MvvmNamespace + "NotifyPropertyChangedForAttribute";
    public const string NotifyCanExecuteChangedFor = MvvmNamespace + "NotifyCanExecuteChangedForAttribute";
    public const string NotifyDataErrorInfo = MvvmNamespace + "NotifyDataErrorInfoAttribute";
    public const string DependencyProperty = ControlsNamespace + "DependencyPropertyAttribute";
    public const string DependencyPropertyOfT = ControlsNamespace + "DependencyPropertyAttribute`1";
    public const string AttachedProperty = ControlsNamespace + "AttachedPropertyAttribute";
    public const string AttachedPropertyOfT = ControlsNamespace + "AttachedPropertyAttribute`1";
    public const string StyledProperty = ControlsNamespace + "StyledPropertyAttribute";
    public const string StyledPropertyOfT = ControlsNamespace + "StyledPropertyAttribute`1";
    public const string DirectProperty = ControlsNamespace + "DirectPropertyAttribute";
    public const string RoutedEvent = ControlsNamespace + "RoutedEventAttribute";
    public const string DefaultStyleKey = ControlsNamespace + "DefaultStyleKeyAttribute";
    public const string TemplatePartField = ControlsNamespace + "TemplatePartFieldAttribute";
    public const string UseDependencyPropertyTemplate = ControlsNamespace + "UseDependencyPropertyTemplateAttribute";
    public const string DependencyPropertyTemplate = ControlsNamespace + "DependencyPropertyTemplateAttribute";

    private const string MvvmNamespace = "Atc.XamlToolkit.Mvvm.";
    private const string ControlsNamespace = "Atc.XamlToolkit.Controls.Attributes.";
    private const string MetadataNamespace = "Atc.XamlToolkit.Metadata.";

    /// <summary>
    /// Gets the attributes that give a class view model code: properties, commands, or culture change.
    /// </summary>
    public static ImmutableArray<string> ViewModel { get; } =
    [
        ObservableProperty,
        RelayCommand,
        NotifyOnCultureChange,
    ];

    /// <summary>
    /// Gets the attribute that gives a class the <c>INotifyPropertyChanged</c> members.
    /// </summary>
    public static ImmutableArray<string> INotifyPropertyChangedClass { get; } =
    [
        INotifyPropertyChanged,
    ];

    /// <summary>
    /// Gets the attributes that give a class framework-element code. A generic attribute is an attribute of its own here,
    /// and so is <c>AttachedProperty&lt;T&gt;</c>, which derives from <c>DependencyProperty&lt;T&gt;</c> on WPF and WinUI:
    /// a class is found by the attribute class itself, not by one it derives from. <c>[RelayCommand]</c> gives a
    /// control, window, behavior or helper its commands; on a view model it leaves the class to
    /// <see cref="ViewModelGenerator"/>.
    /// </summary>
    public static ImmutableArray<string> FrameworkElement { get; } =
    [
        DependencyProperty,
        DependencyPropertyOfT,
        AttachedProperty,
        AttachedPropertyOfT,
        StyledProperty,
        StyledPropertyOfT,
        DirectProperty,
        RoutedEvent,
        DefaultStyleKey,
        TemplatePartField,
        UseDependencyPropertyTemplate,
        RelayCommand,
    ];

    /// <summary>
    /// Gets the attribute that makes a class a view model of a DTO.
    /// </summary>
    public static ImmutableArray<string> ObservableDtoViewModelClass { get; } =
    [
        ObservableDtoViewModel,
    ];

    /// <summary>
    /// Gets the attributes of the view model generator that need a partial class: those of a class, and those of
    /// its members.
    /// </summary>
    public static ImmutableArray<string> ViewModelNeedingPartial { get; } =
    [
        ObservableProperty,
        ComputedProperty,
        RelayCommand,
        NotifyPropertyChangedFor,
        NotifyCanExecuteChangedFor,
        NotifyDataErrorInfo,
        NotifyOnCultureChange,
        INotifyPropertyChanged,
        ObservableDtoViewModel,
    ];

    /// <summary>
    /// Gets the framework-element attributes, which need a partial class: those of <see cref="FrameworkElement"/> but
    /// <c>[RelayCommand]</c>, which on its own marks a view model.
    /// </summary>
    public static ImmutableArray<string> FrameworkElementNeedingPartial { get; } =
    [
        DependencyProperty,
        DependencyPropertyOfT,
        AttachedProperty,
        AttachedPropertyOfT,
        StyledProperty,
        StyledPropertyOfT,
        DirectProperty,
        RoutedEvent,
        DefaultStyleKey,
        TemplatePartField,
        UseDependencyPropertyTemplate,
    ];

    /// <summary>
    /// Gets the attributes of a field that becomes a dependency, styled, direct or attached property, or a routed event.
    /// </summary>
    public static ImmutableArray<string> FrameworkElementField { get; } =
    [
        DependencyProperty,
        AttachedProperty,
        StyledProperty,
        DirectProperty,
        RoutedEvent,
    ];

    /// <summary>
    /// Gets the attributes that declare a dependency, styled, direct or attached property, on a field or on the class.
    /// </summary>
    public static ImmutableArray<string> FrameworkElementProperty { get; } =
    [
        DependencyProperty,
        DependencyPropertyOfT,
        AttachedProperty,
        AttachedPropertyOfT,
        StyledProperty,
        StyledPropertyOfT,
        DirectProperty,
    ];

    /// <summary>
    /// Gets the attributes of <c>Atc.XamlToolkit.Metadata</c> that are read from a property.
    /// </summary>
    public static ImmutableArray<string> Metadata { get; } =
    [
        MetadataNamespace + "PropertyBrowsableAttribute",
        MetadataNamespace + "PropertyDisplayAttribute",
        MetadataNamespace + "PropertyEditorHintAttribute",
        MetadataNamespace + "PropertyRangeAttribute",
    ];

    /// <summary>
    /// Gets one attribute as a list, for a pipeline of that attribute alone.
    /// </summary>
    /// <param name="attributeMetadataName">The fully qualified metadata name of the attribute.</param>
    /// <returns>The list.</returns>
    public static ImmutableArray<string> Only(string attributeMetadataName)
        => [attributeMetadataName];

    /// <summary>
    /// Tells whether an attribute class has one of the fully qualified metadata names.
    /// </summary>
    /// <param name="attributeClass">The attribute class.</param>
    /// <param name="attributeMetadataNames">The fully qualified metadata names.</param>
    /// <returns><c>true</c> when it has one of them.</returns>
    public static bool IsOneOf(
        INamedTypeSymbol attributeClass,
        ImmutableArray<string> attributeMetadataNames)
    {
        foreach (var attributeMetadataName in attributeMetadataNames)
        {
            if (Is(attributeClass, attributeMetadataName))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Tells whether an attribute class has the fully qualified metadata name, for a generic attribute the name of
    /// its definition. The name is compared part by part, not built: a generator asks this for every attribute it
    /// meets, on every edit.
    /// </summary>
    /// <param name="attributeClass">The attribute class.</param>
    /// <param name="attributeMetadataName">The fully qualified metadata name.</param>
    /// <returns><c>true</c> when it has the name; never for a class nested in a type.</returns>
    public static bool Is(
        INamedTypeSymbol attributeClass,
        string attributeMetadataName)
    {
        var definition = attributeClass.OriginalDefinition;
        if (definition.ContainingType is not null)
        {
            return false;
        }

        var end = attributeMetadataName.Length;
        if (!EndsWithPart(attributeMetadataName, ref end, definition.MetadataName))
        {
            return false;
        }

        for (var containingNamespace = definition.ContainingNamespace;
             containingNamespace is { IsGlobalNamespace: false };
             containingNamespace = containingNamespace.ContainingNamespace)
        {
            if (end == 0 ||
                attributeMetadataName[end - 1] != '.')
            {
                return false;
            }

            end--;

            if (!EndsWithPart(attributeMetadataName, ref end, containingNamespace.Name))
            {
                return false;
            }
        }

        return end == 0;
    }

    /// <summary>
    /// Whether the name, up to end, ends with the part; if so, end moves to where the part starts.
    /// </summary>
    private static bool EndsWithPart(
        string name,
        ref int end,
        string part)
    {
        if (end < part.Length ||
            string.CompareOrdinal(name, end - part.Length, part, 0, part.Length) != 0)
        {
            return false;
        }

        end -= part.Length;
        return true;
    }
}