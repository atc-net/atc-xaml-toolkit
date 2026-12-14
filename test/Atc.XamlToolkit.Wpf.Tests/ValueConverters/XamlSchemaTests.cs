// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.Wpf.Tests.ValueConverters;

public sealed class XamlSchemaTests
{
    private const string ValueConvertersSchema = "https://github.com/atc-net/atc-xaml-toolkit/tree/main/schemas/value-converters";
    private const string ToolkitSchema = "https://github.com/atc-net/atc-xaml-toolkit/tree/main/schemas/xaml-toolkit";

    [Fact]
    public void EveryXmlnsDefinition_NamesANamespaceWithPublicTypes()
    {
        // Arrange
        var assembly = typeof(BoolToInverseBoolValueConverter).Assembly;
        var namespaces = assembly
            .GetExportedTypes()
            .Select(x => x.Namespace)
            .ToHashSet(StringComparer.Ordinal);

        // Act
        var definitions = assembly
            .GetCustomAttributes(typeof(System.Windows.Markup.XmlnsDefinitionAttribute), inherit: false)
            .Cast<System.Windows.Markup.XmlnsDefinitionAttribute>()
            .ToList();

        // Assert
        Assert.NotEmpty(definitions);
        Assert.All(definitions, x => Assert.Contains(x.ClrNamespace, namespaces));
    }

    [Fact]
    public void ValueConvertersSchema_ResolvesAConverterInXaml()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            const string xaml =
                $"""
                 <ResourceDictionary
                     xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                     xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                     xmlns:atcToolkitValueConverters="{ValueConvertersSchema}">
                     <atcToolkitValueConverters:BoolToInverseBoolValueConverter x:Key="Converter" />
                 </ResourceDictionary>
                 """;

            // Act
            var resources = (ResourceDictionary)System.Windows.Markup.XamlReader.Parse(xaml);

            // Assert
            Assert.IsType<BoolToInverseBoolValueConverter>(resources["Converter"]);
        });
    [Fact]
    public void ToolkitSchema_ResolvesABehaviorWindowCloserAndAConverterInXaml()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            const string xaml =
                $"""
                 <ResourceDictionary
                     xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                     xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                     xmlns:atcToolkit="{ToolkitSchema}">
                     <atcToolkit:EventToCommandBehavior x:Key="Behavior" EventName="Click" />
                     <x:Static x:Key="CloserProperty" Member="atcToolkit:WindowCloser.SourceProperty" />
                     <atcToolkit:BoolToInverseBoolValueConverter x:Key="Converter" />
                 </ResourceDictionary>
                 """;

            // Act
            var resources = (ResourceDictionary)System.Windows.Markup.XamlReader.Parse(xaml);

            // Assert
            Assert.IsType<Atc.XamlToolkit.Behaviors.EventToCommandBehavior>(resources["Behavior"]);
            Assert.Same(Atc.XamlToolkit.Mvvm.WindowCloser.SourceProperty, resources["CloserProperty"]);
            Assert.IsType<BoolToInverseBoolValueConverter>(resources["Converter"]);
        });
}