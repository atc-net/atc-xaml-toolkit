namespace Atc.XamlToolkit.SourceGenerators.Analyzers;

/// <summary>
/// Tells the files the toolkit's generators made from the project's own, for an analyzer, which runs on the compilation
/// with the generated files in it but has no workspace to ask.
/// </summary>
/// <remarks>
/// The compiler and the workspace put a generated file at <c>{assembly}/{generator type}/{hint name}</c>, under the
/// project's folder for generated files or none, and the toolkit's hint names end with <c>.g.cs</c>: a file is the
/// toolkit's when it ends so and its folder is named for one of the three generators.
/// </remarks>
internal static class ToolkitGeneratedCode
{
    private static readonly string[] GeneratorTypeNames =
    [
        typeof(Generators.ViewModelGenerator).FullName!,
        typeof(Generators.FrameworkElementGenerator).FullName!,
        typeof(Generators.ObservableDtoViewModelGenerator).FullName!,
    ];

    private static readonly ImmutableArray<string> InstancePropertyAttributeNames =
    [
        AttributeMetadataNames.DependencyProperty,
        AttributeMetadataNames.DependencyPropertyOfT,
        AttributeMetadataNames.StyledProperty,
        AttributeMetadataNames.StyledPropertyOfT,
        AttributeMetadataNames.DirectProperty,
    ];

    /// <summary>
    /// Whether one of the toolkit's generators made the file.
    /// </summary>
    /// <param name="tree">The syntax tree of the file.</param>
    /// <returns><c>true</c> for a file the toolkit's generators made.</returns>
    public static bool IsMadeByTheGenerators(SyntaxTree tree)
    {
        var path = tree.FilePath;
        if (!path.EndsWith(".g.cs", StringComparison.Ordinal))
        {
            return false;
        }

        var folder = Path.GetFileName(Path.GetDirectoryName(path));
        return Array.IndexOf(GeneratorTypeNames, folder) >= 0;
    }

    /// <summary>
    /// Whether the generators made the field's instance property of the name: one whose every declaration is in a file
    /// they made, and which no other member of the class gives. A property the class declares itself, which the
    /// generators leave the field out for, is not. Of two members that give one name the generator makes one and leaves
    /// the other out (<c>AtcXamlToolkit0019</c>), so the property is not the field's for sure.
    /// </summary>
    /// <param name="field">The field with the property attribute.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <returns><c>true</c> when the generators made the property from the field.</returns>
    public static bool HasGeneratedInstanceProperty(
        IFieldSymbol field,
        string propertyName)
        => HasGeneratedInstanceProperty(field.ContainingType, propertyName) &&
           !IsGivenByAnotherMember(field, propertyName);

    private static bool HasGeneratedInstanceProperty(
        INamedTypeSymbol type,
        string propertyName)
    {
        foreach (var member in type.GetMembers(propertyName))
        {
            if (member is IPropertySymbol { IsStatic: false, DeclaringSyntaxReferences.Length: > 0 } property &&
                property.DeclaringSyntaxReferences.All(x => IsMadeByTheGenerators(x.SyntaxTree)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsGivenByAnotherMember(
        IFieldSymbol field,
        string propertyName)
    {
        var type = field.ContainingType;

        foreach (var attribute in type.GetAttributes())
        {
            if (attribute.AttributeClass is { } attributeClass &&
                AttributeMetadataNames.IsOneOf(attributeClass, InstancePropertyAttributeNames) &&
                FrameworkElementPropertyOptions.Read(attribute).Name is { } name &&
                string.Equals(name.RemovePrefixFromField().EnsureFirstCharacterToUpper(), propertyName, StringComparison.Ordinal))
            {
                return true;
            }
        }

        foreach (var member in type.GetMembers())
        {
            if (member is IFieldSymbol other &&
                !SymbolEqualityComparer.Default.Equals(other, field) &&
                string.Equals(GetGeneratedPropertyName(other), propertyName, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The name of the instance property a field's attribute gives; <c>null</c> for a field without one.
    /// </summary>
    /// <param name="field">The field.</param>
    /// <returns>The name, or <c>null</c>.</returns>
    private static string? GetGeneratedPropertyName(IFieldSymbol field)
    {
        string? observablePropertyName = null;

        foreach (var attribute in field.GetAttributes())
        {
            if (attribute.AttributeClass is not { } attributeClass)
            {
                continue;
            }

            // Beside a framework-element attribute, the generators leave [ObservableProperty] out.
            if (AttributeMetadataNames.IsOneOf(attributeClass, InstancePropertyAttributeNames))
            {
                return FrameworkElementInspectorHelper.GetPropertyNameOfField(field, attribute);
            }

            if (AttributeMetadataNames.Is(attributeClass, AttributeMetadataNames.ObservableProperty))
            {
                observablePropertyName = ViewModelGeneratorHelper.GetGeneratedPropertyName(field);
            }
        }

        return observablePropertyName;
    }
}