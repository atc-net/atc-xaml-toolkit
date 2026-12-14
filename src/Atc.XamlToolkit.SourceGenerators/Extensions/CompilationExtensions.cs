// ReSharper disable ConvertIfStatementToReturnStatement
namespace Atc.XamlToolkit.SourceGenerators.Extensions;

internal static class CompilationExtensions
{
    private static readonly ConditionalWeakTable<Compilation, StrongBox<XamlPlatform>> PlatformCache = new();

    /// <summary>
    /// Tells whether <c>[RelayCommand]</c> resolves but no command type the generated code can use exists:
    /// neither the <c>RelayCommand</c> types of a platform package nor the portable ones of the core package, as
    /// with a core package older than the generator. No command is generated then, and
    /// <c>AtcXamlToolkit0026</c> says why.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <returns>True when commands cannot be generated.</returns>
    public static bool LacksRelayCommandTypes(this Compilation compilation)
        => compilation.GetTypeByMetadataName("Atc.XamlToolkit.Mvvm.RelayCommandAttribute") is not null &&
           compilation.GetTypeByMetadataName("Atc.XamlToolkit.Command.RelayCommand") is null &&
           compilation.GetTypeByMetadataName("Atc.XamlToolkit.Command.PortableRelayCommand") is null;

    /// <summary>
    /// Tells whether the compilation references the core package but no platform package, such as a view-model
    /// library shared by a WPF and an Avalonia application: then the generated commands are the portable ones
    /// (<c>PortableRelayCommand</c> and the others) of the core package, and the generated code uses no platform type.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <returns>True when commands are generated with the portable types.</returns>
    public static bool UsesPortableRelayCommands(this Compilation compilation)
        => compilation.GetTypeByMetadataName("Atc.XamlToolkit.Command.RelayCommand") is null &&
           compilation.GetTypeByMetadataName("Atc.XamlToolkit.Command.PortableRelayCommand") is not null;

    /// <summary>
    /// Determines the XAML platform based on the compilation references.
    /// The result is cached per Compilation instance to avoid repeated lookups.
    /// </summary>
    /// <param name="compilation">The compilation to analyze.</param>
    /// <returns>The detected XAML platform.</returns>
    public static XamlPlatform GetXamlPlatform(this Compilation compilation)
        => PlatformCache.GetValue(compilation, static c => new StrongBox<XamlPlatform>(DetectXamlPlatform(c))).Value;

    private static XamlPlatform DetectXamlPlatform(Compilation compilation)
    {
        // Check for WinUI
        var hasWinUI = compilation.GetTypeByMetadataName("Microsoft.UI.Xaml.DependencyProperty") is not null ||
                       compilation.GetTypeByMetadataName("Microsoft.UI.Xaml.DependencyObject") is not null;

        if (hasWinUI)
        {
            return XamlPlatform.WinUI;
        }

        // Check for WPF
        var hasWpf = compilation.GetTypeByMetadataName("System.Windows.DependencyProperty") is not null ||
                     compilation.GetTypeByMetadataName("System.Windows.DependencyObject") is not null;

        if (hasWpf)
        {
            return XamlPlatform.Wpf;
        }

        // Check for Avalonia
        var hasAvalonia = compilation.GetTypeByMetadataName("Avalonia.AvaloniaProperty") is not null ||
                          compilation.GetTypeByMetadataName("Avalonia.AvaloniaObject") is not null;

        if (hasAvalonia)
        {
            return XamlPlatform.Avalonia;
        }

        // Default to WPF if no platform is detected
        return XamlPlatform.Wpf;
    }
}