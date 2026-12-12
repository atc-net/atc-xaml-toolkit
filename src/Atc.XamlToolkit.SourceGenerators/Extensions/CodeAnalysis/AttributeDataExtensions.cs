// ReSharper disable ConvertIfStatementToSwitchStatement
namespace Atc.XamlToolkit.SourceGenerators.Extensions.CodeAnalysis;

internal static class AttributeDataExtensions
{
    /// <summary>
    /// Gets the simple name of the attribute class when it is one of this toolkit's attributes.
    /// Other libraries use the same simple names (e.g. <c>ObservableProperty</c>,
    /// <c>RelayCommand</c>); their attributes return <c>null</c> so they never match.
    /// </summary>
    /// <param name="attributeData">The attribute data.</param>
    /// <returns>The attribute class name, or null for an attribute of another library.</returns>
    public static string? GetToolkitAttributeName(
        this AttributeData attributeData)
        => attributeData.AttributeClass is { } attributeClass &&
           attributeClass.IsToolkitTypeOrUnresolved()
            ? attributeClass.Name
            : null;

    /// <summary>
    /// Adds the namespaces that must be imported to copy the attribute as written:
    /// the namespace of the attribute class and of the types and enums used as arguments.
    /// </summary>
    /// <param name="attributeData">The attribute data.</param>
    /// <param name="namespaces">The set the namespaces are added to.</param>
    public static void AddRequiredNamespacesTo(
        this AttributeData attributeData,
        ISet<string> namespaces)
    {
        if (attributeData.AttributeClass is not { TypeKind: not TypeKind.Error } attributeClass)
        {
            return;
        }

        attributeClass.AddRequiredNamespacesTo(namespaces);

        foreach (var argument in attributeData.ConstructorArguments)
        {
            AddRequiredNamespacesTo(argument, namespaces);
        }

        foreach (var argument in attributeData.NamedArguments)
        {
            AddRequiredNamespacesTo(argument.Value, namespaces);
        }
    }

    private static void AddRequiredNamespacesTo(
        TypedConstant argument,
        ISet<string> namespaces)
    {
        switch (argument.Kind)
        {
            case TypedConstantKind.Array when !argument.IsNull:
                foreach (var element in argument.Values)
                {
                    AddRequiredNamespacesTo(element, namespaces);
                }

                break;
            case TypedConstantKind.Type when argument.Value is ITypeSymbol typeValue:
                typeValue.AddRequiredNamespacesTo(namespaces);
                break;
            case TypedConstantKind.Enum when argument.Type is not null:
                argument.Type.AddRequiredNamespacesTo(namespaces);
                break;
        }
    }

    public static string ExtractClassFirstArgumentType(
        this AttributeData propertyAttribute,
        ref object? defaultValue,
        out bool? isNullableValueType,
        ISet<string> requiredNamespaces)
    {
        isNullableValueType = null;

        var type = "int";

        if (propertyAttribute.AttributeClass is not { TypeArguments.Length: 1 })
        {
            return type;
        }

        var typeSymbol = propertyAttribute.AttributeClass.TypeArguments[0];
        isNullableValueType = typeSymbol.IsNullableValueTypeOrUnknown();
        typeSymbol.AddRequiredNamespacesTo(requiredNamespaces);
        type = typeSymbol.ToGeneratedCodeTypeName();

        if (type == "bool")
        {
            defaultValue = "false";
        }

        return type;
    }
}