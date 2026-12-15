namespace Atc.XamlToolkit.SourceGenerators.Generators.Helpers;

/// <summary>
/// A declaration a pipeline that only reports looks at: one that carries one of the pipeline's attributes, on itself
/// or on a member, and the semantic model of its file.
/// </summary>
/// <param name="Node">The declaration.</param>
/// <param name="SemanticModel">The semantic model of the declaration's file.</param>
/// <param name="AttributeMetadataNames">The fully qualified metadata names of the pipeline's attributes.</param>
internal readonly record struct DeclarationContext(
    SyntaxNode Node,
    SemanticModel SemanticModel,
    ImmutableArray<string> AttributeMetadataNames)
{
    /// <summary>
    /// Tells whether the declaration is the first of the type's declarations that carries one of the pipeline's
    /// attributes, on itself or on a member, so that a class declared in parts is reported once.
    /// </summary>
    /// <param name="typeSymbol">The type the declaration declares.</param>
    /// <returns><c>true</c> when no earlier declaration of the type carries one.</returns>
    public bool IsFirstFoundDeclarationOf(INamedTypeSymbol typeSymbol)
    {
        var declarations = typeSymbol.DeclaringSyntaxReferences;
        if (declarations.Length == 1)
        {
            return true;
        }

        var attributeMetadataNames = AttributeMetadataNames;
        var applications = GeneratorPipelineHelper
            .GetClassAndMembers(typeSymbol)
            .SelectMany(static symbol => symbol.GetAttributes())
            .Where(attribute => GeneratorPipelineHelper.IsOneOf(attribute, attributeMetadataNames))
            .Select(static attribute => attribute.ApplicationSyntaxReference)
            .OfType<SyntaxReference>()
            .ToList();

        foreach (var declaration in declarations)
        {
            if (declaration.SyntaxTree == Node.SyntaxTree &&
                declaration.Span == Node.Span)
            {
                return true;
            }

            if (applications.Exists(application =>
                    application.SyntaxTree == declaration.SyntaxTree &&
                    declaration.Span.Contains(application.Span)))
            {
                return false;
            }
        }

        return true;
    }
}