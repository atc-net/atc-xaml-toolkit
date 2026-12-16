namespace Atc.XamlToolkit.SourceGenerators.CodeFixers.Refactorings;

/// <summary>
/// The conversion of an <c>[ObservableProperty]</c> field into a partial property: the declaration that takes the
/// field's place, and the property references that take the place of the field's references, in every file of the
/// class.
/// </summary>
/// <remarks>
/// A partial property has no field that code can write: its value is in the backing field of the property, which only
/// its accessors reach. So every write of the field becomes a set of the property, which runs the setter, and the
/// conversion is not offered where that cannot compile or changes what the code does:
/// <list type="bullet">
/// <item>a <c>ref</c>, <c>out</c> or <c>in</c> argument, a <c>ref</c> or the address of the field, a member of a struct
/// field set or a method that is not <c>readonly</c> called on one (a property gives a copy);</item>
/// <item>a write in the property's partial hooks or a method its callbacks name, which run in the setter;</item>
/// <item>a write in a constructor or an object initializer when the setter does more than notify (<c>UseIsDirty</c>,
/// <c>BroadcastOnChange</c>, validation, hooks, callbacks, commands to refresh): it would run on an object under
/// construction, where the field was written without it;</item>
/// <item>a field a toolkit attribute of the class names in a string, such as a callback or a <c>CanExecute</c>: its
/// text is copied into the generated code, where there is no field (a <c>nameof</c> is a reference, and is updated).
/// </item>
/// </list>
/// The field's initializer becomes the property's, which sets the backing field without the setter.
/// </remarks>
internal sealed class PartialPropertyConversion
{
    private readonly DocumentId declarationDocumentId;
    private readonly TextSpan declarationSpan;
    private readonly PartialPropertyShape shape;
    private readonly IReadOnlyList<FieldReferenceReplacement> replacements;

    private PartialPropertyConversion(
        DocumentId declarationDocumentId,
        TextSpan declarationSpan,
        PartialPropertyShape shape,
        IReadOnlyList<FieldReferenceReplacement> replacements)
    {
        this.declarationDocumentId = declarationDocumentId;
        this.declarationSpan = declarationSpan;
        this.shape = shape;
        this.replacements = replacements;
    }

    /// <summary>
    /// Gets the name of the property.
    /// </summary>
    public string PropertyName => shape.PropertyName;

    /// <summary>
    /// Works out the conversion of the field the declaration declares.
    /// </summary>
    /// <param name="document">The document of the declaration.</param>
    /// <param name="semanticModel">The semantic model of the document.</param>
    /// <param name="fieldDeclaration">The declaration of one private field.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The conversion; <c>null</c> when the field cannot become a partial property.</returns>
    public static async Task<PartialPropertyConversion?> CreateAsync(
        Document document,
        SemanticModel semanticModel,
        FieldDeclarationSyntax fieldDeclaration,
        CancellationToken cancellationToken)
    {
        if (!fieldDeclaration.Modifiers.All(x => x.IsKind(SyntaxKind.PrivateKeyword)) ||
            fieldDeclaration.Declaration.Variables.Count != 1 ||
            semanticModel.GetDeclaredSymbol(fieldDeclaration.Declaration.Variables[0], cancellationToken) is not IFieldSymbol field ||
            GetObservablePropertyAttribute(field, semanticModel.Compilation) is not { } attribute)
        {
            return null;
        }

        var options = ObservablePropertyOptions.Read(attribute);
        var propertyName = ViewModelGeneratorHelper.GetGeneratedPropertyName(field);
        if (!IsGeneratedFor(field, propertyName, document.Project.Solution) ||
            IsNamedInCopiedText(field, cancellationToken) ||
            GetShape(semanticModel, fieldDeclaration, field, attribute, options, propertyName, cancellationToken) is not { } shape)
        {
            return null;
        }

        var fieldReplacements = await GetReplacementsAsync(
                document.Project.Solution,
                field,
                attribute,
                propertyName,
                DoesMoreThanNotify(field, options),
                cancellationToken)
            .ConfigureAwait(false);

        return fieldReplacements is null
            ? null
            : new PartialPropertyConversion(document.Id, fieldDeclaration.Span, shape, fieldReplacements);
    }

