// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.Avalonia.Tests.ValueConverters;

public sealed class XamlSchemaTests
{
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
            .GetCustomAttributes(typeof(global::Avalonia.Metadata.XmlnsDefinitionAttribute), inherit: false)
            .Cast<global::Avalonia.Metadata.XmlnsDefinitionAttribute>()
            .ToList();

        // Assert
        Assert.NotEmpty(definitions);
        Assert.All(definitions, x => Assert.Contains(x.ClrNamespace, namespaces));
    }
}