namespace Atc.XamlToolkit.SourceGenerators.CodeFixers.Refactorings;

/// <summary>
/// The conversion of a <c>[DependencyProperty]</c> or <c>[StyledProperty]</c> field into a partial property, written
/// from what the generator makes of the field, so the generated code stays the same: <c>[DependencyProperty(IsReadOnly
/// = true)] private double percentage;</c> becomes <c>[DependencyProperty(IsReadOnly = true)] public partial double
/// Percentage { get; private set; }</c>.
/// </summary>
/// <remarks>
/// The field is a marker: the property system keeps the value, and the generated code never reads the field. It is not
/// offered where it cannot compile or would change what the code does:
/// <list type="bullet">
/// <item>an initializer, which the generator ignores and a partial property cannot have;</item>
/// <item>another attribute, which the field form never gave the property and which would start to act on it;</item>
/// <item>a use of the field in code, which reads the default, not the property;</item>
/// <item><c>IsReadOnly</c> with a setter as accessible as the property, which a partial property cannot declare;</item>
/// <item><c>GenerateClrAccessors = false</c>, a modifier besides <c>private</c> and <c>readonly</c>, a declaration of
/// two fields, an attribute with a target, a field named in the text of a toolkit attribute, a file before C# 13.</item>
/// </list>
/// A reference in a <c>cref</c> is renamed.
/// </remarks>
internal sealed class DependencyPropertyConversion : IFieldConversion
{
    private readonly DependencyPropertyShape shape;

    private DependencyPropertyConversion(
        DocumentId declarationDocumentId,
        TextSpan declarationSpan,
        DependencyPropertyShape shape,
        IReadOnlyList<FieldReferenceReplacement> replacements)
    {
        DeclarationDocumentId = declarationDocumentId;
        DeclarationSpan = declarationSpan;
        this.shape = shape;
        Replacements = replacements;
    }

    /// <inheritdoc />
    public string PropertyName => shape.PropertyName;

    /// <inheritdoc />
    public DocumentId DeclarationDocumentId { get; }

    /// <inheritdoc />
    public TextSpan DeclarationSpan { get; }

    /// <inheritdoc />
    public IReadOnlyList<FieldReferenceReplacement> Replacements { get; }

    /// <summary>
    /// Whether the field carries the toolkit's <c>[DependencyProperty]</c> or <c>[StyledProperty]</c>.
    /// </summary>
    /// <param name="field">The field.</param>
    /// <returns>The attribute; <c>null</c> for another field.</returns>
    public static AttributeData? GetPropertyAttribute(IFieldSymbol field)
    {
        foreach (var attribute in field.GetAttributes())
        {
            if (attribute.AttributeClass is { } attributeClass &&
                (AttributeMetadataNames.Is(attributeClass, AttributeMetadataNames.DependencyProperty) ||
                 AttributeMetadataNames.Is(attributeClass, AttributeMetadataNames.StyledProperty)))
            {
                return attribute;
            }
        }

        return null;
    }