    /// <summary>
    /// Puts the partial property in place of the field, and the property references in place of the field's.
    /// </summary>
    /// <param name="solution">The solution the conversion was worked out in.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The solution with the field converted.</returns>
    public async Task<Solution> ApplyAsync(
        Solution solution,
        CancellationToken cancellationToken)
    {
        var documentIds = replacements
            .Select(x => x.DocumentId)
            .Append(declarationDocumentId)
            .Distinct();

        foreach (var documentId in documentIds)
        {
            var root = await solution.GetDocument(documentId)!.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
            var nodes = replacements
                .Where(x => x.DocumentId == documentId)
                .ToDictionary(x => root!.FindNode(x.Span, findInsideTrivia: true, getInnermostNodeForTie: true), x => x.Replacement);

            if (documentId == declarationDocumentId &&
                root!.FindNode(declarationSpan).FirstAncestorOrSelf<FieldDeclarationSyntax>() is { } fieldDeclaration)
            {
                nodes.Add(fieldDeclaration, fieldDeclaration);
            }

            var newRoot = root!.ReplaceNodes(
                nodes.Keys,
                (original, rewritten) => rewritten is FieldDeclarationSyntax field && original == nodes[original]
                    ? PartialPropertyDeclarations.Create(field, shape)
                    : nodes[original]);

            solution = solution.WithDocumentSyntaxRoot(documentId, newRoot);
        }

        return solution;
    }

    private static AttributeData? GetObservablePropertyAttribute(
        IFieldSymbol field,
        Compilation compilation)
    {
        var attributeType = compilation.GetTypeByMetadataName(AttributeMetadataNames.ObservableProperty);
        return attributeType is null
            ? null
            : field.GetAttributes().FirstOrDefault(x => SymbolEqualityComparer.Default.Equals(x.AttributeClass, attributeType));
    }

    /// <summary>
    /// The generator made the property: it is in a generated file, not one of the project's. It does not when it
    /// leaves the field out, for a name clash, a framework-element attribute beside it or a class it does not handle.
    /// </summary>
    private static bool IsGeneratedFor(
        IFieldSymbol field,
        string propertyName,
        Solution solution)
        => ViewModelGeneratorHelper.GetFrameworkElementPropertyAttributeName(field) is null &&
           field.ContainingType
               .GetMembers(propertyName)
               .OfType<IPropertySymbol>()
               .Any(x => x is { IsStatic: false, SetMethod: not null } &&
                         x.Locations.All(location => location.SourceTree is { } tree &&
                                                     solution.GetDocument(tree) is null or SourceGeneratedDocument));

