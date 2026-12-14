namespace Atc.XamlToolkit.Helpers;

public static class DesignModeHelper
{
    /// <summary>
    /// Gets a value indicating whether the code runs in a XAML designer.
    /// </summary>
    /// <remarks>
    /// Reads the default value of <see cref="DesignerProperties.IsInDesignModeProperty"/>, which a designer sets
    /// to true, from the metadata: the value a new <see cref="DependencyObject"/> has, without creating one.
    /// </remarks>
    public static bool IsInDesignMode
        => (bool)DesignerProperties.IsInDesignModeProperty
            .GetMetadata(typeof(DependencyObject))
            .DefaultValue;
}