    /// <summary>
    /// Works out the conversion of the field the declaration declares.
    /// </summary>
    /// <param name="document">The document of the declaration.</param>
    /// <param name="semanticModel">The semantic model of the document.</param>
    /// <param name="fieldDeclaration">The field declaration.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The conversion; <c>null</c> when the field cannot become a partial property.</returns>
    public static async Task<DependencyPropertyConversion?> CreateAsync(
        Document document,
        SemanticModel semanticModel,
        FieldDeclarationSyntax fieldDeclaration,
        CancellationToken cancellationToken)
    {
        if (fieldDeclaration.SyntaxTree.Options is not CSharpParseOptions { LanguageVersion: >= LanguageVersion.CSharp13 } ||
            !HasPrivateModifiersOnly(fieldDeclaration) ||
            fieldDeclaration.Declaration.Variables.Count != 1 ||
            fieldDeclaration.Declaration.Variables[0].Initializer is not null ||
            fieldDeclaration.AttributeLists.Count != 1 ||
            fieldDeclaration.AttributeLists[0] is not { Target: null, Attributes.Count: 1 } attributeList ||
            semanticModel.GetDeclaredSymbol(fieldDeclaration.Declaration.Variables[0], cancellationToken) is not IFieldSymbol field ||
            GetPropertyAttribute(field) is not { } attribute ||
            attribute.ApplicationSyntaxReference?.Span != attributeList.Attributes[0].Span)
        {
            return null;
        }

        // With GenerateClrAccessors = false the generator makes no property: the class writes its own accessors. A field
        // that shares the name with another member is left out by the generator, or would win the clash as a property.
        var propertyName = FrameworkElementInspectorHelper.GetPropertyNameOfField(field, attribute);
        if (!ToolkitGeneratedCode.HasGeneratedInstanceProperty(field, propertyName) ||
            CopiedTextNames.NameTheField(field, cancellationToken))
        {
            return null;
        }

        var compilation = semanticModel.Compilation;
        var model = FrameworkElementInspectorHelper.InspectPropertyAttribute<DependencyPropertyToGenerate>(
            compilation,
            compilation.GetXamlPlatform(),
            field.ContainingType,
            field,
            attribute);

        // A partial property cannot open the key's setter to every caller (AtcXamlToolkit0013).
        if (model.UsesPropertyKey && !model.IsReadOnly && model.SetterKeyword == "set")
        {
            return null;
        }

        var replacements = await GetReplacementsAsync(document.Project, field, model.Name, cancellationToken).ConfigureAwait(false);
        if (replacements is null)
        {
            return null;
        }

        var arguments = attributeList.Attributes[0].ArgumentList?.Arguments ?? default;
        var argumentIndexesToRemove = Enumerable
            .Range(0, arguments.Count)
            .Where(x => arguments[x].NameEquals is null ||
                        arguments[x].NameEquals!.Name.Identifier.ValueText is NameConstants.PropertyName or NameConstants.AccessModifier or NameConstants.SetterAccessModifier)
            .ToList();

        var propertyShape = new DependencyPropertyShape(
            model.Name,
            model.MemberAccessModifier,
            model.UseNewKeyword,
            model.IsReadOnly ? null : model.SetterKeyword,
            argumentIndexesToRemove);

        return new DependencyPropertyConversion(document.Id, fieldDeclaration.Span, propertyShape, replacements);
    }

    /// <inheritdoc />
    public PropertyDeclarationSyntax CreateDeclaration(
        FieldDeclarationSyntax field)
        => PartialPropertyDeclarations.Create(field, shape);

    private static bool HasPrivateModifiersOnly(
        FieldDeclarationSyntax fieldDeclaration)
        => fieldDeclaration.Modifiers.Any(x => x.IsKind(SyntaxKind.PrivateKeyword)) &&
           fieldDeclaration.Modifiers.All(x => x.IsKind(SyntaxKind.PrivateKeyword) || x.IsKind(SyntaxKind.ReadOnlyKeyword));

    /// <summary>
    /// The renames of the field's references in <c>cref</c>s; <c>null</c> when code uses the field, which reads the
    /// default the field was never given, not the property.
    /// </summary>
    private static async Task<IReadOnlyList<FieldReferenceReplacement>?> GetReplacementsAsync(
        Project project,
        IFieldSymbol field,
        string propertyName,
        CancellationToken cancellationToken)
    {
        var references = await SymbolFinder.FindReferencesAsync(field, project.Solution, cancellationToken).ConfigureAwait(false);
        var replacements = new List<FieldReferenceReplacement>();

        // A reference of a field of a project with two target frameworks is found for the field of each.
        foreach (var location in references.SelectMany(x => x.Locations).Distinct())
        {
            // The generated setter writes the field; the generator writes the implementation of the property instead.
            // A file of a project with two target frameworks is a document of each: the copy in the other project is the
            // same reference, which that project's conversion of the field converts.
            if (location.Document is SourceGeneratedDocument || location.Document.Project.Id != project.Id)
            {
                continue;
            }

            var root = await location.Document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
            if (root?.FindNode(location.Location.SourceSpan, findInsideTrivia: true, getInnermostNodeForTie: true) is not IdentifierNameSyntax name ||
                name.FirstAncestorOrSelf<CrefSyntax>() is null)
            {
                return null;
            }

            replacements.Add(new FieldReferenceReplacement(location.Document.Id, name.Span, PropertyReferences.Rename(name, propertyName)));
        }

        return replacements;
    }
}