    /// <summary>
    /// A toolkit attribute of the class names the field in a string: the generators copy such text into the code they
    /// write (the callbacks of an <c>[ObservableProperty]</c>, the <c>CanExecute</c> of a <c>[RelayCommand]</c>), where
    /// a partial property has no field of that name. A <c>nameof</c> is a reference, which the conversion updates.
    /// </summary>
    private static bool IsNamedInCopiedText(
        IFieldSymbol field,
        CancellationToken cancellationToken)
    {
        var type = field.ContainingType;
        var attributes = type
            .GetAttributes()
            .Concat(type.GetMembers().SelectMany(x => x.GetAttributes()));

        foreach (var attribute in attributes)
        {
            if (attribute.GetToolkitAttributeName() is not null &&
                attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken) is AttributeSyntax { ArgumentList: { } argumentList } &&
                argumentList
                    .DescendantTokens()
                    .Any(x => x.Kind() is SyntaxKind.StringLiteralToken or SyntaxKind.SingleLineRawStringLiteralToken or SyntaxKind.MultiLineRawStringLiteralToken &&
                              NamesTheField(x.ValueText, field.Name)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool NamesTheField(
        string text,
        string fieldName)
        => SyntaxFactory
            .ParseTokens(text)
            .Any(x => x.IsKind(SyntaxKind.IdentifierToken) &&
                      string.Equals(x.ValueText, fieldName, StringComparison.Ordinal));

    /// <summary>
    /// The setter does more than raise <c>PropertyChanged</c>: what a constructor that sets the property would run on
    /// an object under construction.
    /// </summary>
    private static bool DoesMoreThanNotify(
        IFieldSymbol field,
        ObservablePropertyOptions options)
        => options.UseIsDirty == true ||
           options.BroadcastOnChange ||
           options.GeneratePartialHooks ||
           options.BeforeChangedCallback is not null ||
           options.AfterChangedCallback is not null ||
           options.DependentCommandNames is { Count: > 0 } ||
           field.GetAttributes().Any(x => x.GetToolkitAttributeName()
               is NameConstants.NotifyDataErrorInfo
               or NameConstants.NotifyDataErrorInfoAttribute
               or NameConstants.NotifyCanExecuteChangedFor
               or NameConstants.NotifyCanExecuteChangedForAttribute);

    private static PartialPropertyShape? GetShape(
        SemanticModel semanticModel,
        FieldDeclarationSyntax fieldDeclaration,
        IFieldSymbol field,
        AttributeData attribute,
        ObservablePropertyOptions options,
        string propertyName,
        CancellationToken cancellationToken)
    {
        var attributeSyntax = attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken);
        (int ListIndex, int AttributeIndex)? observablePropertyPosition = null;
        var fieldOnlyAttributes = new HashSet<(int ListIndex, int AttributeIndex)>();

        for (var listIndex = 0; listIndex < fieldDeclaration.AttributeLists.Count; listIndex++)
        {
            var list = fieldDeclaration.AttributeLists[listIndex];
            for (var index = 0; index < list.Attributes.Count; index++)
            {
                if (list.Attributes[index] == attributeSyntax)
                {
                    observablePropertyPosition = (listIndex, index);
                }
                else if (list.Target is null &&
                         semanticModel.GetSymbolInfo(list.Attributes[index], cancellationToken).Symbol?.ContainingType is { } attributeType &&
                         !CopiedAttributeExtensions.IsValidOnProperty(attributeType))
                {
                    fieldOnlyAttributes.Add((listIndex, index));
                }
            }
        }

        // An [ObservableProperty] in a list with a target, such as [field: ObservableProperty], has nowhere to go.
        if (observablePropertyPosition is not { } position ||
            fieldDeclaration.AttributeLists[position.ListIndex].Target is not null)
        {
            return null;
        }

        var arguments = ((AttributeSyntax)attributeSyntax!).ArgumentList?.Arguments ?? default;
        var argumentIndexesToRemove = Enumerable
            .Range(0, arguments.Count)
            .Where(x => arguments[x].NameEquals is null ||
                        arguments[x].NameEquals!.Name.Identifier.ValueText is NameConstants.SetterAccessModifier or NameConstants.IsRequired)
            .ToList();

        return new PartialPropertyShape(
            propertyName,
            options.IsRequired,
            field.ContainingType.NarrowAccessModifier(options.SetterAccessModifier),
            position.ListIndex,
            position.AttributeIndex,
            argumentIndexesToRemove,
            fieldOnlyAttributes);
    }

    private static async Task<IReadOnlyList<FieldReferenceReplacement>?> GetReplacementsAsync(
        Solution solution,
        IFieldSymbol field,
        AttributeData attribute,
        string propertyName,
        bool doesMoreThanNotify,
        CancellationToken cancellationToken)
    {
        var references = await SymbolFinder.FindReferencesAsync(field, solution, cancellationToken).ConfigureAwait(false);
        var fieldReplacements = new List<FieldReferenceReplacement>();

        foreach (var location in references.SelectMany(x => x.Locations))
        {
            // The generated setter writes the field; the generator writes the implementation of the property instead.
            if (location.Document is SourceGeneratedDocument)
            {
                continue;
            }

            var replacement = await GetReplacementAsync(location, field, attribute, propertyName, doesMoreThanNotify, cancellationToken).ConfigureAwait(false);
            if (replacement is null)
            {
                return null;
            }

            fieldReplacements.Add(replacement);
        }

        return fieldReplacements;
    }

    private static async Task<FieldReferenceReplacement?> GetReplacementAsync(
        ReferenceLocation location,
        IFieldSymbol field,
        AttributeData attribute,
        string propertyName,
        bool doesMoreThanNotify,
        CancellationToken cancellationToken)
    {
        var root = await location.Document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var semanticModel = await location.Document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        if (semanticModel is null ||
            root?.FindNode(location.Location.SourceSpan, findInsideTrivia: true, getInnermostNodeForTie: true) is not IdentifierNameSyntax name)
        {
            return null;
        }

        if (name.FirstAncestorOrSelf<CrefSyntax>() is not null)
        {
            return new FieldReferenceReplacement(location.Document.Id, name.Span, PropertyReferences.Rename(name, propertyName));
        }

        ExpressionSyntax reference = name.Parent switch
        {
            MemberAccessExpressionSyntax memberAccess when memberAccess.Name == name => memberAccess,
            MemberBindingExpressionSyntax memberBinding => memberBinding,
            _ => name,
        };

        if (!CanBecomeTheProperty(semanticModel, reference, field, attribute, propertyName, doesMoreThanNotify, cancellationToken) ||
            PropertyReferences.Create(semanticModel, reference, field, propertyName, cancellationToken) is not { } propertyReference)
        {
            return null;
        }

        return new FieldReferenceReplacement(location.Document.Id, reference.Span, propertyReference);
    }

    private static bool CanBecomeTheProperty(
        SemanticModel semanticModel,
        ExpressionSyntax reference,
        IFieldSymbol field,
        AttributeData attribute,
        string propertyName,
        bool doesMoreThanNotify,
        CancellationToken cancellationToken)
    {
        if (reference.Parent is ArgumentSyntax { RefKindKeyword.RawKind: not (int)SyntaxKind.None } or RefExpressionSyntax ||
            reference.Parent.IsKind(SyntaxKind.AddressOfExpression))
        {
            return false;
        }

        if (semanticModel.GetOperation(reference, cancellationToken) is not IFieldReferenceOperation fieldReference)
        {
            return reference.Ancestors().Any(IsNameof);
        }

        var write = ObservablePropertyFieldReferences.GetWrite(fieldReference);
        if (write == FieldWrite.InPlace || ChangesAStructInPlace(fieldReference))
        {
            return false;
        }

        if (write == FieldWrite.None)
        {
            return true;
        }

        var member = GetContainingMember(semanticModel, reference.SpanStart, cancellationToken);
        return member is not null &&
               !ObservablePropertyFieldReferences.RunsInTheSetter(member, field.ContainingType, propertyName, attribute) &&
               !(doesMoreThanNotify && ObservablePropertyFieldReferences.IsOnAnObjectUnderConstruction(fieldReference, member));
    }

    /// <summary>
    /// A method that is not <c>readonly</c> called on a struct field may change it, and on a property it changes a copy.
    /// </summary>
    private static bool ChangesAStructInPlace(
        IFieldReferenceOperation fieldReference)
        => fieldReference.Type is { IsValueType: true, IsReadOnly: false } &&
           fieldReference.Parent is IInvocationOperation { TargetMethod.IsReadOnly: false } invocation &&
           ReferenceEquals(invocation.Instance, fieldReference);

    private static bool IsNameof(SyntaxNode node)
        => node is InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.ValueText: "nameof" } };

    /// <summary>
    /// The member the code is in: a lambda or a local function is part of the member that declares it.
    /// </summary>
    private static ISymbol? GetContainingMember(
        SemanticModel semanticModel,
        int position,
        CancellationToken cancellationToken)
    {
        var symbol = semanticModel.GetEnclosingSymbol(position, cancellationToken);
        while (symbol is IMethodSymbol { MethodKind: MethodKind.AnonymousFunction or MethodKind.LocalFunction })
        {
            symbol = symbol.ContainingSymbol;
        }

        return symbol;
    }
}