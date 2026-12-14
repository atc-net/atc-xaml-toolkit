[assembly: ThemeInfo(
    ResourceDictionaryLocation.None,
    ResourceDictionaryLocation.SourceAssembly)]

[assembly: XmlnsPrefix("https://github.com/atc-net/atc-xaml-toolkit/tree/main/schemas/value-converters", "atcToolkitValueConverters")]
[assembly: XmlnsDefinition("https://github.com/atc-net/atc-xaml-toolkit/tree/main/schemas/value-converters", "Atc.XamlToolkit.ValueConverters")]

// One XAML namespace for everything the package offers in XAML: behaviors, WindowCloser and the converters.
[assembly: XmlnsPrefix("https://github.com/atc-net/atc-xaml-toolkit/tree/main/schemas/xaml-toolkit", "atcToolkit")]
[assembly: XmlnsDefinition("https://github.com/atc-net/atc-xaml-toolkit/tree/main/schemas/xaml-toolkit", "Atc.XamlToolkit.Behaviors")]
[assembly: XmlnsDefinition("https://github.com/atc-net/atc-xaml-toolkit/tree/main/schemas/xaml-toolkit", "Atc.XamlToolkit.Mvvm")]
[assembly: XmlnsDefinition("https://github.com/atc-net/atc-xaml-toolkit/tree/main/schemas/xaml-toolkit", "Atc.XamlToolkit.ValueConverters")]