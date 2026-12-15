namespace Atc.XamlToolkit.SourceGenerators.Generators.Helpers;

/// <summary>
/// The declaration a pipeline that only reports looks at, for the node an attribute is on
/// (the target node of <c>ForAttributeWithMetadataName</c>); <c>null</c> when the pipeline does
/// not look at the node.
/// </summary>
internal static class DeclarationOf
{
    /// <summary>
    /// Gets the field declaration of a variable: an attribute on a field is on each of its variables.
    /// </summary>
    /// <param name="targetNode">The node the attribute is on.</param>
    /// <returns>The field declaration, or <c>null</c>.</returns>
    public static SyntaxNode? Field(SyntaxNode targetNode)
        => targetNode is VariableDeclaratorSyntax { Parent.Parent: FieldDeclarationSyntax fieldDeclaration }
            ? fieldDeclaration
            : null;

    /// <summary>
    /// Gets the property declaration, or the indexer declaration: an attribute that may go on a property may go on an
    /// indexer too.
    /// </summary>
    /// <param name="targetNode">The node the attribute is on.</param>
    /// <returns>The property or indexer declaration, or <c>null</c>.</returns>
    public static SyntaxNode? Property(SyntaxNode targetNode)
        => targetNode is PropertyDeclarationSyntax or IndexerDeclarationSyntax
            ? targetNode
            : null;

    /// <summary>
    /// Gets the field declaration of a variable, as <see cref="Field"/> does, or the property or indexer declaration,
    /// as <see cref="Property"/> does.
    /// </summary>
    /// <param name="targetNode">The node the attribute is on.</param>
    /// <returns>The field, property or indexer declaration, or <c>null</c>.</returns>
    public static SyntaxNode? FieldOrProperty(SyntaxNode targetNode)
        => Field(targetNode) ?? Property(targetNode);

    /// <summary>
    /// Gets the method declaration.
    /// </summary>
    /// <param name="targetNode">The node the attribute is on.</param>
    /// <returns>The method declaration, or <c>null</c>.</returns>
    public static SyntaxNode? Method(SyntaxNode targetNode)
        => targetNode as MethodDeclarationSyntax;

    /// <summary>
    /// Gets the class declaration of an attribute on a class or on a member of it. A member of a
    /// nested type belongs to the nested type.
    /// </summary>
    /// <param name="targetNode">The node the attribute is on.</param>
    /// <returns>The class declaration, or <c>null</c> for a member of a struct, a record or an interface.</returns>
    public static SyntaxNode? Class(SyntaxNode targetNode)
        => targetNode.FirstAncestorOrSelf<TypeDeclarationSyntax>() as ClassDeclarationSyntax;

    /// <summary>
    /// Gets the class declaration, as <see cref="Class"/> does, when it is not partial.
    /// </summary>
    /// <param name="targetNode">The node the attribute is on.</param>
    /// <returns>The class declaration, or <c>null</c>.</returns>
    public static SyntaxNode? ClassNotPartial(SyntaxNode targetNode)
        => Class(targetNode) is ClassDeclarationSyntax classDeclaration &&
           !classDeclaration.Modifiers.Any(SyntaxKind.PartialKeyword)
            ? classDeclaration
            : null;

    /// <summary>
    /// Gets the class declaration, as <see cref="Class"/> does, when it is partial.
    /// </summary>
    /// <param name="targetNode">The node the attribute is on.</param>
    /// <returns>The class declaration, or <c>null</c>.</returns>
    public static SyntaxNode? ClassPartial(SyntaxNode targetNode)
        => Class(targetNode) is ClassDeclarationSyntax classDeclaration &&
           classDeclaration.Modifiers.Any(SyntaxKind.PartialKeyword)
            ? classDeclaration
            : null;
}